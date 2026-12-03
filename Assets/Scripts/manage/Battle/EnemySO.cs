using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Enemy", menuName = "Configs/EnemySO")]
public class EnemySO : ScriptableObject
{
    public string enemyName;
    public int health;
    public int actionCount;
    public List<EnemyActionSO> actions;
}
