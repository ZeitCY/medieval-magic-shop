using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpecialSfxUI : MonoBehaviour
{
    [SerializeField] List<AudioClip> clipList;

    public void PlaySpecialSfx()
    {
        if (clipList.Count == 0)
        {
            Debug.LogError("Œﬁ“Ù∆µ");
        }

        AudioManager.instance.PlaySFXRandomPitch(clipList[Random.Range(0,clipList.Count)]);
    }
}
