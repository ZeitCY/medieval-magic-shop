using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ISaveable
{
    string SaveId { get; }

    void Save();

    void Load();
}