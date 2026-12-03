using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class  Element : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] SpriteRenderer sr;
    public ElementSO elementSO;
    public bool isPassElement; // 是否是通关元素

    private Camera mainCamera;
    private Rigidbody2D rb;

    private Vector3 offset;
    private Vector3 lastMousePos;
    private Vector2 throwVelocity;

    public UItemSlot closestSlot;
    private bool isDragging;
    public bool IsCanDrag;

    public event Action OnDrag;

    [Header("属性")]
    [SerializeField] private float absorbDistance;
    [SerializeField] private float impulseSpeed;


    private void Awake()
    {
        IsCanDrag = true;
        sr = GetComponentInChildren<SpriteRenderer>();
        mainCamera = Camera.main;
        rb = GetComponent<Rigidbody2D>();

        if (elementSO != null )
        {
            this.name = elementSO.name;
            sr.sprite = elementSO.sprite;
        }

    }

    public void Init(ElementSO _elementSO)
    {
        elementSO = _elementSO;
        sr.sprite = _elementSO.sprite;
    }

    // 鼠标按下：开始拖拽
    public void OnMouseDown()
    {
        if (IsCanDrag == false)
            return;
        if (OnDrag != null)
        {
            OnDrag(); // 触发拖拽事件，消除在前一个槽位留下的数据
            OnDrag -= closestSlot.UnlockLock;
            closestSlot = null;
        }
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;

        lastMousePos = Input.mousePosition;

        // 计算鼠标点与物体中心的偏移，防止一按鼠标物体就“弹”到鼠标中心
        Vector3 mouseWorldPos = GetMouseWorldPosition();
        offset = transform.position - mouseWorldPos;
        isDragging = true;
    }

    private void Update()
    {
        if (isDragging == false)
            return;

        Vector3 targetPos = GetMouseWorldPosition() + offset;
        transform.position = targetPos;

        // 计算鼠标这一帧的滑动速度 (甩动向量)
        Vector3 currentMousePos = Input.mousePosition;
        throwVelocity = (currentMousePos - lastMousePos);
        lastMousePos = currentMousePos;

        // 检测鼠标松开（等价于OnMouseUp）
        if (Input.GetMouseButtonUp(0))
            EndDrag();
    }


    // 鼠标松开：判定放置
    private void EndDrag()
    {
        isDragging = false;
        float minDistance = absorbDistance;

        // 寻找距离最近且满足吸附条件的槽位
        UItemSlot[] slots = FindObjectsOfType<UItemSlot>();
        foreach (var slot in slots)
        {
            float dist = Vector2.Distance(transform.position, slot.transform.position);
            if (dist <= slot.snapDistance && dist < minDistance)
            {
                minDistance = dist;
                closestSlot = slot;
            }
        }

        if (closestSlot != null && closestSlot.element == null)
        {
            // 吸附成功
            OnDrag += closestSlot.UnlockLock; // 订阅解锁事件
            rb.bodyType = RigidbodyType2D.Static;
            closestSlot.elementSO = elementSO; // 将元素信息传递给槽位
            closestSlot.element = this; // 将元素引用传递给槽位
            closestSlot.LockItem(transform);
            List<AudioClip> writeSfxList = AudioManager.instance.writeSfxList;
            AudioManager.instance.PlaySFXRandomPitch(writeSfxList[UnityEngine.Random.Range(0, writeSfxList.Count)]);
            return;
        }

        // 寻找距离最近且满足吸附条件和元素类型的元素框
        UIElementBox[] boxs = FindObjectsOfType<UIElementBox>();
        foreach (var box in boxs)
        {
            if (box.elementSO.elementName != elementSO.elementName)
                continue;
            float dist = Vector2.Distance(transform.position, box.transform.position);
            if (dist <= box.snapDistance && dist <= absorbDistance)
            {
                box.count++;
                box.UpdateText();
                Destroy(gameObject);
            }
        }

        {
            // 甩飞逻辑：将像素速度转换为世界速度，并施加冲量
            Vector2 force = throwVelocity.normalized * impulseSpeed; // 调整系数控制甩飞强度
            rb.AddForce(force, ForceMode2D.Impulse);

            // 随机给一个角速度，让它在空中翻滚
            rb.AddTorque(UnityEngine.Random.Range(-10f, 10f), ForceMode2D.Impulse);
        }
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        MagicStudyManager.instance.ChangeProperty(elementSO);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        MagicStudyManager.instance.ChangePropertyWithDefault();
    }

    // 将屏幕鼠标坐标转换为世界坐标
    private Vector3 GetMouseWorldPosition()
    {
        Vector3 mousePos = Input.mousePosition;
        return mainCamera.ScreenToWorldPoint(mousePos);
    }


}