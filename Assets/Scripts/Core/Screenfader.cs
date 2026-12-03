using DG.Tweening;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ScreenFader : MonoBehaviour
{
    public static ScreenFader instance { get; private set; }
    public Image fadeImage;
    public float defaultDuration = 0.5f;
    public Canvas fadeCanvas;

    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Ease ease = Ease.InOutQuad;

    private Tween _tween;

    private void Awake()
    {
        // 确保只有一个实例，并且在场景切换时存活
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        if (canvasGroup == null) 
            canvasGroup = GetComponentInChildren<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        fadeCanvas = GetComponent<Canvas>();
    }

    public void SetInstant(bool black)
    {
        KillTween();
        canvasGroup.alpha = black ? 1f : 0f;
        canvasGroup.blocksRaycasts = black;
    }

    public void FadeOut(float duration = -1f, Action onComplete = null)
        => FadeTo(1f, duration, onComplete);

    public void FadeIn(float duration = -1f, Action onComplete = null)
        => FadeTo(0f, duration, onComplete);

    public void FadeTo(float targetAlpha, float duration = -1f, Action onComplete = null)
    {
        if (duration < 0f) 
            duration = defaultDuration;

        KillTween();

        // 动画期间挡住交互，防止误触
        canvasGroup.blocksRaycasts = true;

        _tween = canvasGroup.DOFade(targetAlpha, duration)
            .SetUpdate(true)                              // 暂停/缩放时也生效
            .SetEase(ease)
            .SetLink(canvasGroup.gameObject)              // 物体销毁时自动 Kill
            .OnComplete(() => Finish(targetAlpha, onComplete));
    }

    private void Finish(float targetAlpha, Action onComplete)
    {
        canvasGroup.alpha = targetAlpha;
        // 完全透明后才放开点击
        canvasGroup.blocksRaycasts = targetAlpha > 0.001f;
        _tween = null;
        onComplete?.Invoke();
    }

    private void KillTween()
    {
        if (_tween != null && _tween.IsActive())
            _tween.Kill(false);       // false = 不触发 OnComplete
        _tween = null;
    }

    private void OnDestroy() => KillTween();

    public void OnSceneLoaded()
    {
        // 新场景加载完成后，查找新场景的主摄像机
        Camera newCam = Camera.main;
        if (newCam != null && fadeCanvas != null)
        {
            fadeCanvas.worldCamera = newCam;
        }
    }
}
