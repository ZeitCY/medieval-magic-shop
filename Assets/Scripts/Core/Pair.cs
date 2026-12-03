using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable] // 必须加上这个特性
public class Pair<T1, T2>
{
    public T1 key;
    public T2 value;
}
