using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements.Experimental;

public class NumericManager : MonoBehaviour, ISaveable
{
    public static NumericManager instance;
    public GameObject moneyUiTool;
    public GameObject FloatingTextPrefab;
    public Color moneyColor;
    public Color healthColor;
    public Color grayColor;
    public TextMeshProUGUI moneyText;
    public TextMeshProUGUI healthText;
    public GameObject playerHealthUI;
    public Slider playerHPSlider;
    public int money;
    public int playerMaxHealth;
    public int playerHealth;
    public int playerFocusPointMax;
    public int currplayerFocusPoint;
    public int enemyMaxHealth;
    public int enemyHealth;
    public Action<int> OnEnemyHealthChange;
    public Action OnFocusExhaust;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }
    void Start()
    {
        UpdateUI();
        playerHPSlider.maxValue = playerMaxHealth;

        if (SaveManager.instance != null)
            SaveManager.instance.Register(this);
    }

    
    void Update()
    {
        
    }
    public void AddPlayerHP(int _hp)
    {
        playerHealth += _hp;
        if (playerHealth > playerMaxHealth)
            playerHealth = playerMaxHealth;
        UpdateUI();
        CreateFloatingText(playerHPSlider.transform.position, "+" + _hp, healthColor);
    }

    public void LossPlayerHP(int _hp)
    {
        playerHealth -= _hp;
        if (playerHealth <= 0)
        {
            playerHealth = 0;
            OperateManager.instance.PlayerDie();
        }
        UpdateUI();
        CreateFloatingText(playerHPSlider.transform.position, "-" + _hp, healthColor);
    }

    public void ReSetPlayerHP()
    {
        playerHealth = playerMaxHealth;
        UpdateUI();
    }

    public void AddMoney(int _money)
    {
        money += _money;
        UpdateUI();
        CreateFloatingText(moneyUiTool.transform.position, "+" + _money, moneyColor);
    }

    public void SpendMoney(int _money)
    {
        money -= _money;
        if (money <= 0)
            money = 0;

        UpdateUI();
        CreateFloatingText(moneyUiTool.transform.position, "-" + _money, moneyColor);
    }

    public int GetMoney()
    {
        return money;
    }

    public void SetMoney(int _money)
    {
        money = _money;
        UpdateUI();
    }    

    public void RefreshFocus()
    {
        currplayerFocusPoint = playerFocusPointMax;
    }

    public void LossFocusPoint(int index)
    {
        currplayerFocusPoint -= index;
    }

    public void SetEnemyData(int _maxHealth)
    {
        enemyMaxHealth = _maxHealth;
        enemyHealth = enemyMaxHealth;

        OnEnemyHealthChange?.Invoke(enemyHealth);
    }

    public void LossEnemeyHP(int index)
    {
        enemyHealth -= index;
        if (enemyHealth <= 0)
            OperateManager.instance.EnemyDie();

        OnEnemyHealthChange?.Invoke(enemyHealth);
    }
    public void AddEnemeyHP(int index)
    {
        enemyHealth += index;
        if (enemyHealth> enemyMaxHealth)
            enemyHealth = enemyMaxHealth;

        OnEnemyHealthChange?.Invoke(enemyHealth);
    }

    public void UpdateUI()
    {
        moneyText.text = money.ToString();
        healthText.text = playerHealth.ToString();
        playerHPSlider.value = playerHealth;
    }
    public void CreateFloatingText(Vector2 pos, string text, Color color)
    {
        GameObject go = Instantiate(FloatingTextPrefab, new Vector3(pos.x,pos.y,-1), Quaternion.identity);
        UIFloatingText state = go.GetComponent<UIFloatingText>();
        state.SetText(text, color);
    }
    public string SaveId => "Numeric";

    public void Save()
    {
        SaveManager.instance.SetInt("Money", money);
    }

    public void Load()
    {
        money = SaveManager.instance.GetInt("Money", money);
        UpdateUI();
    }

    public float PlayerCalculateDamage(DamageContext ctx)
    {
        ctx.finalDamage = ctx.baseDamage;
        OperateManager.instance.playerBuffManager.ApplyDamageModifiers(ctx);
        OperateManager.instance.enemyBuffManager.ApplyDefenseModifiers(ctx);
        return ctx.finalDamage;
    }
    public float EnemyCalculateDamage(DamageContext ctx)
    {
        ctx.finalDamage = ctx.baseDamage;
        OperateManager.instance.enemyBuffManager.ApplyDamageModifiers(ctx);
        OperateManager.instance.playerBuffManager.ApplyDefenseModifiers(ctx);
        return ctx.finalDamage;
    }

    public void DetectionFocus()
    {
        if (currplayerFocusPoint <= 0)
        {
            OnFocusExhaust?.Invoke();
        }
    }
}
