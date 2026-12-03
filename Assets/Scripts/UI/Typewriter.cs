using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Typewriter : MonoBehaviour
{
    public float charsPerSecond = 30f;
    
    TextMeshProUGUI _text;
    Tween _tween;

    void Awake() => _text = GetComponent<TextMeshProUGUI>();

    public void Play(string content)    
    {
        _tween?.Kill();

        _text.text = content;
        _text.ForceMeshUpdate();
        int total = _text.textInfo.characterCount;//获取总字符数
        _text.maxVisibleCharacters = 0; //设置当前可见字符数为0，开始打字机效果（逐步提高maxVisibleCharacters的值，直到达到total）

        float duration = charsPerSecond > 0f ? total / charsPerSecond : 0f;

        //这个DoTween本质上来说就是不断推高maxVisibleCharacters的值，直到达到total
        _tween = DOTween.To(
                () => _text.maxVisibleCharacters,
                x => _text.maxVisibleCharacters = x,
                total,
                duration)
            .SetEase(Ease.Linear)//线性提高
            .SetLink(gameObject);

        _tween.OnComplete(() => _tween = null);
    }
}
