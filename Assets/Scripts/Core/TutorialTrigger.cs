using UnityEngine;

public class TutorialTrigger : MonoBehaviour
{


    [Header("教学提示 UI")]
    public GameObject tutorialTooltip;

    [Header("唯一标识")]
    public string pageId;

    void OnEnable()
    {
        string prefsKey = "Tutorial_" + pageId;

        // 如果没看过，就弹出来
        if (PlayerPrefs.GetInt(prefsKey, 0) == 0)
        {
            if (tutorialTooltip != null)
            {
                tutorialTooltip.GetComponent<CanvasGroup>().alpha = 1f;
                tutorialTooltip.GetComponent<CanvasGroup>().blocksRaycasts = true;

                Canvas.ForceUpdateCanvases();
            }

            // 记录已读
            PlayerPrefs.SetInt(prefsKey, 1);
            PlayerPrefs.Save();
        }
        else
        {
            if (tutorialTooltip != null)
            {
                tutorialTooltip.GetComponent<CanvasGroup>().alpha = 0;
                tutorialTooltip.GetComponent<CanvasGroup>().blocksRaycasts = false;
            }
        }
    }
}
