using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

public class ShopManager : MonoBehaviour
{
    public static ShopManager instance;

    [Header("商店UI")]
    public GameObject shopUiTool;
    public List<GameObject> shopSlot = new List<GameObject>();
    public List<GameObject> buyButton = new List<GameObject>();
    public GameObject shopSlotPrefab;
    public GameObject shopBuyButtonPrefab;
    public Transform shopBuyButtonTrans;
    public Transform shopSlotTrans;
    public List<Pair<Image, UIBuyButton>> buyUis;

    [Header("贩卖列表")]
    public List<MagicSO> magicSOs;

    void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void OpenShopUI()
    {
        shopUiTool.SetActive(true);
        UpdateBuyUIs();
    }
    public void CloseShopUI()
    {
        shopUiTool.SetActive(false);
    }

    public void UpdateBuyUIs()
    {
        foreach (var go in shopSlot)
        {
            Destroy(go);
        }
        foreach (var go in buyButton)
        {
            Destroy(go);
        }
        shopSlot.Clear();
        buyButton.Clear();


        for (int i = 0; i < magicSOs.Count; i++)
        {
            GameObject Slot = Instantiate(shopSlotPrefab, shopSlotTrans);
            GameObject button = Instantiate(shopBuyButtonPrefab, shopBuyButtonTrans);
            Image image = Slot.GetComponent<Image>();
            UIBuyButton state = button.GetComponent<UIBuyButton>();
            TextMeshProUGUI magicText = Slot.GetComponentInChildren<TextMeshProUGUI>();
            state.Init(magicSOs[i],image, magicText);
            shopSlot.Add(Slot);
            buyButton.Add(button);
        }
    }

    public void AddMagicOSs(MagicSO magicSO)
    {
        magicSOs.Add(magicSO);
        UpdateBuyUIs();
    }
    public void RemoveMagicOSs(MagicSO magicSO)
    {
        magicSOs.Remove(magicSO);
        UpdateBuyUIs();
    }

    public void Buy(MagicSO magicSO)
    {
        if (NumericManager.instance.money < magicSO.magicPrice)
        {
            LocalizedString buyFailText = new LocalizedString();
            buyFailText.SetReference("Floating_Texts", "Buy_Fail");
            NumericManager.instance.CreateFloatingText(transform.position, L10n.Get(buyFailText), Color.white);
            return;
        }

        NumericManager.instance.SpendMoney(magicSO.magicPrice);
        MagicStudyManager.instance.AddMgaic(magicSO);
        LocalizedString buySuccess = new LocalizedString();
        buySuccess.SetReference("Floating_Texts", "Buy_Success");
        NumericManager.instance.CreateFloatingText(transform.position, L10n.Get(buySuccess)+ " " + L10n.Get(magicSO.magicName), Color.white);
        RemoveMagicOSs(magicSO);

        // 买到新法术立刻落盘，避免直接退出丢掉解锁
        if (SaveManager.instance != null)
            SaveManager.instance.SaveAll();
    }
}
