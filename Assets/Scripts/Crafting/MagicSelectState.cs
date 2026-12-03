using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements.Experimental;

public class MagicSelectState : MonoBehaviour
{
    public MagicSO magicSO;
    [SerializeField] private TextMeshProUGUI tmp;

    private void Start()
    {
        tmp = GetComponentInChildren<TextMeshProUGUI>();
        tmp.text = L10n.Get(magicSO.magicName);
    }

    public void SelectScroll()
    {
        Debug.Log(magicSO.magicKey);
        MagicStudyManager.instance.LoadScroll(magicSO.magicKey);
    }
}
