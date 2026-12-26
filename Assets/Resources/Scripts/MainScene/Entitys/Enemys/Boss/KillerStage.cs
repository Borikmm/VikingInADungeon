using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;


public class KillerStage : StageBoss
{
    [SerializeField] private float flightTime;
    [SerializeField] private float rotationSpeed;
    [SerializeField] private int _distanceToShout = 3;



    private readonly List<MapCell> _recoloredCells = new();
    private MapCell _targetCell;
    private Quaternion _startAxeRotation;
    private Vector3 _startAxePosition;
    private int _dashCountdown;

    public override void Init(DungeonBoss enemy, GameObject axe)
    {
        base.Init(enemy, axe);
        _startAxeRotation = _axe.transform.localRotation;
        _startAxePosition = _axe.transform.localPosition;
    }

    public override void Dead()
    {
        WhatDoWhenExitFromStage();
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
            if (!this || !targetPosition)
            {
                return;
            }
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


    private void RecoverAxe()
    {
        _targetCell = null;
        _axe.transform.SetParent(_enemy.transform);
        _axe.transform.localPosition = _startAxePosition;
        _axe.transform.localRotation = _startAxeRotation;
    }

    internal static int AttackAngle((int x, int y) boss, (int x, int y) player)
    {
        // Use the unstretched hex grid, independent of sprite and camera proportions.
        double dx = (player.x - boss.x) * System.Math.Sqrt(3);
        int dy = 2 * (player.y - boss.y) + (player.x & 1) - (boss.x & 1);
        int sector = (int)System.Math.Round(System.Math.Atan2(dy, dx) * 6 / System.Math.PI);
        return (sector + 12) % 12 * 30;
    }

    private void DashPrepare(MapCell playerCell)
    {
        var func = _enemy.Map.Presenter;
        _enemy.ChangeColor(Color.cyan);

        var origin = _enemy.ThisMapSell;
        int angle = AttackAngle((origin.X, origin.Y), (playerCell.X, playerCell.Y));

        MapCell cell1 = null;
        MapCell cell2 = null;

        switch (angle)
        {
            case 270:
            case 90:
                _recoloredCells.AddRange(func.GetDiagonals(playerCell.Number));
                break;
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

        if (cell1 != null)
        {
            _recoloredCells.Add(cell1);
        }
        if (cell2 != null)
        {
            _recoloredCells.Add(cell2);
        }
        KeepEscapeOpen(playerCell);
        _recoloredCells.Add(playerCell);

        foreach (var cell in _recoloredCells)
        {
            func.RecolorToAnyColorCell(cell, Color.red);
        }
    }

    private void KeepEscapeOpen(MapCell playerCell)
    {
        // The boss may pin the hero to a border. Leave at least one legal step unmarked.
        MapCell escape = null;
        foreach (var neighbor in _enemy.Map.Presenter.GetNeighbors(playerCell))
        {
            if (neighbor.IsAbyss || (neighbor.EntityInside && neighbor.EntityInside.IsAlife))
            {
                continue;
            }

            if (!_recoloredCells.Contains(neighbor))
            {
                return;
            }
            escape = neighbor;
        }
        if (escape != null)
        {
            _recoloredCells.Remove(escape);
        }
    }

    private void ClearWarning()
    {
        foreach (var cell in _recoloredCells)
        {
            _enemy.Map.Presenter.RecolorToAnyColorCell(cell, cell.DefaultColor);
        }
        _recoloredCells.Clear();
    }

    public override async UniTask Action()
    {
        var playerCell = _enemy.Map.GetPlayerCell();
        var from = _enemy.ThisMapSell;
        int distance = FlatHexGrid.Distance((from.X, from.Y), (playerCell.X, playerCell.Y));

        // Resolving a warned swing always consumes the turn, including a miss.
        if (_recoloredCells.Count > 0)
        {
            bool hit = _recoloredCells.Contains(playerCell);
            ClearWarning();
            _enemy.ChangeColor(Color.red);
            _dashCountdown = Random.Range(1, 4);
            if (hit)
            {
                await Strike(playerCell);
            }
            return;
        }

        if (_targetCell != null)
        {
            if (from == _targetCell)
            {
                RecoverAxe();
            }
            else if (playerCell == _targetCell && distance == 1)
            {
                RecoverAxe();
                await Strike(playerCell);
            }
            else
            {
                await _enemy.MoveToOpenCell(_enemy.Map.Presenter.NextStepToward(from, _targetCell));
            }
            return;
        }

        if (distance >= DungeonBoss.Setting("throw", _distanceToShout, 2, 3))
        {
            _axe.transform.SetParent(playerCell.transform);
            await ThrowAxeProcess(_axe, playerCell);
            if (this && playerCell && playerCell.EntityInside != null)
            {
                await playerCell.EntityInside.GetDamage(_damage, _enemy);
            }
            return;
        }

        if (_dashCountdown-- <= 0)
        {
            DashPrepare(playerCell);
            return;
        }

        await Pursue(playerCell);
    }

    internal void CaptureFury(EnemySnapshot saved)
    {
        saved.DashCountdown = _dashCountdown;
        saved.Warning = _recoloredCells.ConvertAll(cell => cell.Number).ToArray();
        saved.AxeTarget = _targetCell ? _targetCell.Number : 0;
        saved.AxeAngle = _axe.transform.eulerAngles.z;
    }

    protected override void WhatDoWhenEnterToStage()
    {
        var saved = _enemy.SavedState;
        _dashCountdown = saved?.DashCountdown ?? Random.Range(1, 4);
        _enemy.ChangeColor(Color.red);
        _axe.SetActive(true);
        if (saved == null)
        {
            return;
        }

        // A free hero step can separate the warned area from the current hero cell.
        if (saved.Warning != null && saved.Warning.Length > 0)
        {
            _enemy.ChangeColor(Color.cyan);
            foreach (int number in saved.Warning)
            {
                var cell = _enemy.Map.GetCellWithNumber(number);
                if (cell)
                {
                    _recoloredCells.Add(cell);
                    _enemy.Map.Presenter.RecolorToAnyColorCell(cell, Color.red);
                }
            }
        }
        if (saved.AxeTarget > 0)
        {
            _targetCell = _enemy.Map.GetCellWithNumber(saved.AxeTarget);
            if (_targetCell)
            {
                _axe.transform.SetParent(_targetCell.transform, true);
                _axe.transform.position = _targetCell.transform.position;
                _axe.transform.rotation = Quaternion.Euler(0, 0, saved.AxeAngle);
            }
        }
    }

    public override void WhatDoWhenExitFromStage()
    {
        ClearWarning();
        RecoverAxe();
        _axe.SetActive(false);
    }
}
