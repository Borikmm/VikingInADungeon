using Cysharp.Threading.Tasks;
using System;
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

    internal async UniTask MoveToOpenCell(MapCell destination)
    {
        if (destination == null || destination.IsAbyss ||
            (destination.EntityInside != null && destination.EntityInside.IsAlife))
        {
            return;
        }

        // All enemies plan on the same turn. Reserve this destination before yielding.
        destination.SetObjectOnCellBaforeAnim(gameObject);
        await MovePlayerAsync(destination);
        if (this && destination)
        {
            Map.MoveToCell(ThisMapSell, destination, gameObject);
        }
    }

    protected MapCell FindFiringPosition(MapCell playerCell, Func<MapCell, MapCell, bool> canShoot)
    {
        MapCell best = null;
        int farthest = 0;
        foreach (var candidate in Map.Presenter.GetNeighbors(ThisMapSell))
        {
            if (candidate.IsAbyss || (candidate.EntityInside != null && candidate.EntityInside.IsAlife))
            {
                continue;
            }

            int distance = FlatHexGrid.Distance((candidate.X, candidate.Y), (playerCell.X, playerCell.Y));
            if (distance > farthest && canShoot(candidate, playerCell))
            {
                farthest = distance;
                best = candidate;
            }
        }

        return best ?? Map.Presenter.NextStepToward(ThisMapSell, playerCell);
    }

    protected override void Dead()
    {
        if (!_isAlife)
        {
            return;
        }

        _isAlife = false;
        _xp = 0;
        enabled = false;
        _spriteRenderer.enabled = false;
        EnemyDeath.Play(this);
        BootStrap.EventBus.Raise(new EnemyDead(this));
    }
}
