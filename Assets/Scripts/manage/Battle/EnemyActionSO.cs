using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum IntentType
{
    Attack,
    Buff,
}
[CreateAssetMenu(fileName = "New Action", menuName = "Configs/Aciton")]
public class EnemyActionSO : ScriptableObject
{
    public int baseValue;
    public IntentType intentType;
    public BuffSO buffSO;
    public Sprite sprite;
}
