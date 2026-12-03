using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class MagicSlot : MonoBehaviour
{
    public MagicSO magicSO;
    private Image image;
    private TextMeshProUGUI magicName;
    private Light2D lt;
    

    private void Awake()
    {
        image = GetComponent<Image>();
        magicName = GetComponentInChildren<TextMeshProUGUI>();
        lt = GetComponentInChildren<Light2D>();
        
    }

    public void Init(MagicSO _magicSO)
    {
        magicSO = _magicSO;
        image.sprite = magicSO.magicSprite;
        magicName.text = L10n.Get(magicSO.magicName);
    }
    void Start()
    {
        
    }

    void Update()
    {
        
    }

    public void SetLightHigh()
    {

        //lt.intensity = 40;
    }

    public void SetLightLow()
    {
        //lt.intensity = 0;
    }
}
