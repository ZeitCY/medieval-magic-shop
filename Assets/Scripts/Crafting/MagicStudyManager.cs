using DG.Tweening.Core.Easing;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Rendering.UI;
using UnityEngine.UI;
public class MagicStudyManager : MonoBehaviour, ISaveable
{
    public static MagicStudyManager instance;
    public ElementConnectionManager connectionManager;

    [Header("魔法数据")]
    public List<MagicSO> magicSOs = new List<MagicSO>();

    [Header("属性显示")]
    [SerializeField] private UIElementproperty property1;
    [SerializeField] private UIElementproperty property2;

    [Header("元素图标")]
    [SerializeField] private Sprite fire;
    [SerializeField] private Sprite water;
    [SerializeField] private Sprite air;
    [SerializeField] private Sprite earth;
    [SerializeField] private Sprite defaultProperty;

    [Header("卷轴")]
    public List<GameObject> selectButton = new List<GameObject>();
    public Transform selectButtonTrans;
    public GameObject selectButtonPrefab;
    public MagicSO currMagicSO;
    public List<MagicSO> startMagicSOs = new();
    private Dictionary<string, Scroll> scrolls = new();

    [Space]
    [Header("魔法解锁")]
    public MagicStick magicStick;
    public GameObject finishButton;
    public GameObject reDrawButton;
    public List<UIElementBox> elementBoxes = new List<UIElementBox>();
    public GameObject elementPrefab;
    public GameObject passTooltip;
    public GameObject startTooltip;
    public GameObject secondCourseTooltip;
    public TextMeshProUGUI passText;
    public GameObject menuTooltip;
    public GameObject magicStudyMenu;
    
    public event Action OnScrollsChange;
    private string openedScrollKey;
    private int passCount = 0;
    private int courseCount = 2;
    private bool isFirstOpen = true;

    // 本日开局的卷轴快照：中途退出重进时按这个回滚，防止刷研习进度
    private ScrollSaveFile dayStartScrolls;


    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(this);
    }
    void Start()
    {
        foreach(var magicSO in startMagicSOs)
        {
            AddMgaic(magicSO);
        }

        currMagicSO = scrolls.First().Value.magicSO;
        UpdateMagicButton();
        OnScrollsChange += UpdateMagicButton;

        if (SaveManager.instance != null)
            SaveManager.instance.Register(this);

        OperateManager.instance.OnPlayerDie += QuitMagicStudy;

    }

    void AfterLoadStart()
    {
        if (isFirstOpen)
        {
            startTooltip.SetActive(true);
            isFirstOpen = false;
        }
    }

    void Update()
    {
        if (magicStick.magicList.Count == courseCount)
        {
            secondCourseTooltip.SetActive(true);
            courseCount = -1;
        }


        if (Input.GetKeyDown(KeyCode.Escape))
        {
            menuTooltip.SetActive(!menuTooltip.activeSelf);
        }
    }

    public void AddMgaic(MagicSO _magicSO)
    {
        scrolls[_magicSO.magicKey] = new Scroll(_magicSO);
        OnScrollsChange?.Invoke();
    }
    public void LoadScroll(string magicName)
    {
        //处理上个关卡的信息和元素残留
        SaveElementInfo();
        connectionManager.Empty(); 

        bool isChange = false;
        foreach (var magic in magicSOs)
        {
            if (magic.magicKey == magicName)
            {
                currMagicSO = magic;
                isChange = true;
            }
        }
        if (!isChange)
            Debug.Log("没有找到该卷轴");


        reDrawButton.SetActive(false);
        finishButton.SetActive(false);

        if (scrolls[currMagicSO.magicKey].isPass == false)
        {
            reDrawButton.SetActive(true);
            foreach (UIElementBox box in elementBoxes)
            {
                box.count = 1;
                foreach (var element in scrolls[currMagicSO.magicKey].scrollElements)
                {
                    if (element.elementSO.elementName == box.elementSO.elementName)
                    {
                        box.count = 0;
                    }
                }
                box.UpdateText();
            }
        }
       
        int count = currMagicSO.scrollElements.Count;

        //加载关卡元素
        for (int i = 0; i < count; i++)
        {
            ElementSO currElementSO = currMagicSO.scrollElements[i].elementSO;
            UItemSlot slot = connectionManager.uiTemSlot[currMagicSO.scrollElements[i].row][currMagicSO.scrollElements[i].col];
            GameObject element = Instantiate(elementPrefab);
            element.transform.position = slot.transform.position;

            element.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            slot.elementSO = currElementSO; // 将元素信息传递给槽位
            slot.element = element.GetComponent<Element>(); // 将元素引用传递给槽位
            slot.element.Init(currElementSO); // 初始化元素
            slot.LockItem(element.transform);
            slot.element.isPassElement = true; // 设置元素为通关元素
            slot.element.IsCanDrag = false; // 设置元素为不可拖动
            ElementConnectionManager.instance.ElementList.Add(element);
        }
        
        //加载玩家之前放置的元素
        if (scrolls[currMagicSO.magicKey].scrollElements != null)
        {
            for (int i = 0; i < scrolls[currMagicSO.magicKey].scrollElements.Count; i++)
            {
                ElementSO currElementSO = scrolls[currMagicSO.magicKey].scrollElements[i].elementSO;
                UItemSlot slot = connectionManager.uiTemSlot[scrolls[currMagicSO.magicKey].scrollElements[i].row][scrolls[currMagicSO.magicKey].scrollElements[i].col];
                GameObject element = Instantiate(elementPrefab);
                element.transform.position = slot.transform.position;

                element.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
                slot.elementSO = currElementSO; // 将元素信息传递给槽位
                slot.element = element.GetComponent<Element>(); // 将元素引用传递给槽位
                slot.element.OnDrag += slot.UnlockLock;
                slot.element.closestSlot = slot;
                slot.element.Init(currElementSO); // 初始化元素
                slot.LockItem(element.transform);

                //如果已完成该魔法的学习
                if (scrolls[currMagicSO.magicKey].isPass == true)
                    slot.element.IsCanDrag = false; // 设置元素为不可拖动

                ElementConnectionManager.instance.ElementList.Add(element);
            }
        }

        openedScrollKey = currMagicSO.magicKey;
        OnScrollsChange?.Invoke();
    }
    public void ReDraw()
    {

        scrolls[currMagicSO.magicKey].scrollElements.Clear();
        connectionManager.Empty();

        LoadScroll(currMagicSO.magicKey);
    }

    void SaveElementInfo()
    {
        // 只有“当前格子里展示的确实是已打开的那张卷轴”时才回写，
        // 否则开局空盘会把刚读进来的摆位清空
        if (currMagicSO == null || openedScrollKey != currMagicSO.magicKey)
            return;

        scrolls[currMagicSO.magicKey].scrollElements.Clear();

        for (int i = 0; i < connectionManager.uiTemSlot.Count; i++)
            {
                for (int j = 0; j < connectionManager.uiTemSlot[i].Count; j++)
                {
                    if (connectionManager.uiTemSlot[i][j].elementSO != null && connectionManager.uiTemSlot[i][j].element.isPassElement == false)
                    {
                    scrolls[currMagicSO.magicKey].scrollElements.Add(new ScrollElement(connectionManager.uiTemSlot[i][j].elementSO, i, j));
                    }
                }
            }
    }

    public void IsPass()
    {

        List<List<int>> sign = new List<List<int>>();

        for (int i = 0; i < 5; i++)
        {
            sign.Add(new List<int>());
            for (int j = 0; j  < 5; j++)
            {
                sign[i].Add(0);
            }
        }
        passCount = 0;
        DPSElement(currMagicSO.scrollElements[0].row, currMagicSO.scrollElements[0].col, sign);
    }

    void DPSElement(int row, int col, List<List<int>> sign)
    {
        if (sign[row][col] == 1)
        {
            return;
        }
        sign[row][col] = 1;
        if (connectionManager.uiTemSlot[row][col].element.isPassElement == true)
        {
            passCount++;
        }
        if (passCount == currMagicSO.scrollElements.Count && scrolls[currMagicSO.magicKey].isPass == false)
        {
            SetyPassButtonDispla(true);
            return;
        }
        else
        {
            SetyPassButtonDispla(false);
        }

        for (int i = 0; i < 3; i++)
        {
            int newRow = row + i - 1;
            for (int j = 0; j < 3; j++)
            {
                int newCol = col + j - 1;



                if (newRow >= 0 && newRow < 5 && newCol >= 0 && newCol < 5)
                {
                    if (connectionManager.uiTemSlot[newRow][newCol].elementSO == null)
                        continue;

                    ElementSO currElementSO = connectionManager.uiTemSlot[row][col].elementSO;
                    ElementSO elementSO = connectionManager.uiTemSlot[newRow][newCol].elementSO;

                    if (currElementSO.elementFirst == elementSO.elementFirst || currElementSO.elementFirst == elementSO.elementSecond || currElementSO.elementSecond == elementSO.elementFirst || currElementSO.elementSecond == elementSO.elementSecond)
                    {
                        DPSElement(newRow, newCol, sign);
                    }
                }
            }
        }
    }

    void SetyPassButtonDispla(bool isDisplay)
    {
        if (isDisplay)
            finishButton.SetActive(true);
        else
            finishButton.SetActive(false);
    }

    public void Pass()
    {
        passTooltip.SetActive(true);
        passCount = 0;
        LocalizedString formatString = new LocalizedString();
        formatString.SetReference("UI_Texts", "Tooltip_Pass");
        passText.text = string.Format(L10n.Get(formatString), L10n.Get(currMagicSO.magicName));

        scrolls[currMagicSO.magicKey].isPass = true;

        //给法杖添加法术
        magicStick.AddMagic(currMagicSO);

        LoadScroll(currMagicSO.magicKey);
        finishButton.SetActive(false);
        reDrawButton.SetActive(false);

        if (SaveManager.instance != null)
            SaveManager.instance.SaveAll();
    }

    public void UpdateMagicButton()
    {
        foreach(GameObject go in selectButton)
        {
            Destroy(go);
        }
        selectButton.Clear();

        foreach (var pair in scrolls)
        {
            GameObject button = Instantiate(selectButtonPrefab, selectButtonTrans);
            MagicSelectState state = button.GetComponent<MagicSelectState>();
            state.magicSO = pair.Value.magicSO;
            selectButton.Add(button);
            if (state.magicSO.magicKey == currMagicSO.magicKey)
            {
                button.GetComponent<Image>().color = new Color(1f,1f,1f,1f);
            }
            else
                button.GetComponent<Image>().color = new Color(1f,1f,1f,0.5f);
        }
    }

    public void ChangeProperty(ElementSO _elementSO)
    {
        switch (_elementSO.elementFirst)
        {
            case ElementType.Fire:
                property1.ChangeElement(fire);
                break;
            case ElementType.Water:
                property1.ChangeElement(water);
                break;
            case ElementType.Air:
                property1.ChangeElement(air);
                break;
            case ElementType.Earth:
                property1.ChangeElement(earth);
                break;
        }

        switch (_elementSO.elementSecond)
        {
            case ElementType.Fire:
                property2.ChangeElement(fire);
                break;
            case ElementType.Water:
                property2.ChangeElement(water);
                break;
            case ElementType.Air:
                property2.ChangeElement(air);
                break;
            case ElementType.Earth:
                property2.ChangeElement(earth);
                break;
        }
    }

    public void ChangePropertyWithDefault()
    {
        property1.ChangeElement(defaultProperty);
        property2.ChangeElement(defaultProperty);
    }
    public void QuitMagicStudy()
    {
        magicStudyMenu.SetActive(false);
    }

    public string SaveId => "MagicStudy";

    public void Save()
    {
        // 当前打开卷轴的即时摆位可能还没回写，先同步
        if (currMagicSO != null && openedScrollKey == currMagicSO.magicKey)
            SaveElementInfo();

        SaveManager.instance.SetInt("courseCount", courseCount);
        SaveManager.instance.SetBool("isFirstOpen", isFirstOpen);

        SaveManager.instance.SetJson("Scrolls", BuildSaveFile());

        // 存「本日开局」的快照；老存档没有快照就现记一个
        if (dayStartScrolls == null)
            dayStartScrolls = BuildSaveFile();
        SaveManager.instance.SetJson("ScrollsDayStart", dayStartScrolls);
    }

    //记录本日开局的卷轴状态（每天开始时由 OperateManager 调用）。
    public void CaptureDayStart()
    {
        if (currMagicSO != null && openedScrollKey == currMagicSO.magicKey)
            SaveElementInfo();

        dayStartScrolls = BuildSaveFile();
        if (SaveManager.instance != null)
            SaveManager.instance.SetJson("ScrollsDayStart", dayStartScrolls);
    }

    //只在还没有快照时记录
    public void CaptureDayStartIfMissing()
    {
        if (dayStartScrolls != null)
            return;
        CaptureDayStart();
    }

    private ScrollSaveFile BuildSaveFile()
    {
        ScrollSaveFile file = new ScrollSaveFile();
        foreach (var pair in scrolls)
        {
            Scroll scroll = pair.Value;
            if (scroll == null || scroll.magicSO == null)
                continue;

            ScrollSaveData data = new ScrollSaveData
            {
                magicKey = scroll.magicSO.magicKey,
                isPass = scroll.isPass
            };

            foreach (var element in scroll.scrollElements)
            {
                if (element == null || element.elementSO == null)
                    continue;
                data.elements.Add(new ScrollElementSaveData
                {
                    elementName = element.elementSO.elementName,
                    row = element.row,
                    col = element.col
                });
            }

            file.scrolls.Add(data);
        }

        return file;
    }

    public void Load()
    {
        // 优先用「本日开局」快照：中途退出重进时把当天学到的卷轴进度回滚掉
        ScrollSaveFile snapshot = SaveManager.instance.GetJson<ScrollSaveFile>("ScrollsDayStart");
        dayStartScrolls = snapshot;

        courseCount = SaveManager.instance.GetInt("courseCount", courseCount);
        isFirstOpen = SaveManager.instance.GetBool("isFirstOpen", isFirstOpen);

        ScrollSaveFile file = snapshot ?? SaveManager.instance.GetJson<ScrollSaveFile>("Scrolls");

        if (file == null || file.scrolls == null)
        {
            AfterLoadStart();
            return;
        }

        foreach (var data in file.scrolls)
        {
            if (data == null || string.IsNullOrEmpty(data.magicKey))
                continue;

            MagicSO magicSO = SaveManager.instance.GetMagicSO(data.magicKey);
            if (magicSO == null)
                continue;

            if (!scrolls.TryGetValue(data.magicKey, out Scroll scroll) || scroll == null)
            {
                // 商店买来的卷轴不在 startMagicSOs 里，按存档补回来
                scroll = new Scroll(magicSO);
                scrolls[data.magicKey] = scroll;
            }

            scroll.isPass = data.isPass;
            scroll.scrollElements.Clear();

            foreach (var element in data.elements)
            {
                ElementSO elementSO = ResolveElementSO(element.elementName);
                if (elementSO != null)
                    scroll.scrollElements.Add(new ScrollElement(elementSO, element.row, element.col));
            }
        }

        if (scrolls.Count > 0 && (currMagicSO == null || !scrolls.ContainsKey(currMagicSO.magicKey)))
            currMagicSO = scrolls.First().Value.magicSO;

        openedScrollKey = null;
        UpdateMagicButton();
        AfterLoadStart();
    }

    private ElementSO ResolveElementSO(string elementName)
    {
        if (string.IsNullOrEmpty(elementName))
            return null;

        foreach (var box in elementBoxes)
        {
            if (box != null && box.elementSO != null && box.elementSO.elementName == elementName)
                return box.elementSO;
        }

        foreach (var magic in magicSOs)
        {
            if (magic == null)
                continue;
            foreach (var element in magic.scrollElements)
            {
                if (element != null && element.elementSO != null && element.elementSO.elementName == elementName)
                    return element.elementSO;
            }
        }

        Debug.LogWarning($"[MagicStudy] 找不到 elementName={elementName} 的 ElementSO");
        return null;
    }
}
