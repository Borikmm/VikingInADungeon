using Cysharp.Threading.Tasks;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


// Убийца имеет две супер атаки:
// 1. Кидает топор в игрока и потом бежит за ним. Эта атака срабатывает если игрок отойдет на 2 клетки. 
//  Гарантированно попадает в игрока. 
// 2. Готовиться к удару и делает рывок, каоторым задевает 2-3 клетки. Если задевает игрока, то восстанавливает damage хп
// 





public class KillerStage : StageBoss
{
    [SerializeField] private float flightTime;
    [SerializeField] private float rotationSpeed;
    [SerializeField] private int _distanceToShout = 3;



    // Shout
    private bool _goToAxe = false;
    private MapCell _targetCell;
    private Quaternion _startAxeRotation;
    //

    private int _dashCouldown;
    private int _dashCouldownMax = 3;
    private int _dashCouldownRemaining;


    private List<MapCell> _recoloredCells = new();

    // Нужна для подготовки к рывку длиною в один ход
    private bool _canDash = false;
    private bool _additionDash = false;


    private void ResetDashCouldownRemaining()
    {
        _dashCouldown = UnityEngine.Random.Range(1, _dashCouldownMax + 1);
        _dashCouldownRemaining = _dashCouldown;
    }

    public override void Init(DungeonBoss enemy, GameObject axe)
    {
        base.Init(enemy, axe);
        _startAxeRotation = _axe.transform.rotation;

        ResetDashCouldownRemaining();
    }

    public override void Dead()
    {
        DashUnPrepare();
    }

    private async UniTask ThrowAxeProcess(GameObject axe, MapCell targetPosition)
    {
        // Начальная и конечная позиции
        Vector3 startPosition = transform.position;

        // Расчет угла втыкания
        Vector3 direction = (targetPosition.transform.position - startPosition).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        float elapsedTime = 0f;

        while (elapsedTime < flightTime)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / flightTime;

            // Интерполяция позиции
            axe.transform.position = Vector3.Lerp(startPosition, targetPosition.transform.position, t);

            // Вращение топора
            axe.transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);

            await UniTask.Yield(PlayerLoopTiming.Update);
        }

        // Устанавливаем конечное положение
        axe.transform.position = targetPosition.transform.position;

        // Поворачиваем топор в сторону цели
        axe.transform.rotation = Quaternion.Euler(0, 0, angle - 90f);

        _targetCell = targetPosition;
    }


    private bool CheckPlayerDistance()
    {
        var playerCell = _enemy.Map.GetPlayerCell();

        var distance = _enemy.Map.Presenter.CountCellsBetween(_enemy.gameObject, playerCell.gameObject);

        if (distance >= _distanceToShout)
        {
            return true;
        }

        return false;

    }

    


    private async UniTask<bool> CheckShout(MapCell playerCell)
    {
        if (CheckPlayerDistance() && !_goToAxe)
        {

            DashUnPrepare();

            BootStrap.EventBus.Raise(new CanNotAction());

            _axe.transform.SetParent(playerCell.transform);

            await ThrowAxeProcess(_axe, playerCell);

            await playerCell.EntityInside.GetDamage(_damage);

            BootStrap.EventBus.Raise(new CanAction());

            _goToAxe = true;
            
            return true;
        }

        if (_goToAxe)
        {
            if (_enemy.ThisMapSell == _targetCell)
            {
                _goToAxe = false;
                _targetCell = null;
                _axe.transform.SetParent(_enemy.transform);
                _axe.transform.rotation = _startAxeRotation;
                return true;
            }

            MoveToClosestCell(_targetCell);

            return true;
        }

        return false;
    }

    private float GetAngle(Transform boss, Transform player)
    {
        // Получаем координаты
        Vector2 bossPos = boss.position;
        Vector2 playerPos = player.position;

        // Вычисляем угол
        float angle = Mathf.Atan2(playerPos.y - bossPos.y, playerPos.x - bossPos.x) * Mathf.Rad2Deg;

        // Приводим угол к диапазону 0–360
        if (angle < 0)
            angle += 360;

        return angle;
    }

    private async UniTask Dash(MapCell playerCell)
    {
        //_enemy.Map.MoveToCell(_enemy.ThisMapSell, playerCell, gameObject);
        if (_recoloredCells.Contains(playerCell))
        {
            await AttackAnimation(playerCell.transform);
            playerCell.EntityInside.GetDamage(_damage);
        }

        DashUnPrepare();
        _enemy.ChangeColor(Color.red);
    }


    private void DashPrepare(MapCell playerCell)
    {
        var func = _enemy.Map.Presenter;
        _enemy.ChangeColor(Color.cyan);

        var angle = Mathf.Round(GetAngle(_enemy.transform, playerCell.transform));

        MapCell cell1 = null;
        MapCell cell2 = null;

        switch (angle)
        {
            case 270:
            case 90:
                _recoloredCells = func.GetDiagonals(playerCell.Number);
                _recoloredCells.Add(playerCell);
                foreach (var cell in _recoloredCells)
                {
                    func.RecolorToAnyColorCell(cell, Color.red);
                }

                return;
            case 240:
            case 60:
                cell1 = func.GetLeftUpDiagonal(playerCell.Number);
                cell2 = func.GetRightDownDiagonal(playerCell.Number);
                break;
            case 300:
                cell1 = func.GetLeftDownDiagonal(playerCell.Number);
                cell2 = func.GetRightUpDiagonal(playerCell.Number);
                break;
            case 210:
                cell1 = func.GetUpLineCell(playerCell.Number);
                cell2 = func.GetRightDownDiagonal(playerCell.Number);
                break;

            case 180:
            case 0:
                cell1 = func.GetUpLineCell(playerCell.Number);
                cell2 = func.GetDownLineCell(playerCell.Number);
                break;

            case 150:
                cell1 = func.GetRightUpDiagonal(playerCell.Number);
                cell2 = func.GetDownLineCell(playerCell.Number);
                break;

            case 120:
                cell1 = func.GetRightUpDiagonal(playerCell.Number);
                cell2 = func.GetLeftDownDiagonal(playerCell.Number);

                break;

            case 30:
                cell1 = func.GetLeftUpDiagonal(playerCell.Number);
                cell2 = func.GetDownLineCell(playerCell.Number);

                break;


            case 330:
                cell1 = func.GetUpLineCell(playerCell.Number);
                cell2 = func.GetLeftDownDiagonal(playerCell.Number);

                break;

        }

        _recoloredCells.Add(cell1);
        _recoloredCells.Add(cell2);
        _recoloredCells.Add(playerCell);

        func.RecolorToAnyColorCell(cell1, Color.red);
        func.RecolorToAnyColorCell(playerCell, Color.red);
        func.RecolorToAnyColorCell(cell2, Color.red);

        //var cell1 = func.GetDownLineCell(playerCell.Number);
        //var cell2 = func.GetUpLineCell(playerCell.Number);

        //Debug.Log(cell1.name);
        //Debug.Log(cell2.name);

        //_recoloredCells.Add(cell1);
        //_recoloredCells.Add(cell2);
        //_recoloredCells.Add(playerCell);

        //func.RecolorToAnyColorCell(cell1, Color.red);
        //func.RecolorToAnyColorCell(playerCell, Color.red);
        //func.RecolorToAnyColorCell(cell2, Color.red);


    }

    private void DashUnPrepare()
    {
        if (_recoloredCells.Count > 0)
        {
            foreach (var cell in _recoloredCells)
            {
                _enemy.Map.Presenter.RecolorToAnyColorCell(cell, cell.DefaultColor);
            }
            _recoloredCells.Clear();
        }
    }


    private async void CheckDash(MapCell playerCell)
    {
        if (_dashCouldownRemaining <= 0)
        {

            if (_canDash)
            {

                await Dash(playerCell);
                _canDash = false;
                _additionDash = true;
                ResetDashCouldownRemaining();
            }
            else
            {
                DashPrepare(playerCell);
                _canDash = true;
            }
            
        }

        _dashCouldownRemaining--;
    }

    public override async UniTask Action()
    {
        var playerCell = _enemy.Map.GetPlayerCell();

        // Сначало проверяем бросок
        if (await CheckShout(playerCell)) return;


        // Потом проверяем dash
        if (!_goToAxe)
        {
            CheckDash(playerCell);
            if (!_canDash)
            {
                // Проверяем, не стоим ли мы возле игрока
                float distanceToPlayerFromHere = Vector3.Distance(_enemy.ThisMapSell.transform.position, playerCell.transform.position);
                if (distanceToPlayerFromHere <= 1.2f)
                {
                    if (_additionDash)
                    {
                        _additionDash = false;
                        return;
                    }


                    await AttackAnimation(playerCell.transform);
                    playerCell.EntityInside.GetDamage(_damage);
                    return;
                }

                MoveToClosestCell(playerCell);
            }
        }


    }

    private async void MoveToClosestCell(MapCell playerCell)
    {
        // Определяем слой клеток
        LayerMask layerMask = 1 << 6; // Предположим, слой клеток — 6

        // Радиус поиска соседей (можно настроить в зависимости от размера поля)
        float searchRadius = 1f;

        // Найти все соседние клетки вокруг врага
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(_enemy.ThisMapSell.transform.position, searchRadius, layerMask);


        // Кортеж = дистанция и приоритет
        Dictionary<Collider2D, (float, int)> cellsAndItsDist = new Dictionary<Collider2D, (float, int)>();

        // Хранение ближайшей клетки
        MapCell bestCell = null;


        float minDistanceToPlayer = float.MaxValue;

        // Перебираем соседние клетки
        foreach (Collider2D col in hitColliders)
        {
            // Текущий приоритет клетки. По умолчанию 5
            int prioritet = 5;

            var mapCell = col.GetComponent<MapCell>();

            // Пропускаем текущую клетку врага 
            if (mapCell == _enemy.ThisMapSell)
                continue;

            if (mapCell.gameObject.layer == 7) continue;

            if (!mapCell.Hollow)
            {
                if (mapCell.EntityInside != null)
                {
                    if (mapCell.EntityInside.IsAlife)
                    {
                        continue;
                    }
                    if (!mapCell.EntityInside.IsAlife)
                    {
                        prioritet = 4;
                    }
                }
                else
                {
                    continue;
                }
            }

            // Рассчитываем расстояние до игрока
            float distanceToPlayer = Vector3.Distance(mapCell.transform.position, playerCell.transform.position);



            cellsAndItsDist[col] = (distanceToPlayer, prioritet);

        }

        if (cellsAndItsDist.Count >= 2)
        {
            // Находим два минимальных значения float
            var minValues = cellsAndItsDist
                .OrderBy(pair => pair.Value.Item1)
                .Take(2)
                .ToList();

            var firstMin = minValues[0];
            var secondMin = minValues[1];


            //Debug.Log(firstMin.Value.Item1);
            //Debug.Log(secondMin.Value.Item1);

            var distance1 = firstMin.Value.Item1;
            var distance2 = secondMin.Value.Item1;

            var difference = Math.Abs(distance1 - distance2);

            var proritet1 = firstMin.Value.Item2;
            var proritet2 = secondMin.Value.Item2;


            if (difference <= 0.5f)
            {
                // Сравниваем значения int
                if (proritet1 > proritet2 || proritet1 == proritet2)
                {

                    //if (Math.Max(secondMin.Value.Item1, firstMin.Value.Item1) - Math.Min(secondMin.Value.Item1, firstMin.Value.Item1) > 0.2f)
                    //{
                    //    bestCell = secondMin.Key.GetComponent<MapCell>();
                    //}
                    //else
                    //{
                    bestCell = firstMin.Key.GetComponent<MapCell>();
                    //}


                }
                else if (proritet1 < proritet2)
                {
                    bestCell = secondMin.Key.GetComponent<MapCell>();
                }
            }
            else
            {
                bestCell = firstMin.Key.GetComponent<MapCell>();
            }


        }
        else if (cellsAndItsDist.Count == 1)
        {
            bestCell = cellsAndItsDist.FirstOrDefault().Key.GetComponent<MapCell>();
        }


        // Если есть подходящая клетка, перемещаем врага
        // Перемещаем врага в лучшую клетку
        if (bestCell != null)
        {
            bestCell.SetObjectOnCellBaforeAnim(gameObject);
            await _enemy.MovePlayerAsync(bestCell);
            _enemy.Map.MoveToCell(_enemy.ThisMapSell, bestCell, gameObject);
        }


    }

    protected override void WhatDoWhenEnterToStage()
    {
        _enemy.ChangeColor(Color.red);
        _axe.SetActive(true);
    }

    public override void WhatDoWhenExitFromStage()
    {
        _axe.SetActive(false);
    }
}

