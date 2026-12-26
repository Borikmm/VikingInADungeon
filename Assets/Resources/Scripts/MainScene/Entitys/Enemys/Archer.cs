using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public class Archer : Enemy, IShowRangeAttack
{
    [SerializeField] private int attackRange = 3;
    private bool _retreated;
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

        int distance = Distance(ThisMapSell, hero);
        if (distance > attackRange)
        {
            _retreated = false;
        }

        // At most one retreat before firing. A melee hero who follows can catch the archer.
        if (distance == 1 && !_retreated && !Rooted)
        {
            var retreat = FindRetreat(hero);
            if (retreat)
            {
                _retreated = true;
                await MoveToOpenCell(retreat);
                return;
            }
        }

        if (CanShootPlayer(ThisMapSell, hero))
        {
            if (BattleSkills.StopShot(this))
            {
                return;
            }
            _retreated = false;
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

        if (distance == 1)
        {
            // If pinned vertically, sidestep on the same ring and stay within the hero's reach.
            foreach (var cell in Map.Presenter.GetNeighbors(ThisMapSell))
            {
                if (cell.CanEnemyEnter && Distance(cell, hero) == 1 && CanShootPlayer(cell, hero))
                {
                    _retreated = true;
                    await MoveToOpenCell(cell);
                    return;
                }
            }
            return;
        }

        await MoveToOpenCell(FindFiringStep(hero));
    }

    private MapCell FindRetreat(MapCell hero)
    {
        MapCell fallback = null;
        foreach (var cell in Map.Presenter.GetNeighbors(ThisMapSell))
        {
            if (!cell.CanEnemyEnter || Distance(cell, hero) != 2)
            {
                continue;
            }

            if (CanShootPlayer(cell, hero))
            {
                return cell;
            }
            fallback ??= cell;
        }
        return fallback;
    }

    private MapCell FindFiringStep(MapCell hero)
    {
        // Diagonal fire is symmetric. Walk towards the nearest reachable lane, never into melee.
        // Using the first step of a complete route lets us get around straits and dead ends.
        var lanes = GetDiagonals(hero.Number);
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

    private bool CanShootPlayer(MapCell from, MapCell to) => GetDiagonals(from.Number).Contains(to);

    private async UniTask ShoutAnimation(Transform target)
    {
        BootStrap.MusicManager.PlaySound("Arrow");
        _arrow = Instantiate(_arrowPrefub, transform.position, Quaternion.identity).gameObject;
        SagaArt.Fit(_arrow.GetComponent<SpriteRenderer>(), SagaArt.Item(6), 0.62f, 0.19f, 80);
        _arrow.transform.rotation = Quaternion.Euler(_arrow.transform.rotation.eulerAngles.x, _arrow.transform.rotation.eulerAngles.y, Mathf.Atan2(target.position.y - _arrow.transform.position.y, target.position.x - _arrow.transform.position.x) * Mathf.Rad2Deg);
        await _arrow.transform.DOMove(target.position, _arrowSpeed).SetEase(Ease.InQuad).AsyncWaitForCompletion();
    }

    public List<MapCell> GetDiagonals(int cellId)
    {

        int LeftUp = cellId, RightUp = cellId, LeftDown = cellId, RightDown = cellId;

        List<MapCell> result = new List<MapCell>();

        for (int i = 0; i < attackRange; i++)
        {
            AddNotNull(result, Map.Presenter.GetLeftUpDiagonal(ref LeftUp));
            AddNotNull(result, Map.Presenter.GetRightUpDiagonal(ref RightUp));
            AddNotNull(result, Map.Presenter.GetLeftDownDiagonal(ref LeftDown));
            AddNotNull(result, Map.Presenter.GetRightDownDiagonal(ref RightDown));
        }

        return result;
    }

    private void AddNotNull(List<MapCell> list, MapCell value)
    {
        if (value != null)
        {
            if (value.gameObject.layer == 7) return;

            if (value.IsBlocked) return;

            list.Add(value);
        }
    }

    public void ShowAttackRange()
    {
        if (_isDeadOnNextIter) return;

        var attackableCells = GetDiagonals(ThisMapSell.Number);
        
        // Перекрашиваем клетки, на которые лучник может атаковать
        Map.Presenter.SeeEnemysMove = true;
        foreach (var cell in attackableCells)
        {
            Map.Presenter.RecolorToGreenCell(cell);
        }
    }

}
