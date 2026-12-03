using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;

public enum Effect
{
    none,
    cure,
    power,
    ice,
    stoneSkin
}

public class BuffEffectManager : MonoBehaviour
{
    public static BuffEffectManager instance;

    public OperateManager operateManager;
    public List<BuffSO> buffs;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }


    public void ExecuteMagicEffect(BuffSO buffSO)
    {
        switch (buffSO.Effect)
        {
            case Effect.none:
                break;
            case Effect.cure:
                NumericManager.instance.AddPlayerHP(2);
                break;
            case Effect.power:
                addBuff(operateManager.playerBuffManager, buffSO, new PowerBuff());
                break;
            case Effect.ice:
                addBuff(operateManager.enemyBuffManager, buffSO, new IceBuff());
                break;
            case Effect.stoneSkin:
                addBuff(operateManager.playerBuffManager, buffSO, new StoneSkinBuff());
                break;
        }
    }

    public void ExecuteEnemeyEffect(BuffSO buffSO)
    {
        switch (buffSO.Effect)
        {
            case Effect.none:
                break;
            case Effect.cure:
                NumericManager.instance.AddEnemeyHP(2);
                break;
            case Effect.power:
                addBuff(operateManager.enemyBuffManager, buffSO, new PowerBuff());
                break;

        }
    }

    private void addBuff(BuffManager buffManager, BuffSO buffSO, Buff buff)
    {
        buffManager.Apply(buffSO, buff);
    }
}

