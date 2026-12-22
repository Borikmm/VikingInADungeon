using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public class Mag : Enemy, IShowRangeAttack
{

    [SerializeField] private int attackRange = 2; // Радиус атаки

    [SerializeField] GameObject _fireballPrefub;
    private GameObject _fireball;
    [SerializeField] float _fireballSpeed;

    protected override void InitEntity()
    {
        _enemyType = EnemyType.mag;
        _xp = 1;
        _damage = 1;
    }

    public override void Move(MapCell target)
    {

    }
    private async UniTask ShoutAnimation(Transform target)
    {
        BootStrap.MusicManager.PlaySound("Magic");
        // Создаем фаербол
        _fireball = Instantiate(_fireballPrefub, transform.position, Quaternion.identity);

        // Вычисляем угол между fireball и целью в радианах, затем преобразуем в градусы
        float angle = Mathf.Atan2(target.position.y - _fireball.transform.position.y,
                                  target.position.x - _fireball.transform.position.x) * Mathf.Rad2Deg;

        // Добавляем 90 градусов к углу по оси Z
        angle += 90f;

        // Применяем поворот, сохраняя текущие углы X и Y
        _fireball.transform.rotation = Quaternion.Euler(_fireball.transform.rotation.eulerAngles.x,
                                                        _fireball.transform.rotation.eulerAngles.y,
                                                        angle);

        Vector3 startPos = transform.position;
        Vector3 attackPos = target.position;

        // Находим точку перед целью
        float stopDistance = 0.5f; // Расстояние, на котором останавливаемся перед целью
        Vector3 stopBeforeTarget = Vector3.MoveTowards(attackPos, startPos, stopDistance);

        // Вычисляем расстояние от начальной точки до точки остановки
        float distance = Vector3.Distance(startPos, stopBeforeTarget);

        // Вычисляем длительность анимации: время = расстояние / скорость
        float duration = distance / _fireballSpeed;

        // Выполняем анимацию с вычисленной длительностью
        await _fireball.transform.DOMove(stopBeforeTarget, duration).AsyncWaitForCompletion();
    }

    public async override UniTask Action()
    {
        if (!_isDeadOnNextIter)
        {
            await MoveMagTowardsPlayer(ThisMapSell, Map.GetPlayerCell());
        }
    }

    private bool CanShootPlayer(MapCell thisCell, MapCell playerCell)
    {
        var attackableCells = GetAttackableCells(thisCell.Number);

        foreach (var cell in attackableCells)
        {
            if (cell == playerCell)
            {
                return true;
            }
        }

        return false;
    }

    private async UniTask MoveMagTowardsPlayer(MapCell thisCell, MapCell playerCell)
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
                Destroy(_fireball);
                if (player && player.IsAlife)
                {
                    await player.GetDamage(_damage, this);
                }
            }
            return;
        }

        await MoveToOpenCell(FindFiringPosition(playerCell, CanShootPlayer));
    }

    public List<MapCell> GetUpDownLines(int cellId)
    {
        int Down = cellId, Up = cellId;

        List<MapCell> result = new List<MapCell>();

        for (int i = 0; i < attackRange; i++)
        {
            AddNotNull(result, Map.Presenter.GetUpLineCell(ref Up));
            AddNotNull(result, Map.Presenter.GetDownLineCell(ref Down));
        }

        return result;
    }

    public List<MapCell> GetLeftRightDoubleLines(int cellId)
    {
        List<MapCell> result = new List<MapCell>();

        AddNotNull(result, Map.Presenter.GetLeftDoubleCell(cellId));
        AddNotNull(result, Map.Presenter.GetRightDoubleCell(cellId));

        return result;
    }

    private List<MapCell> GetAttackableCells(int cellId)
    {

        List<MapCell> result = GetUpDownLines(cellId);

        result.AddRange(GetLeftRightDoubleLines(cellId));

        var origin = Map.GetCellWithNumber(cellId);
        foreach (var cell in Map.Presenter.GetNeighbors(origin))
        {
            if (!cell.IsBlocked && !result.Contains(cell))
            {
                result.Add(cell);
            }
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

        //Debug.Log($"Получаю клетки вокруг {ThisMapSell.Number}");
        var attackableCells = GetAttackableCells(ThisMapSell.Number);

        // Перекрашиваем клетки, на которые лучник может атаковать
        Map.Presenter.SeeEnemysMove = true;
        foreach (var cell in attackableCells)
        {
            Map.Presenter.RecolorToGreenCell(cell);
        }
    }
}
