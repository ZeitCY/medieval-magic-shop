using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ElementType
{
    Fire,   // 火
    Water,  // 水
    Air,    // 气
    Earth,  // 土
    Arcane  // 奥术/神秘
}

[CreateAssetMenu(fileName = "NewElement", menuName = "Configs/Element")]
public class ElementSO : ScriptableObject
{
    public Sprite sprite;
    public string elementName;
    public ElementType elementFirst;
    public ElementType elementSecond;
}
