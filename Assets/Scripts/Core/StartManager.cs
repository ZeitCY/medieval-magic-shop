using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StartManager : MonoBehaviour
{
    public static StartManager instance;
    public Slider progressBar; // 在Inspector中拖入UI Slider
    public GameObject loadingText;

    [Header("主菜单按钮")]
    [Tooltip("继续游戏：读取当前存档，没有存档时置灰")]
    public Button continueButton;
    [Tooltip("开始游戏：清空旧存档后重新开始")]
    public Button newGameButton;
    [Tooltip("语言切换：在可用语言之间循环")]
    public Button languageButton;

    [Space]
    public AudioClip mainBgm;
    public Slider bgmVolumeSlider;
    public Slider sfxVolumeSlider;
    public GameObject optionMenu;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);

        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        RefreshContinueButton();

        // 音量从存档系统读取（AudioManager 已实现 ISaveable）
        if (AudioManager.instance != null)
            AudioManager.instance.LoadVolumeFromSave();

        // WebGL：浏览器在用户点击前不允许出声，交给启动门点击后调用 PlayMainBgm()，
        // 这样淡入效果才听得见；其它平台照旧立刻播放。
#if UNITY_WEBGL && !UNITY_EDITOR
        if (FindObjectOfType<StartGate>() == null)
            AudioManager.instance.PlayBGM(mainBgm, true, 0.5f);

        HideQuitButtonsOnWebGL();
#else
        AudioManager.instance.PlayBGM(mainBgm, true, 0.5f);
#endif

        // SetValueWithoutNotify：初始化滑块时不要触发 onValueChanged，避免误标脏
        if (bgmVolumeSlider != null)
            bgmVolumeSlider.SetValueWithoutNotify(AudioManager.instance.bgmVolume);
        if (sfxVolumeSlider != null)
            sfxVolumeSlider.SetValueWithoutNotify(AudioManager.instance.sfxVolume);
    }

    /// <summary>启动门点击之后才会被调用：这时浏览器允许出声，BGM 淡入才听得见。</summary>
    public void PlayMainBgm()
    {
        if (AudioManager.instance != null)
            AudioManager.instance.PlayBGM(mainBgm, true, 0.5f);
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>
    /// 网页版没有“退出进程”这回事，把所有绑到 Quit 的按钮藏掉，
    /// 免得玩家点了没反应以为游戏坏了。按事件的持久监听器反查，不依赖对象名字。
    /// </summary>
    private void HideQuitButtonsOnWebGL()
    {
        foreach (Button button in FindObjectsOfType<Button>(true))
        {
            int count = button.onClick.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                if (button.onClick.GetPersistentTarget(i) == this &&
                    button.onClick.GetPersistentMethodName(i) == nameof(Quit))
                {
                    button.gameObject.SetActive(false);
                    break;
                }
            }
        }
    }
#endif

    public void LoadGameSceneAsync(string sceneName)
    {
        ScreenFader.instance.FadeOut(-1, () =>
        {
            StartCoroutine(LoadSceneCoroutine(sceneName));
        });
        
    }

    //开始游戏：清空存档后进入游戏场景。
    public void NewGame()
    {
        if (SaveManager.instance != null)
            SaveManager.instance.DeleteAll();
        PlayerPrefs.DeleteAll();
        LoadGameSceneAsync("GameScene");
    }

    //继续游戏：进入游戏场景，进入后会自动 LoadAll 还原存档。
    public void ContinueGame()
    {
        if (SaveManager.instance == null || !SaveManager.instance.HasSave)
        {
            RefreshContinueButton();
            return;
        }

        LoadGameSceneAsync("GameScene");
    }

    //有存档才可点；没有存档时按钮置灰。
    private void RefreshContinueButton()
    {
        bool hasSave = SaveManager.instance != null && SaveManager.instance.HasSave;

        if (continueButton == null)
            return;

        continueButton.interactable = hasSave;

        TextMeshProUGUI label = continueButton.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null)
        {
            Color color = label.color;
            color.a = hasSave ? 1f : 0.75f;
            label.color = color;
        }
    }

    private IEnumerator LoadSceneCoroutine(string sceneName)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

        while (!operation.isDone)
        {
            // 注意：progress 在达到0.9后会停留，直到场景被允许激活
            // 因此用 progress / 0.9f 来获得0到1的完整进度
            float progress = Mathf.Clamp01(operation.progress / 0.9f);
            if (progressBar != null)
                progressBar.value = progress;

            yield return null; // 等待下一帧
        }

        ScreenFader.instance.OnSceneLoaded();

        // 等一帧，确保新场景里各 Start()（含 ISaveable 注册）都执行完再读档
        yield return null;
        if (SaveManager.instance != null)
        {
            progressBar.gameObject.SetActive(false);
            loadingText.SetActive(false);
            SaveManager.instance.LoadAll();
        }

        int startDay = OperateManager.instance.currDay > 0 ? OperateManager.instance.currDay : 1;
        StartCoroutine(OperateManager.instance.LoadDay(startDay)); 
        ScreenFader.instance.FadeIn();

    }

    public void OpenOptionMenu()
    {
        optionMenu.SetActive(true);
    }

    public void Quit()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // 网页版没有“退出进程”这回事：先把进度落盘，剩下的交给玩家关标签页
        if (SaveManager.instance != null)
            SaveManager.instance.SaveAll();
        Debug.Log("[StartManager] WebGL：已保存进度，直接关闭浏览器标签页即可。");
#else
        Application.Quit();
#endif
    }
}
