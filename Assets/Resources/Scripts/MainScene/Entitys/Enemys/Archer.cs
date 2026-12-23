using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public class Archer : Enemy, IShowRangeAttack
{
    [SerializeField] private int attackRange = 3;
    private bool _retreated;
    private bool _sidestepped;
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
            _sidestepped = false;
            return;
        }

        // A single retreat between volleys leaves a pursuing melee fighter a chance to catch up.
        if (distance == 1 && !_retreated)
        {
            var retreat = FindPosition(hero, 2, int.MaxValue);
            if (retreat)
            {
                _retreated = true;
                _sidestepped = true;
                await MoveToOpenCell(retreat);
                return;
            }
        }

        if (CanShootPlayer(ThisMapSell, hero))
        {
            _retreated = false;
            _sidestepped = false;
            await ShoutAnimation(hero.transform);
            if (this)
            {
                Destroy(_arrow);
                if (player && player.IsAlife)
                {
                    await player.GetDamage(_damage, this);
                }
            }
            return;
        }

        // Never close the distance. Pause between sidesteps so the player can pin the archer.
        if (_sidestepped || distance <= 1)
        {
            _sidestepped = false;
            return;
        }
        var flank = FindPosition(hero, distance, OffsetFromDiagonal(ThisMapSell, hero));
        if (flank)
        {
            _sidestepped = true;
            await MoveToOpenCell(flank);
        }
    }

    private MapCell FindPosition(MapCell hero, int distance, int bestOffset)
    {
        MapCell best = null;
        foreach (var cell in Map.Presenter.GetNeighbors(ThisMapSell))
        {
            if (!cell.CanEnemyEnter || Distance(cell, hero) != distance)
            {
                continue;
            }

            var offset = OffsetFromDiagonal(cell, hero);
            if (offset < bestOffset)
            {
                bestOffset = offset;
                best = cell;
            }
        }
        return best;
    }

    private static int Distance(MapCell from, MapCell to) =>
        FlatHexGrid.Distance((from.X, from.Y), (to.X, to.Y));

    // Double the vertical coordinate so even and odd columns share an integer lattice.
    private static int OffsetFromDiagonal(MapCell from, MapCell to)
    {
        int dx = Mathf.Abs(to.X - from.X);
        int dy = Mathf.Abs(2 * (to.Y - from.Y) + (to.X & 1) - (from.X & 1));
        return Mathf.Abs(dx - dy);
    }

    private bool CanShootPlayer(MapCell from, MapCell to) => GetDiagonals(from.Number).Contains(to);

    private async UniTask ShoutAnimation(Transform target)
    {
        BootStrap.MusicManager.PlaySound("Arrow");
        _arrow = Instantiate(_arrowPrefub, transform.position, Quaternion.identity).gameObject;
        SagaArt.Fit(_arrow.GetComponent<SpriteRenderer>(), SagaArt.Item(6), 0.62f, 0.19f, 80);
        _arrow.transform.rotation = Quaternion.Euler(_arrow.transform.rotation.eulerAngles.x, _arrow.transform.rotation.eulerAngles.y, Mathf.Atan2(target.position.y - _arrow.transform.position.y, target.position.x - _arrow.transform.position.x) * Mathf.Rad2Deg);
        await _arrow.transform.DOMove(target.position, _arrowSpeed).AsyncWaitForCompletion();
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
