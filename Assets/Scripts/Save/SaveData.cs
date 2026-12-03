using System;
using System.Collections.Generic;

/// 存档用的纯数据类。JsonUtility 不能序列化 ScriptableObject 引用，
/// 所以这里只存可重建的字符串/数值，读档时再反查 MagicSO / ElementSO。

[Serializable]
public class ScrollElementSaveData
{
    public string elementName;
    public int row;
    public int col;
}

[Serializable]
public class ScrollSaveData
{
    public string magicKey;
    public bool isPass;
    public List<ScrollElementSaveData> elements = new List<ScrollElementSaveData>();
}

[Serializable]
public class ScrollSaveFile
{
    public List<ScrollSaveData> scrolls = new List<ScrollSaveData>();
}
