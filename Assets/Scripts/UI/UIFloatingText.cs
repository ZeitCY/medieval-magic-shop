using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static Unity.Burst.Intrinsics.X86.Avx;

public class UIFloatingText : MonoBehaviour
{
    [Header("动画参数")]
    public float riseDistance = 1.5f;   // 上浮距离
    public float duration = 1.0f;       // 总时长
    public float fadeStartRatio = 0.4f; // 前 40% 保持不透明，之后才开始淡出

    public TextMeshPro tmp;

    void Awake()
    {
        tmp = GetComponent<TextMeshPro>();
    }

    void Start()
    {
        
    }


    void Update()
    {
        
    }

    public void SetText(string text, Color color)
    {
        tmp.text = text;
        tmp.color = new Color(color.r, color.g, color.b, 1f);

        Vector3 startPos = transform.position;
        Vector3 endPos = startPos + Vector3.up * riseDistance;

        Sequence seq = DOTween.Sequence();

        // 1) 上浮
        seq.Append(transform.DOMove(endPos, duration)
            .SetEase(Ease.OutCubic));

        // 2) 延迟一段时间再淡出（和上浮同时进行）
        seq.Join(tmp.DOFade(0f, duration * (1f - fadeStartRatio))
            .SetDelay(duration * fadeStartRatio)
            .SetEase(Ease.InQuad));

        // 3) 结束销毁
        seq.OnComplete(() => Destroy(gameObject));
    }
}
