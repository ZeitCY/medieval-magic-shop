using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BuffManager : MonoBehaviour
{


    [Header("buff")]
    public GameObject BuffPrefab;
    public Action OnDamageModifiersChange;
    public Action OnDefenseModifiersChange;
    // 用 ID 作 key，方便移除、刷新、查重
    private Dictionary<string, ActiveBuff> buffs = new();
    private List<Buff> damageModifiers = new();
    private List<Buff> defenseModifiers = new();

    private class ActiveBuff
    {
        public string id;
        public Buff buff;   // 可空（纯属性 buff 可能没有）
        public BuffSO buffSO;
        public GameObject buffUI;
    }

    public void Apply(BuffSO buffSO, Buff buff)
    {
        if (buffs.ContainsKey(buffSO.buffName))
            return;
        var active = new ActiveBuff { id = buffSO.buffName, buff = buff };
        buffs[buffSO.buffName] = active;

        GameObject go = Instantiate(BuffPrefab, transform);
        UIBuffSlot slot = go.GetComponent<UIBuffSlot>();
        slot.Init(buffSO);

        active.buffUI = go;

        if (buffSO.buffType == BuffType.damage)
        {
            damageModifiers.Add(buff);
            OnDamageModifiersChange?.Invoke();
        }
        else if (buffSO.buffType == BuffType.defense)
        {
            defenseModifiers.Add(buff);
            OnDefenseModifiersChange?.Invoke();
        }
    }

    public void Remove(string id)
    {
        if (!buffs.TryGetValue(id, out var active)) return;
        buffs.Remove(id);

        if (active.buff != null)
        {
            damageModifiers.Remove(active.buff);
        }
        
    }

    public bool Has(string id) => buffs.ContainsKey(id);

    public void ApplyDamageModifiers(DamageContext ctx)
    {
        // 倒序，允许一次性 buff 在 ModifyDamage 里 Remove 自己
        for (int i = damageModifiers.Count - 1; i >= 0; i--)
            damageModifiers[i].Execute(ctx);
    }
    public void ApplyDefenseModifiers(DamageContext ctx)
    {
        // 倒序，允许一次性 buff 在 ModifyDamage 里 Remove 自己
        for (int i = defenseModifiers.Count - 1; i >= 0; i--)
            defenseModifiers[i].Execute(ctx);
    }

    public void ClearEve()
    {
        foreach (var buff in buffs)
        {
            Destroy(buff.Value.buffUI);
        }

        buffs.Clear();
        damageModifiers.Clear();
        defenseModifiers.Clear();
    }
}
