using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 启动时把所有语言的所有字符串表异步加载进内存。
///
/// 背景：<c>LocalizedString.GetLocalizedString()</c> 内部无条件调用 Addressables 的
/// <c>WaitForCompletion()</c>，WebGL 上只要数据没在内存里就会抛
/// “WebGLPlayer does not support synchronous Addressable loading”，
/// 把调用方（OperateManager.Start、NPC 需求文本等）直接打断。
///
/// 现在同步取词统一走 <see cref="L10n"/>（只查已加载的表），这里负责保证
/// “所有语言 × 所有表”都在玩家进入游戏前加载完毕，切语言时也不会临时加载而报错。
/// </summary>
public class LocalizationWarmup : MonoBehaviour
{
    /// <summary>所有表都预加载完毕，可以安全地同步取词了。</summary>
    public static bool IsReady { get; private set; }

    /// <summary>预加载失败或超时；游戏仍然继续，只是同步取词可能再报错。</summary>
    public static bool IsFailed { get; private set; }

    private static readonly string[] TableNames =
    {
        "UI_Texts",
        "Magic_Texts",
        "Floating_Texts",
        "NPC_Talk",
    };

    private const float TimeoutSeconds = 45f;

    private static LocalizationWarmup _instance;

    /// <summary>
    /// 无论这个组件是挂在场景里，还是由 Bootstrap 在代码里创建，都保证：
    /// 全局只有一个实例，并且跨场景存活（预热没跑完就切场景的话，协程会断）。
    /// </summary>
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private IEnumerator Start()
    {
        float deadline = Time.realtimeSinceStartup + TimeoutSeconds;

        AsyncOperationHandle initHandle;
        try
        {
            initHandle = LocalizationSettings.InitializationOperation;
        }
        catch (System.Exception e)
        {
            Fail($"本地化初始化异常：{e.Message}");
            yield break;
        }

        while (!initHandle.IsDone && Time.realtimeSinceStartup < deadline)
            yield return null;

        if (!initHandle.IsDone)
        {
            Fail("等待本地化初始化超时");
            yield break;
        }

        // 关键：把所有语言的所有表都预加载。
        // 只加载“当前语言”的话，玩家一点切换语言，英文/日文表就开始异步加载，
        // 这期间的同步取词又会抛 WaitForCompletion，表现为英文下需求文本不对。
        var locales = LocalizationSettings.AvailableLocales != null
            ? LocalizationSettings.AvailableLocales.Locales
            : null;

        if (locales == null || locales.Count == 0)
        {
            yield return LoadTablesForLocale(null, deadline);
        }
        else
        {
            foreach (var locale in locales)
                yield return LoadTablesForLocale(locale, deadline);
        }

        IsReady = true;
    }

    private IEnumerator LoadTablesForLocale(Locale locale, float deadline)
    {
        foreach (string tableName in TableNames)
        {
            var op = LocalizationSettings.StringDatabase.GetTableAsync(tableName, locale);

            while (!op.IsDone && Time.realtimeSinceStartup < deadline)
                yield return null;

            if (!op.IsDone)
            {
                Fail($"表 {tableName}（{locale?.Identifier.Code ?? "默认语言"}）加载超时");
                yield break;
            }

            if (op.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogWarning($"[LocalizationWarmup] 表 {tableName}（{locale?.Identifier.Code ?? "默认语言"}）加载失败：{op.Status}");
                continue;
            }

            // 加载好就灌进 L10n 的字典，运行时只查内存
            string localeCode = locale != null
                ? locale.Identifier.Code
                : (LocalizationSettings.SelectedLocale != null ? LocalizationSettings.SelectedLocale.Identifier.Code : "default");

            L10n.RegisterTable(localeCode, op.Result);
        }
    }

    private void Fail(string reason)
    {
        IsFailed = true;
        Debug.LogError($"[LocalizationWarmup] {reason}，同步取词可能失败");
    }
}
