using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DayOS", menuName = "Configs/DayOS")]
public class DayOS : ScriptableObject
{

    public int dayNumber;
    public List<VisitorOS> visitorList;
    public List<MagicSO> magicSOList;
}
