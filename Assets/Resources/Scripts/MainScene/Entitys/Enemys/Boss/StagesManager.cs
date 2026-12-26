using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using UnityEngine;

public class StagesManager
{

    public StageBoss CurrentStage;

    private StandartStage _standartStage;
    private KillerStage _killerStage;
    private TankStage _tankStage;


    protected Dictionary<Type, StageBoss> _states = new Dictionary<Type, StageBoss>();

    private bool _skipMove = false;

    public void Init(DungeonBoss enemy, GameObject axe)
    {
        InitStages(enemy, axe);

        switch (enemy.SavedState?.Phase)
        {
            case StagesBoss.Tank:
                ChangeStage<TankStage>();
                break;
            case StagesBoss.Killer:
                ChangeStage<KillerStage>();
                break;
            default:
                ChangeStage<StandartStage>();
                break;
        }
        if (enemy.SavedState != null)
        {
            _skipMove = enemy.SavedState.SkipEntry;
        }
    }

    internal void CaptureStage(EnemySnapshot saved)
    {
        saved.SkipEntry = _skipMove;
        if (CurrentStage is TankStage tank)
        {
            saved.Phase = StagesBoss.Tank;
            tank.CaptureDefense(saved);
        }
        else if (CurrentStage is KillerStage killer)
        {
            saved.Phase = StagesBoss.Killer;
            killer.CaptureFury(saved);
        }
    }

    public void Dead()
    {
        CurrentStage.Dead();
    }

    private void InitStages(DungeonBoss enemy, GameObject axe)
    {
        // Standart
        _standartStage = enemy.GetComponent<StandartStage>();
        _standartStage.Init(enemy, axe);

        _killerStage = enemy.GetComponent<KillerStage>();
        _killerStage.Init(enemy, axe);

        _tankStage = enemy.GetComponent<TankStage>();
        _tankStage.Init(enemy, axe);


        _states[typeof(StandartStage)] = _standartStage;
        _states[typeof(KillerStage)] = _killerStage;
        _states[typeof(TankStage)] = _tankStage;
    }

    public async UniTask Action()
    {
        if (_skipMove)
        {
            _skipMove = false;
            return;
        }
        await CurrentStage.Action();
    }

    public void ChangeStage<Stage>(Stage stage) where Stage: StageBoss
    {
        if (CurrentStage != null)
        {
            CurrentStage.WhatDoWhenExitFromStage();
        }


        CurrentStage = stage;
        ChangeStateFunc();
    }

    public void ChangeStage<Stage>() where Stage : StageBoss
    {
        if ( CurrentStage != null )
        {
            CurrentStage.WhatDoWhenExitFromStage();
        }

        CurrentStage = _states[typeof(Stage)];
        ChangeStateFunc();
    }

    private void ChangeStateFunc()
    {
        CurrentStage.EnterToStage();
        _skipMove = true;
        
    }
}

