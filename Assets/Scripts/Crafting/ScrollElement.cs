using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ScrollElement
{
    public ScrollElement(ElementSO _elementSO,int _row,int _col)
    {
        elementSO = _elementSO;
        row = _row;
        col = _col;
    }

    public ElementSO elementSO;
    public int row;
    public int col;
}
