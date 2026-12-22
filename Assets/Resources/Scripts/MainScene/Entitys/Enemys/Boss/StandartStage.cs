using Cysharp.Threading.Tasks;
using UnityEngine;

public class StandartStage : StageBoss
{
    public override UniTask Action()
    {
        return Pursue(_enemy.Map.GetPlayerCell());
    }

    protected override void WhatDoWhenEnterToStage()
    {
        _enemy.ChangeColor(Color.white);
    }

    public override void WhatDoWhenExitFromStage()
    {
    }
}
