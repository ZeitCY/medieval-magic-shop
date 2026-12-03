using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
public enum MagicType
{
    Ray,
    Buff,
    Special,
    Noncombat
}

[CreateAssetMenu(fileName = "NewMagicSO", menuName = "Configs/Magic")]
public class MagicSO : ScriptableObject
{
    public LocalizedString magicName;
    public string magicKey;
    public Sprite magicSprite;
    public int magicCost;
    public Color magicColor;
    public BuffSO magicBuffSO;
    public MagicType magicType;
    public int magicDamage;
    public int magicPrice;
    public Sprite magicRaySprite;
    public LocalizedString magicEffectInfo;
    public LocalizedString magicUtilityInfo;
    public AudioClip magicClip;

    [Header("元素坐标与数据")]
    public List<ScrollElement> scrollElements;

}
