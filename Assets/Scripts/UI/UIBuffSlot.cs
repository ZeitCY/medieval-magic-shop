using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIBuffSlot : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
{
    public UIBuffTooltip buffTooltip;
    private Sprite sprite;
    private string buffName;
    private string description;


    private Image image;

    private void Awake()
    {
        image = GetComponent<Image>();
        buffTooltip = OperateManager.instance.buffTooltip;
    }

    public void Init(BuffSO buffSO)
    {
        sprite = buffSO.sprite;
        buffName = buffSO.buffName;
        description = buffSO.description;

        image.sprite = sprite;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        buffTooltip.SetText(buffName, description);
        buffTooltip.Show();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        buffTooltip.SetText("", "");
        buffTooltip.Hide();
    }
}
