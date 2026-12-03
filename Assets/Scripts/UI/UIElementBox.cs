using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIElementBox : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
{
    public ElementSO elementSO;

    [Header("元素框")]
    public int count;
    public float snapDistance;
    [SerializeField] private TextMeshProUGUI countText;

    private Image image;
    public GameObject elementPrefab; // 拖拽时生成的预制件
    public ElementConnectionManager connectionManager;

    private void Start()
    {
        connectionManager = ElementConnectionManager.instance;
        image = GetComponent<Image>();
        countText = GetComponentInChildren<TextMeshProUGUI>();
        image.sprite = elementSO.sprite;
        count = 1;
        UpdateText();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (count == 0)
            return;


        GameObject newElement = Instantiate(elementPrefab, this.transform.position, Quaternion.identity);

        connectionManager.ElementList.Add(newElement); // 将新生成的元素添加到 ElementPool 中

        count--;
        UpdateText();

        // 获取预制件上的拖拽脚本，手动开始拖拽
        Element element = newElement.GetComponent<Element>();
        if (element != null)
        {
            element.Init(elementSO);
            element.OnMouseDown();
        }
    }

    public void UpdateText()
    {
        countText.text = count.ToString();
        if (count == 0)
            countText.color = Color.red;
        else
            countText.color = Color.black;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        MagicStudyManager.instance.ChangeProperty(elementSO);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        MagicStudyManager.instance.ChangePropertyWithDefault();
    }
}
