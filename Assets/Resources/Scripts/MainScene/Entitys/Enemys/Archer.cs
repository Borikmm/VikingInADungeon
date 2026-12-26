using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public class Archer : Enemy, IShowRangeAttack
{
    [SerializeField] private int attackRange = 3;
    [SerializeField] SpriteRenderer _weapon;
    [SerializeField] SpriteRenderer _arrowPrefub;
    private GameObject _arrow;

    [SerializeField] float _arrowSpeed;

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
        attackRange = DataBook.Int("archer.range", attackRange);
        InitRanked(EnemyType.archer);
    }

    public override void Move(MapCell target)
    {
        
    }

    public override async UniTask Action()
    {
        if (_isDeadOnNextIter)
        {
            return;
        }

        var hero = Map.GetPlayerCell();
        var player = hero.EntityInside;
        if (!player || !player.IsAlife)
        {
            return;
        }

        if (CanShootPlayer(ThisMapSell, hero))
        {
            if (BattleSkills.StopShot(this))
            {
                return;
            }
            await ShoutAnimation(hero.transform);
            if (this)
            {
                Destroy(_arrow);
                if (player && player.IsAlife)
                {
                    await player.GetDamage(_damage, this);
                    if (this && IsAlife && player && player.IsAlife && UseSpecial())
                    {
                        await ShoutAnimation(hero.transform);
                        if (!this)
                        {
                            return;
                        }
                        Destroy(_arrow);
                        if (player && player.IsAlife)
                        {
                            await player.GetDamage(_damage, this);
                        }
                    }
                }
            }
            return;
        }

        await MoveToOpenCell(FindFiringStep(hero));
    }

    private MapCell FindFiringStep(MapCell hero)
    {
        // Fire is symmetric along each of the six rays. Walk towards the nearest reachable lane, never into melee.
        // Using the first step of a complete route lets us get around straits and dead ends.
        var lanes = FiringCells(hero);
        var visited = new HashSet<MapCell> { ThisMapSell };
        var frontier = new Queue<(MapCell cell, MapCell first)>();
        frontier.Enqueue((ThisMapSell, null));
        int closest = Distance(ThisMapSell, hero);
        int preferredRange = Mathf.Min(attackRange, closest);
        MapCell approach = null;
        while (frontier.Count > 0)
        {
            int breadth = frontier.Count;
            MapCell alternative = null;
            while (breadth-- > 0)
            {
                var (cell, first) = frontier.Dequeue();
                foreach (var next in Map.Presenter.GetNeighbors(cell))
                {
                    int distance = Distance(next, hero);
                    if (!next.CanEnemyEnter || !visited.Add(next) || distance < 2)
                    {
                        continue;
                    }
                    var step = first ? first : next;
                    if (lanes.Contains(next))
                    {
                        if (distance == preferredRange)
                        {
                            return step;
                        }
                        alternative ??= step;
                    }
                    // A crowd or a chasm can temporarily block every firing lane.
                    if (distance >= attackRange && distance < closest)
                    {
                        closest = distance;
                        approach = step;
                    }
                    frontier.Enqueue((next, step));
                }
            }
            if (alternative)
            {
                return alternative;
            }
        }
        return approach;
    }

    private static int Distance(MapCell from, MapCell to) =>
        FlatHexGrid.Distance((from.X, from.Y), (to.X, to.Y));

    internal override bool CanTargetHero(MapCell hero) => CanShootPlayer(ThisMapSell, hero);

    private bool CanShootPlayer(MapCell from, MapCell to) => FiringCells(from).Contains(to);

    private async UniTask ShoutAnimation(Transform target)
    {
        BootStrap.MusicManager.PlaySound("Arrow");
        _arrow = Instantiate(_arrowPrefub, transform.position, Quaternion.identity).gameObject;
        SagaArt.Fit(_arrow.GetComponent<SpriteRenderer>(), SagaArt.Item(6), 0.62f, 0.19f, 80);
        _arrow.transform.rotation = Quaternion.Euler(_arrow.transform.rotation.eulerAngles.x, _arrow.transform.rotation.eulerAngles.y, Mathf.Atan2(target.position.y - _arrow.transform.position.y, target.position.x - _arrow.transform.position.x) * Mathf.Rad2Deg);
        await _arrow.transform.DOMove(target.position, _arrowSpeed).SetEase(Ease.InQuad).AsyncWaitForCompletion();
    }

    private List<MapCell> FiringCells(MapCell from)
    {
        var result = new List<MapCell>(6 * attackRange);
        for (var direction = HexDirection.Up; direction <= HexDirection.RightDown; direction++)
        {
            var position = (x: from.X, y: from.Y);
            for (int step = 0; step < attackRange; step++)
            {
                position = FlatHexGrid.Step(position, direction);
                if (!Map.Model.Grid.Contains(position))
                {
                    break;
                }
                // A pit consumes a step of range, but the arrow can reach the far bank.
                var cell = Map.GetCellWithXY(position.x, position.y);
                if (!cell.IsBlocked)
                {
                    result.Add(cell);
                }
            }
        }
        return result;
    }

    public void ShowAttackRange()
    {
        if (_isDeadOnNextIter) return;

        Map.Presenter.SeeEnemysMove = true;
        foreach (var cell in FiringCells(ThisMapSell))
        {
            Map.Presenter.RecolorToGreenCell(cell);
        }
    }

}
