using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

/// <summary>
/// 同步取词的唯一入口（纯内存查表，不碰 Addressables）。
///
/// 为什么不能直接用 <see cref="LocalizedString.GetLocalizedString"/>：
/// 它内部无条件调用 Addressables 的 <c>WaitForCompletion()</c>，WebGL 上会抛
/// “WebGLPlayer does not support synchronous Addressable loading”。
///
/// 为什么也不能用 <c>StringDatabase.GetTable()</c> 现查：
/// 本地化数据库按「引用形式」分别缓存（表名一个键、GUID 一个键），
/// 用表名预热过之后，GUID 引用仍会当成新请求去异步加载并抛异常。
///
/// 所以这里改成：预热阶段把每张表的每条文本按
/// 「语言 + 表名 + keyId/key」灌进字典，运行时只做字典查询。
/// </summary>
public static class L10n
{
    // key: "语言代码|表名"  value: (keyId 或 key -> 文本)
    private static readonly Dictionary<string, Dictionary<string, string>> s_tables =
        new Dictionary<string, Dictionary<string, string>>();

    // 表集合 GUID -> 表名，用于把 GUID 引用换算成表名
    private static readonly Dictionary<Guid, string> s_guidToName = new Dictionary<Guid, string>();

    private static string s_firstLocaleCode;

    /// <summary>预热阶段调用：把一张已加载的表灌进缓存。</summary>
    public static void RegisterTable(string localeCode, StringTable table)
    {
        if (table == null || string.IsNullOrEmpty(localeCode))
            return;

        string tableName = null;
        try
        {
            if (table.SharedData != null)
            {
                tableName = table.SharedData.TableCollectionName;
                Guid guid = table.SharedData.TableCollectionNameGuid;
                if (guid != Guid.Empty && !string.IsNullOrEmpty(tableName))
                    s_guidToName[guid] = tableName;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[L10n] 读取表信息失败：{e.Message}");
        }

        if (string.IsNullOrEmpty(tableName))
            tableName = table.name;

        string cacheKey = CacheKey(localeCode, tableName);

        if (!s_tables.TryGetValue(cacheKey, out var map))
        {
            map = new Dictionary<string, string>();
            s_tables[cacheKey] = map;
        }

        foreach (StringTableEntry entry in table.Values)
        {
            if (entry == null)
                continue;

            string text;
            try { text = entry.GetLocalizedString(); }
            catch { text = entry.Value; }

            if (entry.KeyId != 0)
                map[entry.KeyId.ToString()] = text;

            if (!string.IsNullOrEmpty(entry.Key))
                map[entry.Key] = text;
        }

        if (string.IsNullOrEmpty(s_firstLocaleCode))
            s_firstLocaleCode = localeCode;
    }

    public static string Get(LocalizedString localizedString)
    {
        if (localizedString == null || localizedString.IsEmpty)
            return string.Empty;

        string code = ResolveLocaleCode();
        string tableName = ResolveTableName(localizedString.TableReference);

        if (code != null && tableName != null &&
            s_tables.TryGetValue(CacheKey(code, tableName), out var map))
        {
            string text = Lookup(map, localizedString.TableEntryReference);
            if (text != null)
                return text;
        }

        // 当前语言没这条就试试其它语言（通常是回退语言）
        foreach (var kv in s_tables)
        {
            string text = Lookup(kv.Value, localizedString.TableEntryReference);
            if (text != null)
                return text;
        }

        Debug.LogWarning($"[L10n] 取不到文本：{localizedString.TableReference} / {localizedString.TableEntryReference}");
        return localizedString.TableEntryReference.ToString();
    }

    private static string Lookup(Dictionary<string, string> map, TableEntryReference reference)
    {
        if (reference.KeyId != 0 && map.TryGetValue(reference.KeyId.ToString(), out string byId))
            return byId;

        if (!string.IsNullOrEmpty(reference.Key) && map.TryGetValue(reference.Key, out string byKey))
            return byKey;

        return null;
    }

    private static string ResolveLocaleCode()
    {
        Locale locale = LocalizationSettings.SelectedLocale;
        if (locale != null)
            return locale.Identifier.Code;

        return s_firstLocaleCode;
    }

    private static string ResolveTableName(TableReference reference)
    {
        try
        {
            if (reference.ReferenceType == TableReference.Type.Guid)
            {
                if (s_guidToName.TryGetValue(reference.TableCollectionNameGuid, out string name))
                    return name;
            }
            else if (!string.IsNullOrEmpty(reference.TableCollectionName))
            {
                return reference.TableCollectionName;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[L10n] 解析表引用失败：{e.Message}");
        }

        return null;
    }

    private static string CacheKey(string localeCode, string tableName) => localeCode + "|" + tableName;
}
