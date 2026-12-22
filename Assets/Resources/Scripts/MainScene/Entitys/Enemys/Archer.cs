using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public class Archer : Enemy, IShowRangeAttack
{
    [SerializeField] private int attackRange = 2; // Радиус атаки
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
        _enemyType = EnemyType.archer;
        _xp = 2;
        _damage = 1;
    }

    public override void Move(MapCell target)
    {
        
    }

    public async override UniTask Action()
    {
        if (!_isDeadOnNextIter)
        {
            await MoveArcherTowardsPlayer(ThisMapSell, Map.GetPlayerCell());
        }
    }

    private bool CanShootPlayer(MapCell thisCell, MapCell playerCell)
    {
        var attackableCells = GetDiagonals(thisCell.Number);

        foreach (var cell in attackableCells)
        {
            if (cell == playerCell)
            {
                return true;
            }
        }

        return false;
    }

    private async UniTask ShoutAnimation(Transform target)
    {
        BootStrap.MusicManager.PlaySound("Arrow");
        _arrow = Instantiate(_arrowPrefub, transform.position, Quaternion.identity).gameObject;
        SagaArt.Fit(_arrow.GetComponent<SpriteRenderer>(), SagaArt.Item(6), 0.62f, 0.19f, 80);
        _arrow.transform.rotation = Quaternion.Euler(_arrow.transform.rotation.eulerAngles.x, _arrow.transform.rotation.eulerAngles.y, Mathf.Atan2(target.position.y - _arrow.transform.position.y, target.position.x - _arrow.transform.position.x) * Mathf.Rad2Deg);
        await _arrow.transform.DOMove(target.position, _arrowSpeed).AsyncWaitForCompletion();
    }

    private async UniTask MoveArcherTowardsPlayer(MapCell thisCell, MapCell playerCell)
    {
        var player = playerCell.EntityInside;
        if (player == null || !player.IsAlife)
        {
            return;
        }

        if (CanShootPlayer(thisCell, playerCell))
        {
            await ShoutAnimation(playerCell.transform);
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

        await MoveToOpenCell(FindFiringPosition(playerCell, CanShootPlayer));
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
