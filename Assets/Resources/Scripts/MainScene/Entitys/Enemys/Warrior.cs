using Cysharp.Threading.Tasks;
using UnityEngine;


public class Warrior : Enemy
{
    [SerializeField] SpriteRenderer _weapon;

    protected override void Dead()
    {
        var color = _weapon.color;
        color.a = 0.3f;
        _weapon.color = color;
        base.Dead();
    }

    protected override void InitEntity()
    {
        _enemyType = EnemyType.warrior;
        _xp = 5;
        _damage = 1;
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

        await MoveToOpenCell(Map.Presenter.NextStepToward(ThisMapSell, playerCell));
    }
}
