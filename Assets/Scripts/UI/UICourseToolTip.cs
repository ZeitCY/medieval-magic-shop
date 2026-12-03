using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

public class UICourseToolTip : MonoBehaviour
{
    public TextMeshProUGUI UiToolTik;

    public string nextTextKey;

    public void Next()
    {
        string translatedText = LocalizationSettings.StringDatabase.GetLocalizedString("UI_Texts", nextTextKey);
        UiToolTik.text = translatedText;

        Canvas.ForceUpdateCanvases();
    }


}
