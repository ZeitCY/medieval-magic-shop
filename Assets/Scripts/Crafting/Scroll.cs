using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Scroll
{
    public Scroll(MagicSO _magicSO) { magicSO = _magicSO; }

    public MagicSO magicSO;
    public List<ScrollElement> scrollElements = new();
    public bool isPass = false;
}
