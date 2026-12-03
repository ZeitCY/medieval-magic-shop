using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(fileName = "NewVisitorOS", menuName = "Configs/Visitor")]
public class VisitorOS : ScriptableObject
{
    public int visitorID;
    public int gold;
    public int bestGold;
    public int badGold;
    public LocalizedString requirementText;
    public List<string> requirementMagic;
    public string bestRequirementMagic;
    public Sprite sprite;
    public EnemySO enemySO;
    public bool isMerchant;
    public AudioClip SpeakSfx;
}
