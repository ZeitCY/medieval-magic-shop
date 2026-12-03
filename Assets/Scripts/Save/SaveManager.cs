using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    public static SaveManager instance;

    [Header("全量法术注册表")]
    public List<MagicSO> allMagicSO;
    private Dictionary<string, string> data = new();
    private Dictionary<string, ISaveable> registry = new();
    private Dictionary<string, MagicSO> magicSOByKey;
    private bool loaded;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);

        DontDestroyOnLoad(gameObject);
    }
    private string SavePath =>
        Path.Combine(Application.persistentDataPath, "save.json");

    /// <summary>磁盘上是否已有存档（“继续游戏”按钮据此置灰）。</summary>
    public bool HasSave => File.Exists(SavePath);

    [Serializable] private class SaveItem { public string key; public string value; }
    [Serializable] private class SaveFile { public List<SaveItem> items = new(); }
    [Serializable] private class StringListWrapper { public List<string> items = new(); }

    public void Register(ISaveable saveable)
    {
        if (saveable == null) return;

        string id = saveable.SaveId;
        if (string.IsNullOrEmpty(id))
        {
            Debug.LogError($"[SaveManager] {saveable.GetType().Name} 的 SaveId 为空，无法注册");
            return;
        }

        if (registry.TryGetValue(id, out var existing) && !ReferenceEquals(existing, saveable))
            Debug.LogWarning($"[SaveManager] SaveId 冲突: {id}，后者覆盖前者");

        registry[id] = saveable;
    }

    public void Unregister(ISaveable saveable)
    {
        if (saveable == null) return;
        if (registry.TryGetValue(saveable.SaveId, out var existing) && ReferenceEquals(existing, saveable))
            registry.Remove(saveable.SaveId);
    }

    public void SaveAll()
    {
        EnsureLoaded();   // 防止 data 为空时落盘，把磁盘上其它键覆盖掉

        var snapshot = new List<ISaveable>(registry.Values);
        foreach (var s in snapshot)
        {
            if (s is UnityEngine.Object uo && uo == null) continue;   // 已销毁未注销
            try { s.Save(); }
            catch (Exception e) { Debug.LogError($"[SaveManager] {s.SaveId} 保存失败: {e}"); }
        }
        PlayerPrefs.Save();
        SaveToDisk();
    }

    public void LoadAll()
    {
        LoadFromDisk();
        loaded = true;

        var snapshot = new List<ISaveable>(registry.Values);
        foreach (var s in snapshot)
        {
            if (s is UnityEngine.Object uo && uo == null) continue;
            try { s.Load(); }
            catch (Exception e) { Debug.LogError($"[SaveManager] {s.SaveId} 加载失败: {e}"); }
        }
    }

    private void EnsureLoaded()
    {
        if (!loaded) LoadFromDisk();
    }

    private void LoadFromDisk()
    {
        data.Clear();
        loaded = true;
        if (!File.Exists(SavePath)) return;

        try
        {
            var file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(SavePath));
            if (file?.items == null) return;
            foreach (var item in file.items)
                data[item.key] = item.value;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] 读取存档失败: {e.Message}");
        }
    }

    private void SaveToDisk()
    {
        try
        {
            var file = new SaveFile();
            foreach (var kv in data)
                file.items.Add(new SaveItem { key = kv.Key, value = kv.Value });

            string json = JsonUtility.ToJson(file, true);
            string tmp = SavePath + ".tmp";
            File.WriteAllText(tmp, json);                 // 先写临时文件再替换，防写一半损坏
            if (File.Exists(SavePath)) File.Delete(SavePath);
            File.Move(tmp, SavePath);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] 保存存档失败: {e.Message}");
        }
    }

    public void SetInt(string key, int value) { EnsureLoaded(); data[key] = value.ToString(); }
    public int GetInt(string key, int def = 0)
    {
        EnsureLoaded();
        return data.TryGetValue(key, out var s) && int.TryParse(s, out var v) ? v : def;
    }

    public void SetFloat(string key, float value)
    {
        EnsureLoaded();
        data[key] = value.ToString(CultureInfo.InvariantCulture);   // 防小数点本地化
    }
    public float GetFloat(string key, float def = 0f)
    {
        EnsureLoaded();
        return data.TryGetValue(key, out var s) &&
               float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
            ? v : def;
    }

    public void SetBool(string key, bool value) { EnsureLoaded(); data[key] = value ? "1" : "0"; }
    public bool GetBool(string key, bool def = false)
    {
        EnsureLoaded();
        return data.TryGetValue(key, out var s) ? s == "1" : def;
    }

    public void SetString(string key, string value) { EnsureLoaded(); data[key] = value ?? ""; }
    public string GetString(string key, string def = "")
    {
        EnsureLoaded();
        return data.TryGetValue(key, out var s) ? s : def;
    }

    public void SetStringList(string key, IList<string> list)
    {
        EnsureLoaded();
        var wrapper = new StringListWrapper
        {
            items = list == null ? new List<string>() : new List<string>(list)
        };
        data[key] = JsonUtility.ToJson(wrapper);
    }
    public List<string> GetStringList(string key, List<string> def = null)
    {
        EnsureLoaded();
        if (!data.TryGetValue(key, out var s)) return def ?? new List<string>();
        try
        {
            var wrapper = JsonUtility.FromJson<StringListWrapper>(s);
            return wrapper?.items ?? new List<string>();
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] 解析字符串列表失败 {key}: {e.Message}");
            return def ?? new List<string>();
        }
    }

    public void SetJson<T>(string key, T value)
    {
        EnsureLoaded();
        data[key] = JsonUtility.ToJson(value);
    }

    public T GetJson<T>(string key) where T : class
    {
        EnsureLoaded();
        if (!data.TryGetValue(key, out var raw) || string.IsNullOrEmpty(raw))
            return null;
        try
        {
            return JsonUtility.FromJson<T>(raw);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] 解析 JSON 失败 {key}: {e.Message}");
            return null;
        }
    }

    public bool HasKey(string key) { EnsureLoaded(); return data.ContainsKey(key); }
    public void DeleteKey(string key) { EnsureLoaded(); data.Remove(key); }

    public void DeleteAll()
    {
        data.Clear();
        loaded = true;
        if (File.Exists(SavePath)) File.Delete(SavePath);
    }

    private void OnApplicationQuit()
    {
        if (registry.Count > 0) SaveAll();
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    // 网页版关标签页不会走 OnApplicationQuit：切走标签/点到页面外时立刻落盘。
    // 存档写在 IndexedDB（/idbfs），同一浏览器、同一 itch.io 域名下会保留。
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && registry.Count > 0) SaveAll();
    }
#endif

    private void OnApplicationPause(bool pause)
    {
        if (pause && registry.Count > 0) SaveAll();
    }

    // 按 magicKey 反查 MagicSO（读档用）。
    // 查找顺序：Inspector 里的 allMagicSO → 学习系统里的全量法术。
    public MagicSO GetMagicSO(string magicKey)
    {
        if (string.IsNullOrEmpty(magicKey))
            return null;

        EnsureMagicSOLookup();
        if (magicSOByKey.TryGetValue(magicKey, out var magicSO))
            return magicSO;

        if (MagicStudyManager.instance != null)
        {
            foreach (var so in MagicStudyManager.instance.magicSOs)
            {
                if (so != null && so.magicKey == magicKey)
                    return so;
            }
        }

        Debug.LogWarning($"[SaveManager] 找不到 magicKey={magicKey} 对应的 MagicSO，读档时会跳过");
        return null;
    }

    private void EnsureMagicSOLookup()
    {
        if (magicSOByKey != null)
            return;

        magicSOByKey = new Dictionary<string, MagicSO>();
        foreach (var magicSO in allMagicSO)
        {
            if (magicSO == null || string.IsNullOrEmpty(magicSO.magicKey))
                continue;
            if (magicSOByKey.ContainsKey(magicSO.magicKey))
            {
                Debug.LogWarning($"[SaveManager] allMagicSO 里有重复的 magicKey：{magicSO.magicKey}");
                continue;
            }
            magicSOByKey[magicSO.magicKey] = magicSO;
        }

        if (magicSOByKey.Count == 0)
            Debug.LogWarning("[SaveManager] allMagicSO 为空，读档无法还原法术；请在 Inspector 补齐或右键组件自动收集");
    }
}
