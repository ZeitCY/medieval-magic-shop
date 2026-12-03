using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIChangeLanguageButton : MonoBehaviour
{
    public void ChangeLanguage()
    {
        LanguageManager.instance.SwitchLanguage();
    }
}
