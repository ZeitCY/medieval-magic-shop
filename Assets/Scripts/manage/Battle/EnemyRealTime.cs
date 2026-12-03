using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Windows;

public class EnemyRealTime : MonoBehaviour
{
    
    public Transform targetTrans;
    public Transform startTrans;
    public EnemyOSReal enemyData;
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    public int health;
    private bool attackCooled;
    private float attackCooldownTimer;
    private bool isAlive;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
    }
    void Start()
    {
        isAlive = true;
    }

    void Update()
    {
        attackCooldownTimer -= Time.deltaTime;
        if  (attackCooldownTimer < 0)
        {
            attackCooled = true;
        }
        if (Vector2.Distance(transform.position, targetTrans.position) <= enemyData.attackRange && isAlive)
        {
            if (attackCooled == true)
            {
                attackCooldownTimer = enemyData.attackCooldown;
                attackCooled = false;
                NumericManager.instance.LossPlayerHP(enemyData.damage);
            }
        }

        if (Vector2.Distance(transform.position, targetTrans.position) > enemyData.attackRange && isAlive)
        {
            rb.velocity = new Vector2(enemyData.speed, 0);
        }
    }

    public void Die()
    {
        Vector2 force = new Vector2(-1,1).normalized * 10;
        rb.AddForce(force, ForceMode2D.Impulse);
        isAlive = false;
        boxCollider.enabled = false;
        NumericManager.instance.AddMoney(enemyData.reward);
        NumericManager.instance.CreateFloatingText(new Vector2(transform.position.x,transform.position.y+1), "+" + enemyData.reward, NumericManager.instance.moneyColor);
        StartCoroutine(DieforSecond());
    }

    IEnumerator DieforSecond()
    {
        yield return new WaitForSeconds(2);
        Destroy(gameObject);
    }
}
