using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BuffType
{
    none,
    damage,
    defense
}

[CreateAssetMenu(fileName = "NewBufSO", menuName = "Configs/Buff")]
public class BuffSO : ScriptableObject
{
    public string buffName;
    public string description;
    public Sprite sprite;
    public BuffType buffType;
    public Effect Effect;
}
