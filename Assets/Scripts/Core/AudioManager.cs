using System.Collections;
using System.ComponentModel;
using UnityEngine;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour , ISaveable
{
    public static AudioManager instance { get; private set; }

    [Header("音量（0~1）")]
    [Range(0f, 1f)] public float bgmVolume;
    [Range(0f, 1f)] public float sfxVolume;

    [Header("音频存档关键字")]
    [SerializeField] private string BgmVolumeKey;
    [SerializeField] private string SfxVolumeKey;

    [Header("音频组件设置")]
    [SerializeField] private AudioSource bgmSource;          // 背景音乐
    [SerializeField] private AudioSource[] sfxSources;       // 短音效池

    [Header("音频源设置")]
    public AudioClip uiCilp; //UI音效
    public List<AudioClip> writeSfxList; //写字音效列表

    private Coroutine bgmFadeRoutine;
    private bool volumeDirty;

    private string BgmKey => string.IsNullOrEmpty(BgmVolumeKey) ? "Audio_BgmVolume" : BgmVolumeKey;
    private string SfxKey => string.IsNullOrEmpty(SfxVolumeKey) ? "Audio_SfxVolume" : SfxVolumeKey;

    //当前正在播放的背景音乐（没有则为 null）。
    public AudioClip CurrentBGM => bgmSource != null ? bgmSource.clip : null;

    //背景音乐是否正在播放。
    public bool IsBGMPlaying => bgmSource != null && bgmSource.isPlaying;

    public string SaveId => "Audio";

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

    }

    private void Start()
    {
        if (SaveManager.instance != null)
            SaveManager.instance.Register(this);

        LoadVolumeFromSave();
    }

    //播放背景音乐
    public void PlayBGM(AudioClip clip, bool loop = true, float fadeIn = 0.5f)
    {
        if (clip == null)
        {
            Debug.LogWarning("[AudioManager] PlayBGM：AudioClip 为空");
            return;
        }

        //同一首正在播时不会重头再播
        if (bgmSource.clip == clip && bgmSource.isPlaying && loop)
            return;

        //直接停止当前正在渐隐或渐入的背景音协程
        StopBgmFade();

        bgmSource.Stop();
        bgmSource.clip = clip;
        bgmSource.loop = loop;
        bgmSource.volume = fadeIn > 0f ? 0f : bgmVolume;
        bgmSource.Play();

        if (fadeIn > 0f)
            bgmFadeRoutine = StartCoroutine(FadeBgmRoutine(bgmVolume, fadeIn));
    }

    //停止背景音乐，可淡出
    public void StopBGM(float fadeOut = 0.5f)
    {
        //直接停止当前正在渐隐或渐入的背景音协程
        StopBgmFade();

        //如果当前没有正在播放的背景音乐，或者淡出时间小于等于 0，则直接停止播放并清空音频片段
        if (!bgmSource.isPlaying || fadeOut <= 0f)
        {
            bgmSource.Stop();
            bgmSource.clip = null;
            bgmSource.volume = bgmVolume;
            return;
        }

        bgmFadeRoutine = StartCoroutine(FadeOutAndStopRoutine(fadeOut));
    }

    //暂停背景音乐（保留播放进度）
    public void PauseBGM()
    {
        if (bgmSource != null && bgmSource.isPlaying)
            bgmSource.Pause();
    }

    //从暂停处继续播放背景音乐
    public void ResumeBGM()
    {
        if (bgmSource != null && bgmSource.clip != null && !bgmSource.isPlaying)
            bgmSource.UnPause();
    }

    //播放一次性短音效。多个音效可同时叠加，互不打断
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null)
        {
            Debug.LogWarning("[AudioManager] PlaySFX：AudioClip 为空");
            return;
        }

        AudioSource source = GetSfxSource();
        if (source == null)
        {
            Debug.LogWarning("[AudioManager] 没有可用的短音效通道");
            return;
        }

        source.pitch = 1f;
        source.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * volumeScale));
    }

    //播放短音效并随机微调音高，避免同一个音效连续播放时听起来呆板
    public void PlaySFXRandomPitch(AudioClip clip, float minPitch = 0.95f, float maxPitch = 1.05f, float volumeScale = 1f)
    {
        if (clip == null)
        {
            Debug.LogWarning("[AudioManager] PlaySFXRandomPitch：AudioClip 为空");
            return;
        }

        AudioSource source = GetSfxSource();
        if (source == null)
        {
            Debug.LogWarning("[AudioManager] 没有可用的短音效通道");
            return;
        }

        float pitch = Random.Range(minPitch, maxPitch);
        source.pitch = pitch;
        source.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * volumeScale));

        StartCoroutine(ResetPitchRoutine(source, clip.length / Mathf.Max(pitch, 0.01f)));
    }

    private IEnumerator ResetPitchRoutine(AudioSource source, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (source != null && !source.isPlaying)
            source.pitch = 1f;
    }

    public void SetBgmVolume(float volume)
    {
        bgmVolume = Mathf.Clamp01(volume);
        volumeDirty = true;

        if (bgmSource != null)
            bgmSource.volume = bgmVolume;
    }

    public void SetSfxVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        volumeDirty = true;
    }

    //立即停止所有正在播放的短音效。
    public void StopAllSFX()
    {
        if (sfxSources == null)
            return;

        foreach (var source in sfxSources)
        {
            if (source != null)
                source.Stop();
        }
    }


    //取一个空闲的短音效通道；全忙则轮转覆盖最早的那个
    private AudioSource GetSfxSource()
    {
        if (sfxSources == null || sfxSources.Length == 0)
            return null;

        AudioSource oldest = null;
        float maxProgress = -1f;

        foreach (var source in sfxSources)
        {
            if (source == null) continue;

            // 有空闲直接用
            if (!source.isPlaying)
                return source;

            //找到最早的那个（播放最久的）
            if (source.time > maxProgress)
            {
                maxProgress = source.time;
                oldest = source;
            }
        }

        // 返回播放最久的
        return oldest;
    }

    private void StopBgmFade()
    {
        if (bgmFadeRoutine != null)
        {
            StopCoroutine(bgmFadeRoutine);
            bgmFadeRoutine = null;
        }
    }

    //淡入或淡出背景音乐的协程（一般用来淡入）
    private IEnumerator FadeBgmRoutine(float targetVolume, float duration)
    {
        float startVolume = bgmSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            bgmSource.volume = Mathf.Lerp(startVolume, targetVolume, elapsed / duration);
            yield return null;
        }

        bgmSource.volume = targetVolume;
        bgmFadeRoutine = null;
    }

    //淡出背景音乐并停止播放的协程
    private IEnumerator FadeOutAndStopRoutine(float duration)
    {
        float startVolume = bgmSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            bgmSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
            yield return null;
        }

        bgmSource.Stop();
        bgmSource.clip = null;
        bgmSource.volume = bgmVolume;
        bgmFadeRoutine = null;
    }

    /// <summary>从存档系统读取音量；本地刚改过（volumeDirty）时不覆盖。</summary>
    public void LoadVolumeFromSave()
    {
        if (SaveManager.instance == null || volumeDirty)
            return;

        bgmVolume = SaveManager.instance.GetFloat(BgmKey, bgmVolume);
        sfxVolume = SaveManager.instance.GetFloat(SfxKey, sfxVolume);

        if (bgmSource != null)
            bgmSource.volume = bgmVolume;
    }

    public void Save()
    {
        SaveManager.instance.SetFloat(BgmKey, bgmVolume);
        SaveManager.instance.SetFloat(SfxKey, sfxVolume);
        volumeDirty = false;
    }

    public void Load()
    {
        LoadVolumeFromSave();
    }
}
