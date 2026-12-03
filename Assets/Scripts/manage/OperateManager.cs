using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
public enum ManageState
{
    None,
    VisitorEnter,
    VisitorWait,
    VisitorExit,
    Battle,
    PlayerDie,
    Rest,
}
public class OperateManager : MonoBehaviour,ISaveable
{
    public static OperateManager instance;

    public ManageState manageState;
    public Transform startTrans;
    public Transform waitTrans;
    public Transform exitTrans;
    public GameObject requireTextUiTool;
    public GameObject demoEndText;
    public GameObject visitorPrefab;
    public GameObject furnitureTable;
    public Button shopButton;
    public Button quitShopButton;
    public TextMeshProUGUI requirementText;
    public AudioClip enemyAttackSfx;
    public AudioClip enemyBuffSfx;


    [Header("战斗UI")]
    public GameObject enemyStatusUiTool;
    public GameObject enemyIntentionPrefab;
    public GameObject battleButton;
    public GameObject roundEndButton;
    public GameObject playerFocusPrefab;
    public UIBuffTooltip buffTooltip;
    public TextMeshProUGUI enemyHealthText;
    public Transform enemyIntentionTrans;
    public Transform playerFocusTrans;
    public GameObject BattleCourseTooltip;
    public GameObject enemyPanel;
    public GameObject playerPanel;
    public BuffManager enemyBuffManager;
    public BuffManager playerBuffManager;
    public Slider enemyHealth;
    private GameObject visitor;
    private EnemySO currEnemySO;
    private List<GameObject> playerFocusPointPool = new List<GameObject>();
    private List<GameObject> IntentionPool = new List<GameObject>();
    private bool isFirstBattle = true;


    [Header("法术栏管理")]
    [SerializeField] private Transform magicSlotTrans;
    [SerializeField] private GameObject magicSlotPrefab;
    public MagicStick magicStick;
    public List<GameObject> magicSlotList = new List<GameObject>();

    [Header("法术书信息")]
    [SerializeField] private UIMagicBook magicBookButton;
    [SerializeField] private GameObject magicBook;
    [SerializeField] private Image magicImage;
    [SerializeField] private TextMeshProUGUI magicNameText;
    [SerializeField] private TextMeshProUGUI magicUtilityText;
    [SerializeField] private TextMeshProUGUI magicEffectText;
    private bool isMagicBookOpen = false;

    [Header("经营界面数据")]
    public List<DayOS> dayList;
    public List<VisitorOS> visitorList;
    public int currDay;
    public VisitorOS merchant;
    public TextMeshProUGUI dayText;
    public float roundWaitTime;
    public float loadTime;
    private VisitorOS currVisitorOS;
    private List<EnemyActionSO> currEnemyActionSOs = new List<EnemyActionSO>();
    private DamageContext currDamageContext;
    private int currDayStartMoney;

    // 本日开局快照：中途退出重进时按这个回滚，防止刷金币/刷法术
    private int dayStartMoney = -1;
    private List<string> dayStartMagicKeys = new List<string>();
    private bool justLoaded;
    public string SaveId => "Operate_Main";
    public Action OnPlayerDie;

    public bool IsMagicBookOpen => magicBook.activeSelf;

    void Start()
    {

        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 先把交互绑上。下面的法术栏初始化会同步取多语言文本，WebGL 上可能抛异常，
        // 不能让它把“点开魔法书”这件事一起带崩（之前就是这里抛异常导致书点不开）。
        if (magicBookButton != null)
            magicBookButton.OnClickAction += ActiveMagicBook;

        try
        {
            UpadateMagicSlot();

            MagicSO current = magicStick != null ? magicStick.GetCurrMagicSO() : null;
            if (current != null)
            {
                UpdateMagicSlotLight(current.magicKey);
                UpdateMagicBookInfo(current);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[OperateManager] 法术栏初始化失败：{e}");
        }

        if (SaveManager.instance != null)
            SaveManager.instance.Register(this);

        enemyBuffManager.OnDamageModifiersChange += RefreshShowEnemyAction;
        playerBuffManager.OnDamageModifiersChange += RefreshShowEnemyAction;
        enemyBuffManager.OnDefenseModifiersChange += RefreshShowEnemyAction;
        playerBuffManager.OnDefenseModifiersChange += RefreshShowEnemyAction;
        NumericManager.instance.OnEnemyHealthChange += UpdateEnemyHPUI;
        LanguageManager.instance.OnLanguageChange += UpdateTextWithLanguageChange;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)  && manageState == ManageState.Battle)
        {
            NextRound();
        }
    }

    public void OpenStore()
    {
        furnitureTable.SetActive(true);
        NextVisitor();
    }


    public IEnumerator LoadDay(int index)
    {
        visitorList.Clear();
        if (visitor != null)
            Destroy(visitor.gameObject);
        TryTransition(ManageState.None);

        if (justLoaded)
        {
            justLoaded = false;
            if (dayStartMoney >= 0)
            {
                // 读档重进：回滚到当天开局，杜绝“中途退出再进”刷金币/刷法术
                NumericManager.instance.SetMoney(dayStartMoney);
                RestoreMagicToDayStart();
            }
            else
            {
                CaptureDayStart();   // 第一次存档，没有快照就现记一个
                if (MagicStudyManager.instance != null)
                    MagicStudyManager.instance.CaptureDayStartIfMissing();
            }
        }

        currDayStartMoney = dayStartMoney >= 0 ? dayStartMoney : NumericManager.instance.GetMoney();

        currDay = index;
        dayText.text = currDay.ToString();

        foreach (var day in dayList)
        {
            if (day.dayNumber == currDay)
            {
                foreach (VisitorOS v in day.visitorList)
                {
                    visitorList.Add(v);
                }
                foreach (var magicSO in day.magicSOList)
                {
                    ShopManager.instance.magicSOs.Add(magicSO);
                }
            }
        }
        
        yield return new WaitForSeconds(loadTime);

        ScreenFader.instance.FadeIn(ScreenFader.instance.defaultDuration);
        InGameSceneManger.instance.isShopOpen = false;
    }

    public void NextDay()
    {

        currDay++;
        CaptureDayStart();   // 新的一天从这里算起（此时还没有当天收入）
        if (MagicStudyManager.instance != null)
            MagicStudyManager.instance.CaptureDayStart();   // 卷轴进度也从这里算起
        if (SaveManager.instance != null)
            SaveManager.instance.SaveAll();

        //demo版本内容天数结束
        if (currDay >= 4)
        {
            demoEndText.SetActive(true);
            return;
        }

        ScreenFader.instance.FadeOut(ScreenFader.instance.defaultDuration, () => {
            StartCoroutine(LoadDay(currDay));
        });
    }

    public void CloseStroe()
    {
        TryTransition(ManageState.Rest);
    }

    void NextVisitor()
    {
        GameObject go =  Instantiate(visitorPrefab, startTrans.position, Quaternion.identity);
        VisitorState state = go.GetComponent<VisitorState>();
        VisitorOS visitorData;

        magicStick.OnCastMagicForRequire += state.ReceivingMagic;

        if (visitorList.Count == 0)
        {
            visitorData = merchant;
            state.OnExitTarget += CloseStroe;
        }
        else
        {
            int randomIndex = UnityEngine.Random.Range(0, visitorList.Count);
            visitorData = visitorList[randomIndex];
            visitorList.RemoveAt(randomIndex);
            state.OnExitTarget += NextVisitor;
        }
        visitor = go;
        currVisitorOS = visitorData;
        state.visitorData = visitorData;
        state.startTrans = startTrans;
        state.waitTrans = waitTrans;
        state.exitTrans = exitTrans;
        state.operateManager = this;
        state.Enter();
        
        TryTransition(ManageState.VisitorEnter);

        state.OnArriveTarget += DisplayRequireText;
        if (visitorData.enemySO != null)
            currEnemySO = visitorData.enemySO;

    }
    public VisitorOS GetCurrVisitorOS()
    {
        return currVisitorOS;
    }

    public void ChangeRequirementText(string text)
    {
        requirementText.GetComponent<Typewriter>().Play(text);
    }

    public void EnterBattle()
    {
        Debug.Log("进入战斗");
        if (isFirstBattle == true)
        {
            BattleCourseTooltip.SetActive(true);
            isFirstBattle = false;
        }

        TryTransition(ManageState.Battle);
        playerPanel.SetActive(true);
        enemyPanel.SetActive(true);
        CloseRequireText();
        battleButton.SetActive(false);
        enemyStatusUiTool.SetActive(true);
        roundEndButton.SetActive(true);
        playerFocusTrans.gameObject.SetActive(true);
        NumericManager.instance.playerHealthUI.SetActive(true);
        playerBuffManager.gameObject.SetActive(true);
        enemyBuffManager.gameObject.SetActive(true);
        currEnemySO = currVisitorOS.enemySO;
        enemyHealth.maxValue = currEnemySO.health;
        NumericManager.instance.SetEnemyData(currEnemySO.health);
        NumericManager.instance.ReSetPlayerHP();

        magicStick.SelectNearestCombatMagic();
        RefreshEnemyAction();
        NumericManager.instance.RefreshFocus();
        RefreshFocusPointUI();
    }

    public void NextRound()
    {
        if (manageState != ManageState.Battle)
            return;

        StartCoroutine(NextRoundWithDelay());
    }

    private IEnumerator NextRoundWithDelay()
    {
        yield return new WaitForSeconds(roundWaitTime);
        //执行意图
        foreach(var enemyAction in currEnemyActionSOs)
        {
            switch (enemyAction.intentType)
            {
                case IntentType.Attack:
                    NumericManager.instance.LossPlayerHP((int)currDamageContext.finalDamage);
                    AudioManager.instance.PlaySFXRandomPitch(enemyAttackSfx);
                    break;
                case IntentType.Buff:
                    BuffEffectManager.instance.ExecuteEnemeyEffect(enemyAction.buffSO);
                    AudioManager.instance.PlaySFXRandomPitch(enemyBuffSfx);
                    break;
            }
        }

        RefreshEnemyAction();
        NumericManager.instance.RefreshFocus();
        RefreshFocusPointUI();
    }

    private void RefreshEnemyAction()
    {
        currEnemyActionSOs.Clear();


        for (int i = 0; i < currEnemySO.actionCount; i++ )
        {

            List<EnemyActionSO> canActionList = new List<EnemyActionSO>();
            foreach(var action in currEnemySO.actions)
            {
                if (action.intentType != IntentType.Buff)
                {
                    canActionList.Add(action);
                }
                else if(!enemyBuffManager.Has(action.buffSO.buffName))
                {
                    canActionList.Add(action);
                }
            }

            EnemyActionSO currAction = canActionList[UnityEngine.Random.Range(0, canActionList.Count)];
            currEnemyActionSOs.Add(currAction);
            
        }

        RefreshShowEnemyAction();

    }

    public void RefreshShowEnemyAction()
    {
        foreach (var intention in IntentionPool)
        {
            Destroy(intention);
        }
        IntentionPool.Clear();


        foreach (var  action in currEnemyActionSOs)
        {
            GameObject go = Instantiate(enemyIntentionPrefab, enemyIntentionTrans);
            IntentionPool.Add(go);
            go.GetComponent<Image>().sprite = action.sprite;
            if (action.intentType == IntentType.Attack)
            {
                DamageContext damageContext = new DamageContext
                {
                    baseDamage = action.baseValue
                };
                NumericManager.instance.EnemyCalculateDamage(damageContext);
                go.GetComponentInChildren<TextMeshProUGUI>().text = ((int)damageContext.finalDamage).ToString();
                currDamageContext = damageContext;
            }
        }
    }

    public void UpadateMagicSlot()
    {
        foreach(var go in magicSlotList)
        {
            Destroy(go);
        }
        magicSlotList.Clear();

        

        foreach (var magicOS in magicStick.magicList)
        {
            if (manageState == ManageState.Battle && magicOS.magicType == MagicType.Noncombat)
                continue;

            GameObject go = Instantiate(magicSlotPrefab, magicSlotTrans);
            MagicSlot state = go.GetComponent<MagicSlot>();

            state.Init(magicOS);
            magicSlotList.Add(go);
        }

        UpdateMagicSlotLight(magicStick.GetCurrMagicSO().magicKey);
    }
    public void UpdateMagicSlotLight(string magicName)
    {
        foreach( var go in magicSlotList)
        {
            MagicSlot slot = go.GetComponent<MagicSlot>();
            if (slot.magicSO.magicKey == magicName)
            {
                slot.SetLightHigh();
            }
            else
            {
                slot.SetLightLow();
            }

        }
    }

    void RefreshFocusPointUI()
    {
        foreach(var go in playerFocusPointPool)
        {
            Destroy(go);
        }
        playerFocusPointPool.Clear();

        for (int i = 0; i < NumericManager.instance.playerFocusPointMax; i++)
        {
            GameObject go = Instantiate(playerFocusPrefab, playerFocusTrans);
            playerFocusPointPool.Add(go);
        }
    }

    public void SpendFocusPoint(int index)
    {
        int count = playerFocusPointPool.Count - index;
        NumericManager.instance.LossFocusPoint(index);
        for (int i = playerFocusPointPool.Count - 1; i >= count  && i >= 0; i--)
        {
            Destroy(playerFocusPointPool[i]);
            playerFocusPointPool.RemoveAt(i);
        }
    }

    public void UpdateEnemyHPUI(int _health)
    {
        enemyHealth.value = _health;
        enemyHealthText.text = enemyHealth.value.ToString();
    }

    public void EnemyDie()
    {
        NumericManager.instance.AddMoney(currVisitorOS.gold);
        Destroy(visitor);
        TryTransition(ManageState.VisitorExit);
        ExitBattle();
        
    }
    void ExitBattle()
    {
        foreach (var intention in IntentionPool)
        {
            Destroy(intention);
        }
        IntentionPool.Clear();

        playerPanel.SetActive(false);
        enemyPanel.SetActive(false);
        enemyStatusUiTool.SetActive(false);
        roundEndButton.SetActive(false);
        playerFocusTrans.gameObject.SetActive(false);
        NumericManager.instance.playerHealthUI.SetActive(false);
        
        playerBuffManager.gameObject.SetActive(false);
        enemyBuffManager.gameObject.SetActive(false);
        playerBuffManager.ClearEve();
        enemyBuffManager.ClearEve();
        currEnemySO = null;
        
        UpadateMagicSlot();

        if (manageState != ManageState.PlayerDie)
        NextVisitor();
    }

    public void DisplayRequireText()
    {
        requireTextUiTool.SetActive(true);
        ChangeRequirementText(L10n.Get(currVisitorOS.requirementText));

        if (currVisitorOS.isMerchant == true)
        {
            shopButton.gameObject.SetActive(true);
            quitShopButton.gameObject.SetActive(true);
            quitShopButton.onClick.AddListener(visitor.GetComponent<VisitorState>().Exit);
        }

        if (currEnemySO != null)
            battleButton.SetActive(true);

        //AudioManager.instance.PlaySFXRandomPitch(currVisitorOS.SpeakSfx);
    }
    public void CloseRequireText()
    {
        requireTextUiTool.SetActive(false);
    }

    public void UpdateMagicBookInfo(MagicSO _magicSO)
    {
        magicNameText.text = L10n.Get(_magicSO.magicName);
        magicImage.sprite = _magicSO.magicSprite;

        StringBuilder sb = new StringBuilder(1024);
        
        LocalizedString costFormatString = new LocalizedString();
        costFormatString.SetReference("UI_Texts", "Magic_Info_Cost");
        sb.Append(string.Format(L10n.Get(costFormatString), _magicSO.magicCost.ToString()));
        sb.Append("\n");

        LocalizedString damageFormatString = new LocalizedString();
        damageFormatString.SetReference("UI_Texts", "Magic_Info_Damage");
        if (_magicSO.magicDamage > 0)
        {
            sb.Append(string.Format(L10n.Get(damageFormatString), _magicSO.magicDamage.ToString()));
            sb.Append("\n");
        }

        LocalizedString speciaEffectsFormatString = new LocalizedString();
        speciaEffectsFormatString.SetReference("UI_Texts", "Magic_Info_Specia_Effects");

        sb.Append(string.Format(L10n.Get(speciaEffectsFormatString), L10n.Get(_magicSO.magicEffectInfo)));
        magicEffectText.text = sb.ToString();
        magicUtilityText.text = L10n.Get(_magicSO.magicUtilityInfo);


    }

    public void UpdateTextWithLanguageChange()
    {
        ChangeRequirementText(L10n.Get(currVisitorOS.requirementText));
        UpdateMagicBookInfo(magicStick.GetCurrMagicSO());
    }

    public void PlayerDie()
    {
        OnPlayerDie?.Invoke();

        TryTransition(ManageState.PlayerDie);
        NumericManager.instance.SetMoney(currDayStartMoney);
        ScreenFader.instance.FadeOut(ScreenFader.instance.defaultDuration, () => {
            ExitBattle();
            InGameSceneManger.instance.MoveToWork();
            StartCoroutine(LoadDay(currDay));
        });
    }

    public void TryTransition(ManageState next)
    {
        if (manageState == next)
            return;

        switch (next)
        {
            case ManageState.None:
                if (manageState == ManageState.Rest || manageState == ManageState.PlayerDie)
                    manageState = ManageState.None;
                else
                    Debug.LogError("非法迁移状态");
                break;
            case ManageState.VisitorEnter:
                if (manageState == ManageState.None || manageState == ManageState.VisitorExit)
                    manageState = ManageState.VisitorEnter;
                else
                    Debug.LogError("非法迁移状态");
                break;
            case ManageState.VisitorWait:
                if (manageState == ManageState.VisitorEnter)
                    manageState = ManageState.VisitorWait;
                else
                    Debug.LogError("非法迁移状态");
                break;
            case ManageState.VisitorExit:
                if (manageState == ManageState.VisitorWait || manageState == ManageState.Battle)
                    manageState = ManageState.VisitorExit;
                else
                    Debug.LogError("非法迁移状态");
                break;
            case ManageState.Battle:
                if (manageState == ManageState.VisitorWait)
                    manageState = ManageState.Battle;
                else
                    Debug.LogError("非法迁移状态");
                break;
            case ManageState.PlayerDie:
                if (manageState == ManageState.Battle)
                    manageState = ManageState.PlayerDie;
                else
                    Debug.LogError("非法迁移状态");
                break;
            case ManageState.Rest:
                if (manageState == ManageState.VisitorExit)
                    manageState = ManageState.Rest;
                else
                    Debug.LogError("非法迁移状态");
                break;
        }
    }

    public void ActiveMagicBook()
    {
        if (!isMagicBookOpen)
        {
            magicBook.SetActive(true);
            isMagicBookOpen = true;
        }
        else
        {
            magicBook.SetActive(false);
            isMagicBookOpen = false;
        }
    }

    public void Save()
    {
        SaveManager.instance.SetInt("currDay", currDay);
        // 存的是“本日开局”的快照，不是当前值：中途退出重进时按它回滚
        SaveManager.instance.SetInt("dayStartMoney", dayStartMoney);
        SaveManager.instance.SetStringList("dayStartMagicKeys", dayStartMagicKeys);
        // 法杖内容交给 MagicStick 自己存（按 magicKey，读档时反查 MagicSO）
    }

    public void Load()
    {
        currDay = SaveManager.instance.GetInt("currDay", 1);
        dayStartMoney = SaveManager.instance.GetInt("dayStartMoney", -1);
        dayStartMagicKeys = SaveManager.instance.GetStringList("dayStartMagicKeys") ?? new List<string>();
        justLoaded = true;
    }

    /// <summary>记录本日开局的金币与法术清单。</summary>
    private void CaptureDayStart()
    {
        dayStartMoney = NumericManager.instance.GetMoney();

        dayStartMagicKeys.Clear();
        if (magicStick != null && magicStick.magicList != null)
        {
            foreach (var magicSO in magicStick.magicList)
            {
                if (magicSO != null && !string.IsNullOrEmpty(magicSO.magicKey))
                    dayStartMagicKeys.Add(magicSO.magicKey);
            }
        }
    }

    /// <summary>把法杖内容回滚到本日开局（只回滚到快照里有的法术）。</summary>
    private void RestoreMagicToDayStart()
    {
        if (magicStick == null || magicStick.magicList == null ||
            dayStartMagicKeys == null || dayStartMagicKeys.Count == 0)
            return;

        var restored = new List<MagicSO>();
        foreach (string key in dayStartMagicKeys)
        {
            MagicSO magicSO = SaveManager.instance.GetMagicSO(key);
            if (magicSO != null && !restored.Contains(magicSO))
                restored.Add(magicSO);
        }

        if (restored.Count == 0)
            return;   // 一个都解析不出来就别动现有内容

        magicStick.magicList.Clear();
        magicStick.magicList.AddRange(restored);
        magicStick.magicIndex = Mathf.Clamp(magicStick.magicIndex, 0, magicStick.magicList.Count - 1);
        UpadateMagicSlot();
    }
}
