using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIExitGameButton : MonoBehaviour
{
    Button button;
    void Start()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // 网页版没有进程可退，留着按钮只会让玩家以为坏了
        gameObject.SetActive(false);
        return;
#else
        button = GetComponent<Button>();
        button.onClick.AddListener(StartManager.instance.Quit);
#endif
    }

}
