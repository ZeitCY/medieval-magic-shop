using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Rendering;


using UnityEngine.UIElements.Experimental;
public class MagicStick : MonoBehaviour, ISaveable
{
    public float magicRaySpeed;
    public float impulseSpeed;
    public GameObject rayPrefab;
    public GameObject FloatingTextPrefab;
    public List<MagicSO> magicList;
    public List<GameObject> magicSlotList;
    public OperateManager operateManager;
    public BuffEffectManager magicEffectManager;
    [SerializeField] private Transform target;
    public int magicIndex = 0;
    private Vector3 lastMousePos;
    private Vector2 throwVelocity;
    
    private Camera mCamera;
    private Rigidbody2D rb;
    private bool isComing;
    private bool isHold;
    private bool isRaying;
    public Action<string> OnCastMagicForRequire;
    public List<AudioClip> SwitchMagicWithBookSfxList;
    public AudioClip SwitchMagicSfx;
    public Transform workSpecialEffectsTrans;
    public Transform storeSpecialEffectsTrans;
    public Transform magicRayTrans;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        mCamera = Camera.main;

        if (SaveManager.instance != null)
            SaveManager.instance.Register(this);
    }
    private void Update()
    {
        Vector2 scroll = Input.mouseScrollDelta;
        Vector3 currentMousePos = Input.mousePosition;
        throwVelocity = (currentMousePos - lastMousePos);
        lastMousePos = currentMousePos;

        if (Input.GetMouseButtonUp(1))
        {
            Cursor.visible = true;
            isHold = false;
            isComing = false;
            rb.bodyType = RigidbodyType2D.Dynamic;
            // 甩飞逻辑：将像素速度转换为世界速度，并施加冲量
            Vector2 force = throwVelocity.normalized * impulseSpeed; // 调整系数控制甩飞强度
            rb.AddForce(force, ForceMode2D.Impulse);

            // 随机给一个角速度，让它在空中翻滚
            rb.AddTorque(UnityEngine.Random.Range(-10f, 10f), ForceMode2D.Impulse);
        }

        if (Input.GetMouseButtonDown(1))
        {
            isComing = true;
        }

        if (isComing && !isHold)
        {
            StickComing();
        }

        if (isHold == true)
        {
            holdStick();
        }

        SwitchMagic(scroll);
    }

    private void SwitchMagic(Vector2 scroll)
    {
        //检测到鼠标滚动，切换当前魔法类型
        if (scroll.y != 0f && isHold)
        {
            AdjustMagicIndex(scroll.y);

            if (operateManager.manageState == ManageState.Battle)
            {
                //战斗中时切换到下/上一个战斗魔法
                if (magicList[magicIndex].magicType == MagicType.Noncombat)
                {
                    for (int i = 0; magicList[magicIndex].magicType == MagicType.Noncombat && i <= magicList.Count; i++)
                    {
                        AdjustMagicIndex(scroll.y);

                        if (i == magicList.Count)
                        {
                            Debug.LogError("无战斗可用魔法");
                            break;
                        }
                    }
                }
            }

            NumericManager.instance.CreateFloatingText(new Vector2(transform.position.x, transform.position.y + 1), L10n.Get(magicList[magicIndex].magicName), magicList[magicIndex].magicColor);

            operateManager.UpdateMagicSlotLight(magicList[magicIndex].magicKey);
            operateManager.UpdateMagicBookInfo(magicList[magicIndex]);

            if (operateManager.IsMagicBookOpen)
                AudioManager.instance.PlaySFXRandomPitch(SwitchMagicWithBookSfxList[UnityEngine.Random.Range(0, SwitchMagicWithBookSfxList.Count)]);
            else
                AudioManager.instance.PlaySFXRandomPitch(SwitchMagicSfx);
        }
    }

    public void SelectNearestCombatMagic()
    {
        for (int i = 0; magicList[magicIndex].magicType == MagicType.Noncombat && i <= magicList.Count; i++)
        {
            AdjustMagicIndex(1f);

            if (i == magicList.Count)
            {
                Debug.LogError("无战斗可用魔法");
                break;
            }
        }
        operateManager.UpdateMagicSlotLight(magicList[magicIndex].magicKey);
        operateManager.UpdateMagicBookInfo(magicList[magicIndex]);
    }

    public MagicSO GetCurrMagicSO()
    {
        return magicList[magicIndex];
    }

    void AdjustMagicIndex(float scrolly)
    {
        if (scrolly < 0)
            magicIndex++;
        if (scrolly > 0)
            magicIndex--;
        if (magicIndex >= magicList.Count)
        {
            magicIndex = 0;
        }
        if (magicIndex < 0)
        {
            magicIndex = magicList.Count - 1;
        }
    }
    void StickComing()
    {

        rb.bodyType = RigidbodyType2D.Static;
        Vector2 mousePos = Input.mousePosition;
        mousePos = mCamera.ScreenToWorldPoint(mousePos);

        this.transform.position = Vector2.MoveTowards(this.transform.position, mousePos, Time.deltaTime * 10);

        if (Vector2.Distance(transform.position, mousePos) < 0.1)
        {
            transform.position = mousePos;
            isComing = false;
            isHold = true;
        }
    }

    void holdStick()
    {
        // 让魔法棒旋转到一定角度，模拟飞来后握持
        Vector3 euler = transform.localEulerAngles;
        euler.z = 25f;
        transform.localEulerAngles = euler;
        Cursor.visible = false;

        rb.bodyType = RigidbodyType2D.Static;
        Vector2 mousePos = Input.mousePosition;
        mousePos = mCamera.ScreenToWorldPoint(mousePos);
        transform.position = mousePos;

        // 只在松开左键的这一帧施法
        if (!Input.GetMouseButtonUp(0))
            return;

        if (!TryGetCurrentMagic(out MagicSO magic))
            return;

        bool isRay = magic.magicType == MagicType.Ray;
        bool castSucceeded;

        // 魔法研究室：射线按固定方向飞，非射线只放特效
        if (InGameSceneManger.instance == null || InGameSceneManger.instance.sceneState == SceneState.Work)
        {
            castSucceeded = isRay ? SpawnRay(false) : true;
        }
        else
        {
            switch (operateManager.manageState)
            {
                case ManageState.Battle:
                    castSucceeded = CastInBattle(magic, isRay);
                    break;

                case ManageState.VisitorWait:
                    castSucceeded = CastForVisitor(magic, isRay);
                    break;

                case ManageState.Rest:
                    // 关店后自由施法：与魔法研究室一致（射线按固定方向飞，非射线只放特效）
                    castSucceeded = isRay ? SpawnRay(false) : true;
                    break;

                default:
                    // 访客进出场等状态不允许施法
                    return;
            }
        }

        if (!castSucceeded)
            return;

        //不是射线放特效
        if (!isRay)
            PlayBurst(magic);

        PlayCastSound(magic);
    }

    //取当前法术并做空列表/越界保护。
    private bool TryGetCurrentMagic(out MagicSO magic)
    {
        magic = null;

        if (magicList == null || magicList.Count == 0)
        {
            Debug.LogWarning("[MagicStick] 法术列表为空，无法施法");
            return false;
        }

        magicIndex = Mathf.Clamp(magicIndex, 0, magicList.Count - 1);
        magic = magicList[magicIndex];
        return magic != null;
    }

    //战斗中的施法：扣专注点，生成射线，非射线执行 Buff
    private bool CastInBattle(MagicSO magic, bool isRay)
    {
        if (NumericManager.instance == null || operateManager == null)
            return false;

        if (NumericManager.instance.currplayerFocusPoint < magic.magicCost)
        {
            LocalizedString focusText = new LocalizedString();
            focusText.SetReference("Floating_Texts", "Fcous");
            NumericManager.instance.CreateFloatingText(operateManager.playerFocusTrans.position, L10n.Get(focusText), Color.red);
            return false;
        }

        operateManager.SpendFocusPoint(magic.magicCost);

        if (isRay)
            return SpawnRay(true);

        // 非射线
        if (magicEffectManager != null)
        {
            magicEffectManager.ExecuteMagicEffect(magic.magicBuffSO);
            NumericManager.instance.DetectionFocus();
        }

        return true;
    }

    //对访客施法：检测到是敌人或商人就跳过，且射线只允许同时存在一条。
    private bool CastForVisitor(MagicSO magic, bool isRay)
    {
        VisitorOS visitor = operateManager != null ? operateManager.GetCurrVisitorOS() : null;
        if (visitor == null)
            return false;

        if (visitor.enemySO != null || visitor.isMerchant)
            return false;

        if (!isRay)
        {
            OnCastMagicForRequire?.Invoke(magic.magicKey);
            return true;
        }

        //有射线了，就不允许再发射新的射线了
        if (isRaying)
            return false;

        if (!SpawnRay(true, ResetRay))
            return false;

        isRaying = true;

        //2秒后重置射线状态，允许再次发射，不过一般来说都会在射线到达目标后就重置了。
        StartCoroutine(ResetRayAfter(2f));
        return true;
    }

    //生成射线并瞄准目标；失败时返回 false
    private bool SpawnRay(bool isTrace, Action onArrive = null)
    {
        if (rayPrefab == null)
        {
            Debug.LogWarning("[MagicStick] 未配置 rayPrefab，无法发射射线");
            return false;
        }

        if (rayPrefab.GetComponent<MagicRay>() == null)
        {
            Debug.LogWarning("[MagicStick] rayPrefab 上没有 MagicRay 组件");
            return false;
        }

        GameObject ray = Instantiate(rayPrefab, new Vector3(0, 10, 0), rayPrefab.transform.rotation);
        MagicRay rayState = ray.GetComponent<MagicRay>();
        if (rayState == null)
            return false;

        rayState.Init(magicRayTrans.position, GetAimPosition(), magicList[magicIndex], magicRaySpeed, isTrace);

        if (onArrive != null)
            rayState.OnRayArrive += onArrive;

        if (operateManager != null && operateManager.manageState == ManageState.Battle && NumericManager.instance != null)
            rayState.OnRayHitEnemy += NumericManager.instance.DetectionFocus;

        return true;
    }

    //优先瞄准 target；没配置时退化为鼠标位置，避免 target 为 null。
    private Vector2 GetAimPosition()
    {
        if (target != null)
            return target.position;

        if (mCamera != null)
            return mCamera.ScreenToWorldPoint(Input.mousePosition);

        return transform.position;
    }

    //非射线法术的圆点迸发特效。
    private void PlayBurst(MagicSO magic)
    {
        bool inStore = InGameSceneManger.instance != null && InGameSceneManger.instance.sceneState == SceneState.store;
        Transform effectTrans = inStore && operateManager.manageState != ManageState.Battle ? storeSpecialEffectsTrans : workSpecialEffectsTrans;

        Vector3 position = effectTrans != null ? effectTrans.position : transform.position;
        SpellCastBurst.Play(position, magic.magicColor);
    }

    private void PlayCastSound(MagicSO magic)
    {
        if (AudioManager.instance == null || magic.magicClip == null)
            return;

        AudioManager.instance.PlaySFXRandomPitch(magic.magicClip);
    }

    private IEnumerator ResetRayAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        isRaying = false;
    }
    public MagicRay GenerateRay()
    {
        GameObject ray = Instantiate(rayPrefab, new Vector3(0, 10, 0), rayPrefab.transform.rotation);
        MagicRay rayState = ray.GetComponent<MagicRay>();
        rayState.Init(transform.position - new Vector3(1, 1, 0), target.position, magicList[magicIndex], magicRaySpeed, true);
        return rayState;
    }

    public void ResetRay()

    {
        isRaying = false;
    }
    public void AddMagic(MagicSO magicSO)
    {
        magicList.Add(magicSO);
        OperateManager.instance.UpadateMagicSlot();
    }

    public string SaveId => "MagicStick";

    public void Save()
    {
        List<string> keys = new List<string>();
        foreach (var magicSO in magicList)
        {
            if (magicSO != null && !string.IsNullOrEmpty(magicSO.magicKey))
                keys.Add(magicSO.magicKey);
        }
        SaveManager.instance.SetStringList("Magic_List", keys);
    }

    public void Load()
    {
        List<string> keys = SaveManager.instance.GetStringList("Magic_List");
        if (keys == null || keys.Count == 0)
            return;

        // 按 magicKey 反查项目里的 MagicSO（清单在 SaveManager.allMagicSO）
        List<MagicSO> loaded = new List<MagicSO>();
        foreach (var key in keys)
        {
            MagicSO magicSO = SaveManager.instance.GetMagicSO(key);
            if (magicSO != null && !loaded.Contains(magicSO))
                loaded.Add(magicSO);
        }
        if (loaded.Count == 0)
        {
            Debug.LogWarning("[MagicStick] 存档里的法术一个都没解析出来，保留法杖当前内容");
            return;
        }

        List<MagicSO> defaults = new List<MagicSO>();
        foreach (var magicSO in magicList)
        {
            if (magicSO != null && !loaded.Contains(magicSO))
                defaults.Add(magicSO);
        }
        if (defaults.Count > 0)
            loaded.InsertRange(0, defaults);

        magicList.Clear();
        magicList.AddRange(loaded);
        magicIndex = Mathf.Clamp(magicIndex, 0, magicList.Count - 1);

        if (OperateManager.instance != null)
            OperateManager.instance.UpadateMagicSlot();
    }
}

