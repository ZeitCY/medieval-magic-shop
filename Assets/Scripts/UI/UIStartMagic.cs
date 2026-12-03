using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements.Experimental;

public class UIStartMagic : MonoBehaviour
{
    public GameObject magic;
    public CanvasGroup magicCG;
    // Start is called before the first frame update
    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void StartMagic()
    {
        if (magic != null)
        {
            magic.SetActive(true);
            magicCG.blocksRaycasts = true;
            MagicStudyManager.instance.LoadScroll(MagicStudyManager.instance.currMagicSO.magicKey);
        }
    }
    public void ExitMagic()
    {
        magicCG.blocksRaycasts = false;
    }
}
