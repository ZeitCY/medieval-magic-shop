using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ButtonClickUniversalSfx : MonoBehaviour
{
    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(PlayClick);
    }

    void PlayClick()
    {
        AudioManager.instance.PlaySFXRandomPitch(AudioManager.instance.uiCilp);
    }
}
