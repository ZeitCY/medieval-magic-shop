using System;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

public class LanguageManager : MonoBehaviour
{
    public static LanguageManager instance;
    [SerializeField] private Locale englishLocale;
    [SerializeField] private Locale chineseLocale;
    public Action OnLanguageChange;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(this);

        DontDestroyOnLoad(gameObject);
    }
    void Start()
    {

    }
    public void SwitchLanguage()
    {
        Locale currentLocale = LocalizationSettings.SelectedLocale;
        Locale targetLocale = (currentLocale == englishLocale) ? chineseLocale : englishLocale;

        LocalizationSettings.SelectedLocale = targetLocale;
        OnLanguageChange?.Invoke();
    }


}
