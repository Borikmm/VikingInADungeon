using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;


public enum EnemyType
{
    warrior,
    warriorTutor,
    archer,
    killer,
    mag,
    Boss
}


[SelectionBase]
public abstract class Enemy : BaseEntity, IMainLoopAction
{
    protected EnemyType _enemyType;
    protected int _damage;



    /// <summary>
    /// Переменная которая нужна для того, чтобы когда игрок метнул в него топор этот челн е ходил
    /// </summary>
    protected bool _isDeadOnNextIter;


    public void IsDead()
    {
        _isDeadOnNextIter = true;
    }

    /// <summary>
    /// Что делать каждый цикл игры
    /// </summary>
    public abstract UniTask Action();

    protected override void Dead()
    {
        BootStrap.EventBus.Raise(new EnemyDead(this));
        base.Dead();
    }
}

