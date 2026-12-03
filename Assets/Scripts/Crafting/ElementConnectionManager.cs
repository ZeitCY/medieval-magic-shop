using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class ElementConnectionManager : MonoBehaviour
{
    public static ElementConnectionManager instance;

    public List<UItemSlot> element1 = new List<UItemSlot>();
    public List<UItemSlot> element2 = new List<UItemSlot>();
    public List<UItemSlot> element3 = new List<UItemSlot>();
    public List<UItemSlot> element4 = new List<UItemSlot>();
    public List<UItemSlot> element5 = new List<UItemSlot>();

    public List<List<UItemSlot>> uiTemSlot = new List<List<UItemSlot>>();
    public List<GameObject> ElementList = new List<GameObject>();
    private List<LineRenderer> lineRenderers = new List<LineRenderer>();
    public Transform lineTrans;

    [Header("材质（Sprites/Default 即可）")]
    public Material lineMaterial;

    [Header("默认线宽")]
    public float defaultWidth = 0.03f;
    public Color color;


    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(this);


    }
    void Start()
    {
        uiTemSlot.Add(element1);
        uiTemSlot.Add(element2);
        uiTemSlot.Add(element3);
        uiTemSlot.Add(element4);
        uiTemSlot.Add(element5);

        for (int i = 0; i  < uiTemSlot.Count; i++)
            for (int j = 0; j < element1.Count;j++)
            {
                uiTemSlot[i][j].Start();
                uiTemSlot[i][j].row = i;
                uiTemSlot[i][j].col = j;
            }
    }

    void Update()
    {
    }

    public LineRenderer DrawLine(Vector3 start, Vector3 end)
    {
        return instance.InternalDraw(start, end);
    }
    private LineRenderer InternalDraw(Vector3 start, Vector3 end)
    { 
        GameObject go = new GameObject("Line");
        go.transform.SetParent(lineTrans);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.material = lineMaterial;
        lr.textureMode = LineTextureMode.Stretch;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.alignment = LineAlignment.View;    
        lr.sortingLayerName = "内层UI";   
        lr.sortingOrder = 200; 

        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);

        lr.startWidth = defaultWidth;
        lr.endWidth = defaultWidth;
        lr.startColor = color;
        lr.endColor = color;
        lr.enabled = true;

        lineRenderers.Add(lr);

        return lr;
    }

    public void ReLink()
    {
        foreach (var line in lineRenderers)
        {
            Destroy(line.gameObject);
        }
        lineRenderers.Clear();

        foreach  ( var uiTemSlotRow in uiTemSlot)
            foreach( var uiTemSlot in  uiTemSlotRow)
            {
                uiTemSlot.IsLink();
            }

        MagicStudyManager.instance.IsPass();
    }

    public void Empty()
    {
        foreach (var line in lineRenderers)
        {
            Destroy(line.gameObject);
        }
        lineRenderers.Clear();

        foreach (var element in ElementList)
        {
            Destroy(element);
        }

        foreach(var uiTemSlotRow in uiTemSlot)
            foreach(var uiTemSlot in uiTemSlotRow)
            {
                uiTemSlot.elementSO = null;
                uiTemSlot.element = null;
                uiTemSlot.lt.intensity = 0;
            }
    }
}
