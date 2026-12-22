using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Mag : Enemy, IShowRangeAttack
{

    [SerializeField] private int attackRange = 2; // Радиус атаки
    private float _secureDistance = 1f;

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

    private async UniTask MoveMagTowardsPlayer(MapCell thisCell, MapCell playerCell)
    {
        var player = playerCell.EntityInside;

        if (!player.IsAlife) return;


        if (CanShootPlayer(thisCell, playerCell))
        {

            await ShoutAnimation(playerCell.transform);
            player.GetDamage(_damage, this);
            Destroy(_fireball);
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
            if (number_cell_this < number_cell_player && !skip)
            {
                hitColliders = hitColliders
                .Where(cell =>
                {
                    var mapCell = cell.GetComponent<MapCell>();

                    bool entityIndise = true;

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
                var cellA = cellsList2.Last().GetComponent<MapCell>();
                cellA.SetObjectOnCellBaforeAnim(gameObject);
                await MovePlayerAsync(cellA);
                Map.MoveToCell(thisCell, cellsList2.Last().GetComponent<MapCell>(), gameObject);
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

                var cellA = hitColliders.First().GetComponent<MapCell>();
                cellA.SetObjectOnCellBaforeAnim(gameObject);
                await MovePlayerAsync(cellA);
                Map.MoveToCell(thisCell, hitColliders.First().GetComponent<MapCell>(), gameObject);
                return;
            }

        }

        // Проверяем, не стоим ли мы возле игрока
        //float distanceToPlayerFromHere = Vector3.Distance(ThisMapSell.transform.position, playerCell.transform.position);

    }



    // Метод для получения диагоналей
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

        // Определяем слой клеток
        LayerMask layerMask = 1 << 6; // Предположим, слой клеток — 6

        // Радиус поиска соседей (можно настроить в зависимости от размера поля)
        float searchRadius = 1f;

        // Найти все соседние клетки вокруг врага
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(ThisMapSell.transform.position, searchRadius, layerMask);

        // Преобразуем hitColliders в MapCell и отфильтруем
        List<MapCell> collidersCells = hitColliders
            .Select(hit => hit.GetComponent<MapCell>())
            .Where(cell => cell != null && cell != ThisMapSell && !result.Contains(cell)) // Исключаем текущую клетку
            .ToList();

        // Объединяем списки
        result.AddRange(collidersCells);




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

