using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class PowerBuff : Buff
{
    public float multiplier = 1.5f;
    
    private BuffManager owner;
    

    public void OnApply(BuffManager mgr) => owner = mgr;
    public void OnRemove()  => owner = null;

    public override void Execute(DamageContext ctx)
    {
        ctx.finalDamage *= multiplier;
    }
}
