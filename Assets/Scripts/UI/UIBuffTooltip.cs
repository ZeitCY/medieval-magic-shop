using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UIBuffTooltip : MonoBehaviour
{
    [Header("引用")]
    public Canvas canvas;              // 文本框所在的 Canvas
    public RectTransform tooltip;      // 文本框的 RectTransform

    [Header("偏移")]
    public float offsetX = 16f;        // 与鼠标的水平间距
    public float offsetY = 0f;         // 垂直偏移（0 表示与鼠标同高）

    public TextMeshProUGUI nameText;
    public TextMeshProUGUI describeText;

    private RectTransform canvasRect;
    private CanvasGroup canvasGroup;

    void Awake()
    {
        canvasRect = canvas.transform as RectTransform;
        // 自动补一个 CanvasGroup，用来控制显隐和射线穿透
        canvasGroup = tooltip.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = tooltip.gameObject.AddComponent<CanvasGroup>();
    }

    void Update()
    {
        //屏幕坐标 → Canvas 本地坐标
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            Input.mousePosition,
            cam,
            out localPoint);

        //判断放左还是放右（用屏幕坐标判断，直观）
        float halfWidth = tooltip.rect.width * 0.5f;
        bool putLeft = Input.mousePosition.x - offsetX - tooltip.rect.width >= 0f;

        //切换 Pivot 实现左右翻转
        tooltip.pivot = putLeft
            ? new Vector2(1f, 0.5f)   // 右边缘对齐鼠标 → 文本框在左边
            : new Vector2(0f, 0.5f);  // 左边缘对齐鼠标 → 文本框在右边

        //设置位置
        float x = putLeft ? -offsetX : offsetX;
        tooltip.anchoredPosition = localPoint + new Vector2(x, offsetY);
    }

    public void SetText(string name, string describe)
    {
        nameText.text = name;
        describeText.text = describe;
    }

    public void Show()
    {
        gameObject.SetActive(true);
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = false;  // 不挡鼠标射线
        canvasGroup.interactable = false;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        canvasGroup.alpha = 0f;
    }
}

