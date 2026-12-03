using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

public class UIBed : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler,IPointerUpHandler
{
    public Material sharedGlowMaterial; // 共享的基础材质
    public Color color;
    public GameObject endTooltik;

    private SpecialSfxUI specialSfxUI;
    private SpriteRenderer spriteRenderer;
    private MaterialPropertyBlock propertyBlock;
    public LocalizedString localizedString;

    void Start()
    {
        specialSfxUI = GetComponent<SpecialSfxUI>();

        spriteRenderer = GetComponent<SpriteRenderer>();
        // 让渲染器使用共享的基础材质
        spriteRenderer.sharedMaterial = sharedGlowMaterial;

        propertyBlock = new MaterialPropertyBlock();
        // 先获取当前的属性块，避免覆盖其他设置
        spriteRenderer.GetPropertyBlock(propertyBlock);

        // 设置本物体独立的属性
        propertyBlock.SetFloat("_IsOutlineEnabled", 0);

        // 应用属性块
        spriteRenderer.SetPropertyBlock(propertyBlock);


    }

    public void OnPointerDown(PointerEventData eventData)
    {

        color = spriteRenderer.color;
        spriteRenderer.color = NumericManager.instance.grayColor;
    }
    public void OnPointerUp(PointerEventData eventData)
    {
        if (OperateManager.instance.manageState != ManageState.Rest)
        {
            NumericManager.instance.CreateFloatingText(transform.position, L10n.Get(localizedString), Color.red);
        }
        else
        {
            specialSfxUI.PlaySpecialSfx();
            endTooltik.SetActive(true);
        }
        spriteRenderer.color = color;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        propertyBlock.SetFloat("_IsOutlineEnabled", 1);
        spriteRenderer.SetPropertyBlock(propertyBlock);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        propertyBlock.SetFloat("_IsOutlineEnabled", 0);
        spriteRenderer.SetPropertyBlock(propertyBlock);
    }

}

