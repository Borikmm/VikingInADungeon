using Cysharp.Threading.Tasks;
using DG.Tweening;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using UnityEngine;

public class Archer : Enemy, IShowRangeAttack
{
    [SerializeField] private int attackRange = 2; // Радиус атаки
    [SerializeField] SpriteRenderer _weapon;
    [SerializeField] SpriteRenderer _arrowPrefub;
    private GameObject _arrow;


    [SerializeField] float _arrowSpeed;


    private float _secureDistance = 1f;

    protected override void Dead()
    {
        var color = _weapon.color;
        color.a = 0.3f;
        _weapon.color = color;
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

    /// <summary>
    /// Проверяем опасно ли ходить на эту клетку
    /// </summary>
    /// <param name="thisCell"></param>
    /// <param name="playerCell"></param>
    /// <returns></returns>
    private bool CheckDangerous(MapCell thisCell, MapCell playerCell)
    {



        var distance = Vector3.Distance(thisCell.transform.position, playerCell.transform.position);


        if (distance < _secureDistance)
        {
            return true;
        }

        return false;
    }


    private async UniTask ShoutAnimation(Transform target)
    {
        _arrow = Instantiate(_arrowPrefub, transform.position, Quaternion.identity).gameObject;
        _arrow.transform.rotation = Quaternion.Euler(_arrow.transform.rotation.eulerAngles.x, _arrow.transform.rotation.eulerAngles.y, Mathf.Atan2(target.position.y - _arrow.transform.position.y, target.position.x - _arrow.transform.position.x) * Mathf.Rad2Deg);
        await _arrow.transform.DOMove(target.position, _arrowSpeed).AsyncWaitForCompletion();
    }

    private async UniTask MoveArcherTowardsPlayer(MapCell thisCell, MapCell playerCell)
    {
        var player = playerCell.EntityInside;

        if (!player.IsAlife) return;


        if (CanShootPlayer(thisCell, playerCell))
        {
            await ShoutAnimation(playerCell.transform);
            player.GetDamage(_damage, this);
            Destroy(_arrow);
            return;
        }

        else
        {
            var number_cell_player = playerCell.Number;
            var number_cell_this = thisCell.Number;


            LayerMask layerMask = 1 << 6; // Предположим, слой клеток — 6

            // Радиус поиска соседей (можно настроить в зависимости от размера поля)
            float searchRadius = 1f;

            // Найти все соседние клетки вокруг врага
            Collider2D[] hitColliders = Physics2D.OverlapCircleAll(thisCell.transform.position, searchRadius, layerMask);

            bool skip = false;
            if (number_cell_this - number_cell_player == -2 || number_cell_this - number_cell_player == 2)
            {
                hitColliders = hitColliders
                .Where(cell =>
                {
                    var mapCell = cell.GetComponent<MapCell>();

                    bool entityIndise = true;
                    // или занятые клетки живыми

                    if (!mapCell.Hollow)
                    {

                        if (mapCell.EntityInside != null)
                        {
                            if (mapCell.EntityInside is BaseEntity && mapCell.EntityInside.IsAlife)
                            {
                                entityIndise = false;
                            }

                            // Это я сделал для коректного обносления после хода игрока и хода врага на зеленую клетку
                            if (mapCell.EntityInside == null && mapCell.ContainsObjects.Count == 0)
                            {
                                entityIndise = false;
                            }
                        }
                        else
                        {
                            entityIndise = false;
                        }
                        
                    }

                    return !mapCell.IsAbyss && entityIndise && thisCell != mapCell;
                })
                .ToArray();
                skip = true;
            }


            // Клетка игрока выше клетки лучника
            if (number_cell_this <  number_cell_player && !skip)
            {
                hitColliders = hitColliders
                .Where(cell =>
                {
                    var mapCell = cell.GetComponent<MapCell>();

                    bool entityIndise = true;
                    // или занятые клетки живыми

                    if (!mapCell.Hollow)
                    {
                        if (mapCell.EntityInside is BaseEntity && mapCell.EntityInside.IsAlife)
                        {
                            entityIndise = false;
                        }

                        // Это я сделал для коректного обносления после хода игрока и хода врага на зеленую клетку
                        if (mapCell.EntityInside == null && mapCell.ContainsObjects.Count == 0)
                        {
                            entityIndise = false;
                        }
                    }

                    return mapCell.Number >= number_cell_this - 1 && !mapCell.IsAbyss && entityIndise && thisCell != mapCell;
                })
                .ToArray();
            }
            // Клетка игрока ниже клетки лучника
            else if (number_cell_this > number_cell_player && !skip)
            {
                hitColliders = hitColliders
                .Where(cell =>
                {
                    var mapCell = cell.GetComponent<MapCell>();

                    bool entityIndise = true;
                    // или занятые клетки живыми

                    if (!mapCell.Hollow)
                    {
                        if (mapCell.EntityInside is BaseEntity && mapCell.EntityInside.IsAlife)
                        {
                            entityIndise = false;
                        }

                        // Это я сделал для коректного обносления после хода игрока и хода врага на зеленую клетку
                        if (mapCell.EntityInside == null && mapCell.ContainsObjects.Count == 0)
                        {
                            entityIndise = false;
                        }
                    }

                    return mapCell.Number <= number_cell_this - 1 && !mapCell.IsAbyss && entityIndise && thisCell != mapCell;
                })
                .ToArray();
            }

            // Проверяем есть ли в ближайших клетках те, с которых можно попасть в игрока
            List<MapCell> cellsList = new List<MapCell>();
            foreach (Collider2D col in hitColliders)
            {
                var cell = col.GetComponent<MapCell>();

                if (CanShootPlayer(cell, playerCell))
                {
                    cellsList.Add(cell);
                }
            }


            // Есть только одна клетка с которой можно попасть
            if (cellsList.Count == 1)
            {

                
                if (!CheckDangerous(cellsList.First(), playerCell))
                {
                    //Debug.Log("11");
                    // Не опасно, ходим.

                    cellsList.First().SetObjectOnCellBaforeAnim(gameObject);

                    await MovePlayerAsync(cellsList.First());
                    Map.MoveToCell(thisCell, cellsList.First(), gameObject);
                    return;
                }
                // опасно, ходим в другое место
                else
                {

                }
            }


            // Есть соседние клетки, на которых можно попасть в игрока
            if (cellsList.Count > 1)
            {
                // фильтруем массив по расстоянию до игрока, ставя самую ближнюю первой
                var cellsList2 = cellsList
                    .OrderBy(cell => Vector3.Distance(cell.transform.position, player.transform.position))
                    .ToArray();

                //Debug.Log("333");
                cellsList2.Last().SetObjectOnCellBaforeAnim(gameObject);
                await MovePlayerAsync(cellsList2.Last());
                Map.MoveToCell(thisCell, cellsList2.Last(), gameObject);
                return;
            }
            // Сходить некуда, ходим на самую ближнюю клетку.
            else
            {
                // фильтруем массив по расстоянию до игрока, ставя самую ближнюю первой
                hitColliders = hitColliders
                    .OrderBy(cell => Vector3.Distance(cell.transform.position, player.transform.position))
                    .ToArray();

                if (hitColliders.Length == 0)
                {
                    return;
                }
                var cell = hitColliders.First().GetComponent<MapCell>();
                cell.SetObjectOnCellBaforeAnim(gameObject);
                await MovePlayerAsync(cell);
                Map.MoveToCell(thisCell, cell, gameObject);
                return;
            }

        }

        // Проверяем, не стоим ли мы возле игрока
        //float distanceToPlayerFromHere = Vector3.Distance(ThisMapSell.transform.position, playerCell.transform.position);

    }



    // Метод для получения диагоналей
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

            if (value.IsAbyss) return;


            list.Add(value);
        }
    }


    public void ShowAttackRange()
    {
        if (_isDeadOnNextIter) return;


            Debug.Log($"Получаю клетки вокруг {ThisMapSell.Number}");
        var attackableCells = GetDiagonals(ThisMapSell.Number);
        
        // Перекрашиваем клетки, на которые лучник может атаковать
        Map.Presenter.SeeEnemysMove = true;
        foreach (var cell in attackableCells)
        {
            Map.Presenter.RecolorToGreenCell(cell);
        }
    }

}
