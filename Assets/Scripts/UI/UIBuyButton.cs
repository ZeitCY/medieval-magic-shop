using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIBuyButton : MonoBehaviour
{
    public Image image;
    public MagicSO magicSO;
    public TextMeshProUGUI magicText;
    public TextMeshProUGUI priceText;

    public void Start()
    {
        priceText = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void Init(MagicSO _magicSO, Image _image, TextMeshProUGUI _MagicText)
    {
        image = _image;
        magicSO = _magicSO;
        image.sprite = magicSO.magicSprite;
        magicText = _MagicText;
        priceText.text = magicSO.magicPrice.ToString();
        magicText.text = L10n.Get(magicSO.magicName);
    }
    public void OnClickBuy()
    {
        if (magicSO == null) 
            return;

        ShopManager.instance.Buy(magicSO);
    }
    public void UpadateBuyUI()
    {
        magicText.text = L10n.Get(magicSO.magicName);
        priceText.text = "$" + magicSO.magicPrice.ToString();
    }
}
