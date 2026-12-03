using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIElementproperty : MonoBehaviour
{
    private Image image;

    private void Start()
    {
        image = GetComponent<Image>();
    }

    public void ChangeElement(Sprite _sprite)
    {
        if (image != null)
            image.sprite = _sprite;
    }
}
