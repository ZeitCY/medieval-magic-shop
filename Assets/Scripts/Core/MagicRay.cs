using System;
using UnityEngine;
using UnityEngine.XR;

public class MagicRay : MonoBehaviour
{
    public MagicSO magicSO;
    public Color rayColor;
    [SerializeField] private SpriteRenderer sr;

    public Vector2 targetPosition;
    
    private float speed;
    public float arriveDistance = 0.1f;
    public float spriteAngleOffset = 0f;
    public Action OnRayHitEnemy;
    public Action OnRayArrive;

    private Rigidbody2D rb;
    private Vector2 direction;
    private Vector2 finalTargetPos;


    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.drag = 0f; 
    }

    public void Init(Vector2 spawnPos, Vector2 targetPos, MagicSO _magicSO, float _speed,bool isTrace)
    {
        magicSO = _magicSO;
        if (magicSO.magicRaySprite != null)
            sr.sprite = magicSO.magicRaySprite;
        speed = _speed;
        transform.position = spawnPos;
        finalTargetPos = targetPos;

        if (isTrace == false)
        {
            direction = new Vector2(-1, -1).normalized;
        }
        else
        {
            direction = (targetPos - spawnPos).normalized;
            if (direction == Vector2.zero) 
                direction = Vector2.right;
        }

        // 立刻设旋转，同一帧渲染前就位
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + spriteAngleOffset);
    }

    void Update()
    {
        rb.velocity = direction * speed;
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Wall"))
        {
            Destroy(gameObject); 
        }
        if (collision.gameObject.GetComponent<VisitorState>() != null)
        {
            VisitorState visitor = collision.gameObject.GetComponent<VisitorState>();

            if (visitor.visitorData.enemySO != null)
            {
                if (magicSO.magicBuffSO != null)
                    BuffEffectManager.instance.ExecuteMagicEffect(magicSO.magicBuffSO);

                DamageContext damageContext = new DamageContext
                {
                    baseDamage = magicSO.magicDamage,
                };
                NumericManager.instance.LossEnemeyHP(((int)NumericManager.instance.PlayerCalculateDamage(damageContext)));

                OnRayHitEnemy?.Invoke();

            }
            else
            {
                OperateManager.instance.magicStick.OnCastMagicForRequire?.Invoke(magicSO.magicKey);
            }
            OnRayArrive?.Invoke();
            Destroy(gameObject);
        }
        /*
        if (collision.gameObject.GetComponent<EnemyRealTime>() != null)
        {
            EnemyRealTime enemy = collision.gameObject.GetComponent<EnemyRealTime>();
            if (magicSO.magicType == MagicEffectType.fire)
            {
                enemy.health -= magicSO.magicDamage;
                if (enemy.health <= 0)
                    enemy.Die();
            }
            Destroy(gameObject);
        }*/
    }
}
