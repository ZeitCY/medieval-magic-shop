using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class UITextOutline : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Material material;

    private void Start()
    {
        material = GetComponent<TextMeshProUGUI>().fontMaterial;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        material.SetFloat("_OutlineWidth", 0.1f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        material.SetFloat("_OutlineWidth", 0f);
    }
}
