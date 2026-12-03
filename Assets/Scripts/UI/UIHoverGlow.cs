using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
public class UIHoverGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject Glow;
    void Start()
    {
        
    }

    void Update()
    {
        
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Glow != null) 
            Glow.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (Glow != null)
            Glow.SetActive(false);
    }
}
