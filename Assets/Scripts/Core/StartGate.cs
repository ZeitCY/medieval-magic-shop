using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// WebGL 启动门（Click to start）。
///
/// 浏览器规定：没有用户手势（点击/按键）之前不允许播放音频、也不给 canvas 键盘焦点；
/// 在 itch.io 的 iframe 里还多一层“先点一下页面”的惯例。这个门就是那一次手势：
///   1. 全屏挡住主菜单，避免玩家在音频解锁前点到按钮；
///   2. 点击后解除静音、播放一声 UI 音效（顺带确认音频通道已解锁）并淡出；
///   3. 桌面平台（含编辑器）默认不出现，不影响原有构建。
/// </summary>
public class StartGate : MonoBehaviour
{
    /// <summary>本次运行是否已经通过启动门；返回主菜单时不再重复出现。</summary>
    public static bool Passed { get; private set; }

    [Header("场景引用")]
    public CanvasGroup group;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI hintText;

    [Header("行为开关")]
    [Tooltip("非 WebGL 平台也显示，用来在编辑器里预览效果")]
    public bool showOnDesktopForPreview;

    [Tooltip("点击之前暂停所有音频，点击后再恢复")]
    public bool muteUntilClicked = true;

    [Tooltip("点击之后是否自动进入全屏。itch 内嵌页自带全屏按钮，且 iframe 可能禁止全屏，默认关闭")]
    public bool requestFullscreenOnClick = false;

    [Header("节奏")]
    [Range(0f, 2f)] public float fadeInDuration = 0.6f;
    [Range(0f, 1f)] public float fadeOutDuration = 0.35f;
    [Range(0.2f, 5f)] public float hintPulsePeriod = 1.8f;

    private bool _closing;
    private bool _muted;
    private bool _ready;

    private void Awake()
    {
        // 已经通过过一次（例如从游戏场景返回主菜单），直接消失
        if (Passed || !ShouldShow())
        {
            Destroy(gameObject);
            return;
        }

        if (group == null)
            group = GetComponent<CanvasGroup>();

        group.alpha = 0f;
        group.blocksRaycasts = true;
        group.interactable = true;

        if (muteUntilClicked)
        {
            AudioListener.pause = true;
            _muted = true;
        }
    }

    private void Start()
    {
        StartCoroutine(FadeInRoutine());
        StartCoroutine(WaitWarmupRoutine());
    }

    /// <summary>等本地化字符串表预加载完再放行，否则进游戏后同步取词会抛异常。</summary>
    private IEnumerator WaitWarmupRoutine()
    {
        if (hintText != null)
            hintText.text = "正在加载…";

        float deadline = Time.realtimeSinceStartup + 45f;
        while (!LocalizationWarmup.IsReady && !LocalizationWarmup.IsFailed &&
               Time.realtimeSinceStartup < deadline)
            yield return null;

        _ready = true;

        if (hintText != null)
            hintText.text = "点击任意位置开始";

        StartCoroutine(PulseHintRoutine());
    }

    private void Update()
    {
        // 键盘也算一次手势（浏览器同样认可），鼠标点击由 Button 负责
        if (!_closing && _ready && Input.anyKeyDown)
            OnStartClicked();
    }

    private void OnDestroy()
    {
        // 门被意外销毁时别把整个游戏的音频留在静音状态
        if (_muted && !Passed)
            AudioListener.pause = false;
    }

    /// <summary>点击“开始”或按下任意键。</summary>
    public void OnStartClicked()
    {
        if (_closing || !_ready)
            return;

        _closing = true;
        Passed = true;

        if (_muted)
        {
            AudioListener.pause = false;
            _muted = false;
        }

        // 用一声 UI 音效把音频通道“点亮”，同时也验证了解锁成功
        if (AudioManager.instance != null && AudioManager.instance.uiCilp != null)
            AudioManager.instance.PlaySFX(AudioManager.instance.uiCilp);

        // 音频解锁之后再放主菜单 BGM，这样 0.5 秒的淡入是听得见的
        if (StartManager.instance != null)
            StartManager.instance.PlayMainBgm();

        if (requestFullscreenOnClick)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // 浏览器只允许在用户手势里进入全屏；失败就保持窗口模式
            try { Screen.fullScreen = true; } catch { /* 被拦截就算了 */ }
#endif
        }

        StopAllCoroutines();
        StartCoroutine(FadeOutRoutine());
    }

    private bool ShouldShow()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return true;
#else
        return showOnDesktopForPreview;
#endif
    }

    private IEnumerator FadeInRoutine()
    {
        if (fadeInDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(elapsed / fadeInDuration);
                yield return null;
            }
        }

        group.alpha = 1f;
    }

    private IEnumerator FadeOutRoutine()
    {
        group.blocksRaycasts = false;
        group.interactable = false;

        float startAlpha = group.alpha;
        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / fadeOutDuration);
            yield return null;
        }

        group.alpha = 0f;
        Destroy(gameObject);
    }

    private IEnumerator PulseHintRoutine()
    {
        Color baseColor = hintText.color;
        while (true)
        {
            float t = Mathf.PingPong(Time.unscaledTime / Mathf.Max(hintPulsePeriod, 0.01f) * 2f, 1f);
            Color c = baseColor;
            c.a = Mathf.Lerp(0.35f, 1f, t);
            hintText.color = c;
            yield return null;
        }
    }
}
