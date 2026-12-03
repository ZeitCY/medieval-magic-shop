using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;

public class UItemSlot : MonoBehaviour
{
    public int row;
    public int col;
    public Light2D lt;
    public Element element;
    public ElementSO elementSO;
    private ElementConnectionManager connectionManager;
    

    private List<int> index = new List<int>() { -1, 0, 1 };

    [Tooltip("吸附范围半径")]
    public float snapDistance;

    public void Start()
    {
        lt = GetComponentInChildren<Light2D>();
        lt.intensity = 0;
        connectionManager = ElementConnectionManager.instance;
    }

    void Update()
    {
    }

    // 松手时锁定到中心
    public void LockItem(Transform itemTransform)
    {
        itemTransform.position = transform.position;
        itemTransform.SetParent(transform); // 成为槽位子物体
        connectionManager.ReLink();
    }

    public void UnlockLock()
    {
        elementSO = null;
        element = null;
        lt.intensity = 0;

        connectionManager.ReLink();
    }

    public void IsLink()
    {
        bool isLt = false;
        if (elementSO == null)
            return;

        for (int i = 0; i < 3; i++)
        {
            int currRow = row + index[i];
            if (currRow < 0 || currRow > 4)
                continue;

            for (int j = 0; j < 3; j++)
            {
                int currCol = col + index[j];


                if (currCol == col && currRow == row)
                    continue;

                if (currCol < 0 || currCol > 4)
                    continue;


                if (connectionManager.uiTemSlot[currRow][currCol].elementSO == null)
                    continue;


                ElementType first = connectionManager.uiTemSlot[currRow][currCol].elementSO.elementFirst;
                ElementType second = connectionManager.uiTemSlot[currRow][currCol].elementSO.elementSecond;



                if (first == elementSO.elementFirst || first == elementSO.elementSecond || second == elementSO.elementFirst || second == elementSO.elementSecond)
                {
                    isLt = true;

                    connectionManager.DrawLine(transform.position, connectionManager.uiTemSlot[currRow][currCol].transform.position);
                }
            }
        }

        if (isLt == true)
            lt.intensity = 400;
        else
            lt.intensity = 0;
    }

}
