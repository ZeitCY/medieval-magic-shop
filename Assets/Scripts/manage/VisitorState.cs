using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements.Experimental;
using static Unity.VisualScripting.Antlr3.Runtime.Tree.TreeWizard;

public class VisitorState : MonoBehaviour
{
    public VisitorOS visitorData;
    public SpriteRenderer sr;
    public Transform startTrans;
    public Transform waitTrans;
    public Transform exitTrans;
    public Action OnArriveTarget;
    public Action OnExitTarget;
    public OperateManager operateManager;

    [Header("移动（世界单位/秒）")]
    [SerializeField] float moveSpeed = 2f;

    [Header("走路动画")]
    [SerializeField] float stepPerSecond = 2.2f;
    [SerializeField] float bobHeight = 0.05f;
    [SerializeField] float tiltAngle = 4f;

    [Header("朝向")]
    [SerializeField] bool flipByDirection = true;

    [Header("走路音效")]
    [Tooltip("脚步声片段，越短越好")]
    [SerializeField] private AudioClip footstepClip;
    [Tooltip("脚步声间隔（秒）。0 = 按步频自动计算，每走一步响一次")]
    [SerializeField] private float footstepInterval = 0f;
    [Range(0f, 1f)]
    [Tooltip("脚步声音量倍率")]
    [SerializeField] private float footstepVolume = 0.7f;
    [Tooltip("脚步声随机音高下限，避免每次都一样")]
    [SerializeField] private float footstepPitchMin = 0.9f;
    [Tooltip("脚步声随机音高上限")]
    [SerializeField] private float footstepPitchMax = 1.1f;

    Vector3 from, to;
    float duration, elapsed;
    bool moving;
    float footstepTimer;
    Action onArrive;
 
    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        
    }

    void Update()
    {
        if (!moving) return;

        elapsed += Time.deltaTime;
        float p = Mathf.Clamp01(elapsed / duration);
        float w = elapsed * stepPerSecond * Mathf.PI * 2f;

        // 只在 X 方向插值，Y 起点用 from.y，bob 叠加在 Y 上
        float x = Mathf.LerpUnclamped(from.x, to.x, p);
        float y = Mathf.LerpUnclamped(from.y, to.y, p) + Mathf.Abs(Mathf.Sin(w)) * bobHeight;
        transform.position = new Vector3(x, y, from.z);

        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(w) * tiltAngle);

        // 走路脚步声：按间隔触发，带随机音高
        footstepTimer += Time.deltaTime;
        float interval = footstepInterval > 0f
            ? footstepInterval
            : 0.5f / Mathf.Max(stepPerSecond, 0.01f); // 一个 bob 周期迈两步
        if (footstepTimer >= interval)
        {
            footstepTimer = 0f;
            PlayFootstep();
        }

        if (p >= 1f)
        {
            moving = false;
            transform.position = to;
            transform.localRotation = Quaternion.identity;
            var cb = onArrive; onArrive = null;
            cb?.Invoke();
        }
    }

    public void WalkTo(Vector3 target, Action onComplete = null)
    {
        from = transform.position;
        to = target;
        duration = Vector3.Distance(from, to) / Mathf.Max(moveSpeed, 0.001f);
        elapsed = 0f;
        footstepTimer = 0f;
        onArrive = onComplete;

        if (flipByDirection)
        {
            float dx = to.x - from.x;
            if (Mathf.Abs(dx) > 0.001f)
                sr.flipX = dx < 0f;
        }

        moving = duration > 0.001f;
        if (!moving) { transform.position = to; onArrive?.Invoke(); onArrive = null; }
    }
    /// <summary>播放一声脚步，音高在 [footstepPitchMin, footstepPitchMax] 间随机。</summary>
    private void PlayFootstep()
    {
        if (footstepClip == null || AudioManager.instance == null)
            return;

        AudioManager.instance.PlaySFXRandomPitch(footstepClip, footstepPitchMin, footstepPitchMax, footstepVolume);
    }

    public void Enter()
    {
        sr.sprite = visitorData.sprite;
        WalkTo(waitTrans.position, () =>
        {
            OnArriveTarget?.Invoke();

            operateManager.TryTransition(ManageState.VisitorWait);
        });
    }
    public void Exit()
    {

        operateManager.CloseRequireText();
        operateManager.TryTransition(ManageState.VisitorExit);
        WalkTo(exitTrans.position, () =>
        {
            operateManager.magicStick.OnCastMagicForRequire -= ReceivingMagic;
            Destroy(gameObject);

            OnExitTarget?.Invoke();
        });
    }
    public void OnBad()
    {

        NumericManager.instance.AddMoney(visitorData.badGold);
        NumericManager.instance.CreateFloatingText(new Vector2(transform.position.x, transform.position.y + 1), "+" + visitorData.badGold, Color.red);
        Exit();
    }

    public void OnGood()
    {
        // 处理顾客满意的逻辑
        NumericManager.instance.AddMoney(visitorData.gold);
        NumericManager.instance.CreateFloatingText(new Vector2(transform.position.x, transform.position.y + 1), "+" + visitorData.gold, NumericManager.instance.moneyColor);
        Exit();
    }

    public void OnBest()
    {
       
        NumericManager.instance.AddMoney(visitorData.bestGold);
        NumericManager.instance.CreateFloatingText(new Vector2(transform.position.x, transform.position.y + 1), "+" + visitorData.bestGold, Color.green);
        Exit();
    }

    public void OnDestroy()
    {
        OperateManager.instance.magicStick.OnCastMagicForRequire -= ReceivingMagic;
    }

    public void ReceivingMagic(string magicKey)
    {
        if (visitorData.requirementMagic.Contains(magicKey))
                OnGood();
        else if (visitorData.bestRequirementMagic == magicKey)
                OnBest();
        else
            OnBad();
    }
}
