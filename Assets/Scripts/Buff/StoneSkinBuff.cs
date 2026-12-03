using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StoneSkinBuff : Buff
{
    public float multiplier = 0.5f;

    private BuffManager owner;


    public void OnApply(BuffManager mgr) => owner = mgr;
    public void OnRemove() => owner = null;

    public override void Execute(DamageContext ctx)
    {
        ctx.finalDamage *= multiplier;
    }
}