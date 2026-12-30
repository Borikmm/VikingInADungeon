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

    private bool CanThrowBone(int distance) => Type == EnemyType.warrior && SpecialReady &&
        distance > 1 && distance <= DataBook.Int("rare.boneRange", 3);

    internal override bool CanTargetHero(MapCell hero) =>
        base.CanTargetHero(hero) || CanThrowBone(Allies.Distance(ThisMapSell, hero));

    public async override UniTask Action()
    {
        if (_isDeadOnNextIter)
        {
            return;
        }
        var hero = Map.GetPlayerCell();
        int distance = Allies.Distance(ThisMapSell, hero);
        if (CanThrowBone(distance) && UseSpecial())
        {
            await AllyUnit.ProjectileAsync(ThisMapSell, hero, false);
            if (this && hero && hero.EntityInside && hero.EntityInside.IsAlife)
            {
                await hero.EntityInside.GetDamage(_damage, this);
            }
            return;
        }
        await MoveEnemyTowardsPlayer(hero);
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
        int steps = Map.Deep?.Accelerated(this) == true ? 2 : StepsPerTurn;
        for (int step = 0; step < steps; step++)
        {
            var routes = Map.Presenter.EnemyRoutes;
            var next = step == 0 && routes != null
                ? routes.FirstStep(this)
                : Map.Presenter.NextStepToward(ThisMapSell, playerCell);
            if (!next)
            {
                return;
            }
            await MoveToOpenCell(next);
            if (!this || !IsAlife || !player || !player.IsAlife ||
                FlatHexGrid.Distance((next.X, next.Y), (playerCell.X, playerCell.Y)) == 1)
            {
                return;
            }
        }
    }
}
