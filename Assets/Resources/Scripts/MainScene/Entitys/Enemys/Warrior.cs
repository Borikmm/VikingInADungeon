using Cysharp.Threading.Tasks;
using UnityEngine;


public class Warrior : Enemy
{
    [SerializeField] SpriteRenderer _weapon;

    protected virtual int StepsPerTurn => 1;

    protected override void Dead()
    {
        if (_weapon)
        {
            _weapon.enabled = false;
        }
        base.Dead();
    }

    protected override void InitEntity()
    {
        InitRanked(EnemyType.warrior);
    }


    public override void Move(MapCell target)
    {
    }

    public async override UniTask Action()
    {
        if (!_isDeadOnNextIter)
            await MoveEnemyTowardsPlayer(Map.GetPlayerCell());
    }

    public async UniTask MoveEnemyTowardsPlayer(MapCell playerCell)
    {
        var player = playerCell.EntityInside;
        if (player == null || !player.IsAlife)
        {
            return;
        }

        if (FlatHexGrid.Distance((ThisMapSell.X, ThisMapSell.Y), (playerCell.X, playerCell.Y)) == 1)
        {
            await AttackAnimation(player.transform);
            if (this && player && player.IsAlife)
            {
                await player.GetDamage(_damage, this);
            }
            return;
        }

        // Moving and attacking are mutually exclusive, including on the assassin's second step.
        for (int step = 0; step < StepsPerTurn; step++)
        {
            var next = Map.Presenter.NextStepToward(ThisMapSell, playerCell);
            if (!next)
            {
                return;
            }
            await MoveToOpenCell(next);
            if (!this || !player || !player.IsAlife ||
                FlatHexGrid.Distance((next.X, next.Y), (playerCell.X, playerCell.Y)) == 1)
            {
                return;
            }
        }
    }
}
