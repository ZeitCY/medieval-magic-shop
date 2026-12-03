using UnityEngine;
using UnityEngine.Localization;
using TMPro;
using UnityEngine.UI; // 用于强制刷新布局

public class DynamicLocalizedText : MonoBehaviour
{
    public TextMeshProUGUI targetText;

    public LocalizedString localizedString;

    void OnEnable()
    {
        localizedString.StringChanged += UpdateText;
    }

    void OnDisable()
    {
        localizedString.StringChanged -= UpdateText;
    }

    //设置 Key
    public void SetKey(string tableName, string entryKey)
    {
        localizedString.SetReference(tableName, entryKey);
        localizedString.RefreshString();
    }

    private void UpdateText(string newText)
    {
        if (targetText == null) return;

        targetText.text = newText;
    }
}
