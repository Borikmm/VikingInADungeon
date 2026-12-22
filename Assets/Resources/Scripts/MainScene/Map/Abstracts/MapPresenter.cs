
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public abstract class MapPresenter : IEventReceiver<CanAction>, IEventReceiver<CanNotAction>
{

    /// <summary>
    /// Переменная, которая говорит, что сейчас включен режим просмотра вохможного хода врага, а значит плеер хзодить на эти лктеки не может
    /// </summary>
    public bool SeeEnemysMove = false;

    protected MapModel _mapModel;


    public List<MapCell> GreenCells => _mapModel.GreenCells;


    private Map _map;


    private bool _canAction = true;



    private bool _isBossStage = false;



    private Color _cellMoveColor = new Color(134f / 255f, 236f / 255f, 106f / 255f, 106f / 255f);

    public MapPresenter(MapModel mapModel, Map map)
    {
        _mapModel = mapModel;
        _map = map;


        BootStrap.EventBus.Register(this as IEventReceiver<CanNotAction>);
        BootStrap.EventBus.Register(this as IEventReceiver<CanAction>);
    }

    public void ChangePlayerPos((int, int) pos)
    {
        _mapModel.PlayerPosition = pos;
    }

    protected abstract void UnRegisterFromEvents();

    public void ClearPlayerMove()
    {
        foreach (MapCell cell in GreenCells)
        {
            cell.SetStartColor();
        }
        _mapModel.GreenCells.Clear();

        SeeEnemysMove = false;
    }

    /// <summary>
    /// Функция которая перемещает содержимое одной клетки в другую. Не подразумевает ошибочных принимаемых значений
    /// </summary>
    /// <param name="from"></param>
    /// <param name="to"></param>
    public void MoveFromCellToCell(MapCell from, MapCell to, GameObject what)
    {
        // Добавляем обьект в клетку в которую он идет
        to.SetObjectInside(what);

        var entity = what.GetComponent<BaseEntity>();
        if (entity != null)
        {
            // меняем текущую клетку у обьекта, который передвигается
            entity.ThisMapSell = to;
            entity.Move(to);
        }

        // Убираем обьект у клетки в которой он был
        from.RemoveObjectInside(what);


        if (from.ContainsObjects.Count == 0)
        {
            // Изменяем свободные клетки
            _mapModel.WisdomCells.Add((from.X, from.Y));
        }

        _mapModel.WisdomCells.Remove((to.X, to.Y));
    }

    /// <summary>
    /// Возвращает дистанцию в клетках от обьекта до обьекта (от клетки до клетки)
    /// </summary>
    /// <param name="startPoint"></param>
    /// <param name="endPoint"></param>
    /// <returns></returns>
    public int CountCellsBetween(GameObject startPoint, GameObject endPoint)
    {
        LayerMask cellLayer = 1 << 6;
        // Направление луча
        Vector2 direction = (endPoint.transform.position - startPoint.transform.position).normalized;

        // Дистанция между точками
        float distance = Vector2.Distance(startPoint.transform.position, endPoint.transform.position);

        // Выпускаем 2D-луч и получаем ВСЕ объекты, через которые он проходит
        RaycastHit2D[] hits = Physics2D.RaycastAll(startPoint.transform.position, direction, distance, cellLayer);

        // Подсчитываем объекты с нужным слоем
        int cellCount = 0;
        foreach (var hit in hits)
        {
            if (hit.collider != null && hit.collider.gameObject != startPoint && hit.collider.gameObject != endPoint)
            {
                cellCount++;
            }
        }

        return cellCount;
    }

    /// <summary>
    /// Что происходит при нажатии на клетку
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    public async void OnCellClicked(int x, int y)
    {
        if (!_canAction)
        {
            return;
        }
        var cell = _mapModel.MapCells[y][x];
        // Проверяем не нажал ли игрок на зеленую клетку
        if (cell.GetComponent<SpriteRenderer>().material.GetColor("_Tint") == _cellMoveColor && !SeeEnemysMove)
        {
            _canAction = false;
            await _mapModel.Player.ActionFromMode(cell);
            return;
        }

        ClearPlayerMove();

        // Проверяем кто в клетке
        if (cell.EntityInside != null)
        {
            if (cell.EntityInside.tag == "Player")
            {
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
            }

            if (cell.EntityInside != null)
            {
                if (!cell.EntityInside.IsAlife) return;

                if (cell.EntityInside is IShowRangeAttack rangeAttackClass)
                {
                    rangeAttackClass.ShowAttackRange();
                }
            }
        }








        //Debug.Log($"You pressed: <{x} : {y}>");
    }


    public void RecolorToGreenCell(MapCell cell)
    {
        Material skyboxMaterial = cell.GetComponent<SpriteRenderer>().material;
        // Устанавливаем новый цвет
        if (skyboxMaterial.HasProperty("_Tint")) // Например, если есть _Tint
        {
            skyboxMaterial.SetColor("_Tint", _cellMoveColor);
        }
        _mapModel.GreenCells.Add(cell);
    }

    /// <summary>
    /// Простая перекраска
    /// </summary>
    /// <param name="cell"></param>
    /// <param name="color"></param>
    public void RecolorToAnyColorCell(MapCell cell, Color color)
    {
        try
        {
            Material skyboxMaterial = cell.GetComponent<SpriteRenderer>().material;
            // Устанавливаем новый цвет
            if (skyboxMaterial.HasProperty("_Tint")) // Например, если есть _Tint
            {
                skyboxMaterial.SetColor("_Tint", color);
            }

            cell.ColorNow = color;
        }
       
        catch (Exception e)
        {
            Debug.LogWarning("No material:  " + e);
        }

    }

    public void SetEntityOnRandomCell(BaseEntity entity)
    {
        var randPos = UnityEngine.Random.Range(0, _mapModel.WisdomCells.Count);

        var randPosCell = _mapModel.WisdomCells[randPos];

        var randWisdomCell = _mapModel.MapCells[randPosCell.Item2][randPosCell.Item1];

        entity.ThisMapSell = randWisdomCell;

        randWisdomCell.SetObjectInside(entity.gameObject);

        _mapModel.WisdomCells.Remove(randPosCell);

        if (entity is DungeonBoss)
        {
            _isBossStage = true;
        }

        // Даем путь к игроку
        FindWayTo(randWisdomCell, _mapModel.Player.ThisMapSell);
    }

    public void SetEntityOnCell(int x, int y, GameObject entity)
    {
        var pos = (x, y);
        if (_mapModel.WisdomCells.Contains(pos))
        {
            var randWisdomCell = _mapModel.MapCells[pos.Item2][pos.Item1];
            randWisdomCell.SetObjectInside(entity);

            var isEntity = entity.GetComponent<BaseEntity>();
            if (isEntity != null)
                isEntity.ThisMapSell = randWisdomCell;

            _mapModel.WisdomCells.Remove(pos);
        }
        else
        {
            GameObject.Destroy(entity);
            Debug.LogWarning($"Такой свободной позиции на поле нет!: {pos}");
            return;
        }
    }

    /// <summary>
    /// Получаем позиции клеток где может быть лестница (обьект для переехода на следующий этаж)
    /// </summary>
    /// <returns></returns>
    public List<int> GetPositionsStair()
    {
        // Получаем только нечетные позиции X, чтобы не было проблем при спавне с flat картой
        List<int> oddNumbers = new List<int>();

        // Получаем все нечетные числа от 1 до X
        for (int i = 1; i <= _mapModel.X - 1; i++)
        {
            if (i % 2 != 0) // Проверяем, является ли число нечетным
            {
                oddNumbers.Add(i);
            }
        }

        List<int> newList = new List<int>();
        // Убираем все клетки которые не пустые
        for (int i = 0; i <= oddNumbers.Count - 1; i++)
        {
            var cell = _mapModel.MapCells[_mapModel.Y - 1][oddNumbers[i]];
            if (cell.Hollow && cell.ContainsObjects.Count == 0)
            {
                newList.Add(oddNumbers[i]);
            }
            // Добавляем также лестницу на клетку с трупом
            else
            {
                if (cell.EntityInside != null)
                {
                    if (!cell.EntityInside.IsAlife)
                    {
                        newList.Add(oddNumbers[i]);
                    }
                }
            }
        }
        return newList;
    }


    public MapCell GetLeftUpDiagonal(ref int cellId)
    {
        var chet = _map.GetChetNumCell(cellId);

        if (chet)
        {
            var mas = _map.GetMassWithNumber(cellId);
            if (mas[0] == cellId)
            {
                return null;
            }

            cellId = cellId - 1;
            return _map.GetCellWithNumber(cellId);
        }
        else
        {
            // Получаем массив 
            var mas = _map.GetMassWithNumber(cellId, 1);

            // Получаем индекс элемента
            var index_now = _map.GetIndexCellInMas(_map.GetMassWithNumber(cellId), cellId);

            // Перемещаем на + 1
            var index = index_now - 1;

            if (mas == null) return null;
            if (index >= mas.Length || index < 0 || index == -1) return null;
            cellId = mas[index];
            return _map.GetCellWithNumber(mas[index]);
        }
    }

    public MapCell GetLeftUpDiagonal(int cellId)
    {
        var chet = _map.GetChetNumCell(cellId);

        if (chet)
        {
            var mas = _map.GetMassWithNumber(cellId);
            if (mas[0] == cellId)
            {
                return null;
            }

            cellId = cellId - 1;
            return _map.GetCellWithNumber(cellId);
        }
        else
        {
            // Получаем массив 
            var mas = _map.GetMassWithNumber(cellId, 1);

            // Получаем индекс элемента
            var index_now = _map.GetIndexCellInMas(_map.GetMassWithNumber(cellId), cellId);

            // Перемещаем на + 1
            var index = index_now - 1;

            if (mas == null) return null;
            if (index >= mas.Length || index < 0 || index == -1) return null;
            return _map.GetCellWithNumber(mas[index]);
        }
    }


    // Метод для получения диагоналей
    public List<MapCell> GetDiagonals(int cellId)
    {
        List<MapCell> result = new List<MapCell>();

        result.AddRange(new[]
        {
            GetLeftUpDiagonal(cellId),
            GetRightUpDiagonal(cellId),
            GetLeftDownDiagonal(cellId),
            GetRightDownDiagonal(cellId)
        }.Where(cell => cell != null));

        return result;
    }

    public MapCell GetRightUpDiagonal(ref int cellId)
    {
        var chet = _map.GetChetNumCell(cellId);
        if (chet)
        {
            var mas = _map.GetMassWithNumber(cellId);
            if (mas[mas.Length - 1] == cellId)
            {
                return null;
            }

            cellId = cellId + 1;
            return _map.GetCellWithNumber(cellId);
        }
        else
        {
            // Получаем массив 
            var mas = _map.GetMassWithNumber(cellId, 1);

            // Получаем индекс элемента
            var index_now = _map.GetIndexCellInMas(_map.GetMassWithNumber(cellId), cellId);

            // Перемещаем на + 1
            var index = index_now + 1;

            if (mas == null) return null;
            if (index >= mas.Length || index < 0 || index == -1) return null;
            cellId = mas[index];
            return _map.GetCellWithNumber(mas[index]);
        }
    }

    public MapCell GetRightUpDiagonal(int cellId)
    {
        var chet = _map.GetChetNumCell(cellId);
        if (chet)
        {
            var mas = _map.GetMassWithNumber(cellId);
            if (mas[mas.Length - 1] == cellId)
            {
                return null;
            }

            cellId = cellId + 1;
            return _map.GetCellWithNumber(cellId);
        }
        else
        {
            // Получаем массив 
            var mas = _map.GetMassWithNumber(cellId, 1);

            // Получаем индекс элемента
            var index_now = _map.GetIndexCellInMas(_map.GetMassWithNumber(cellId), cellId);

            // Перемещаем на + 1
            var index = index_now + 1;

            if (mas == null) return null;
            if (index >= mas.Length || index < 0 || index == -1) return null;
            return _map.GetCellWithNumber(mas[index]);
        }
    }

    public MapCell GetLeftDownDiagonal(ref int cellId)
    {
        var chet = _map.GetChetNumCell(cellId);

        if (chet)
        {
            // Получаем массив 
            var mas = _map.GetMassWithNumber(cellId, -1);

            // Получаем индекс элемента
            var index_now = _map.GetIndexCellInMas(_map.GetMassWithNumber(cellId), cellId);

            // Перемещаем на + 1
            var index = index_now - 1;

            if (mas == null) return null;
            if (index >= mas.Length || index < 0 || index == -1) return null;
            cellId = mas[index];
            return _map.GetCellWithNumber(mas[index]);
        }
        else
        {
            cellId = cellId - 1;
            return _map.GetCellWithNumber(cellId);
        }
    }

    public MapCell GetLeftDownDiagonal(int cellId)
    {
        var chet = _map.GetChetNumCell(cellId);

        if (chet)
        {
            // Получаем массив 
            var mas = _map.GetMassWithNumber(cellId, -1);

            // Получаем индекс элемента
            var index_now = _map.GetIndexCellInMas(_map.GetMassWithNumber(cellId), cellId);

            // Перемещаем на + 1
            var index = index_now - 1;

            if (mas == null) return null;
            if (index >= mas.Length || index < 0 || index == -1) return null;
            return _map.GetCellWithNumber(mas[index]);
        }
        else
        {
            cellId = cellId - 1;
            return _map.GetCellWithNumber(cellId);
        }
    }

    public MapCell GetRightDownDiagonal(ref int cellId)
    {
        // Определяем четность клетки
        bool chet = _map.GetChetNumCell(cellId);
        if (chet)
        {
            // Получаем массив на один меньше
            var mas = _map.GetMassWithNumber(cellId, -1);

            // Получаем индекс элемента
            var index_now = _map.GetIndexCellInMas(_map.GetMassWithNumber(cellId), cellId);

            // Перемещаем на + 1
            var index = index_now + 1;

            if (mas == null) return null;
            if (index >= mas.Length || index < 0 || index == -1) return null;
            cellId = mas[index];
            return _map.GetCellWithNumber(mas[index]);
        }
        else
        {
            cellId = cellId + 1;
            return _map.GetCellWithNumber(cellId);
        }
    }

    public MapCell GetRightDownDiagonal(int cellId)
    {
        // Определяем четность клетки
        bool chet = _map.GetChetNumCell(cellId);
        if (chet)
        {
            // Получаем массив на один меньше
            var mas = _map.GetMassWithNumber(cellId, -1);

            // Получаем индекс элемента
            var index_now = _map.GetIndexCellInMas(_map.GetMassWithNumber(cellId), cellId);

            // Перемещаем на + 1
            var index = index_now + 1;

            if (mas == null) return null;
            if (index >= mas.Length || index < 0 || index == -1) return null;
            return _map.GetCellWithNumber(mas[index]);
        }
        else
        {
            cellId = cellId + 1;
            return _map.GetCellWithNumber(cellId);
        }
    }


    public MapCell GetUpLineCell(ref int cellId)
    {
        var different = _mapModel.AllMassCells[1][0] - _mapModel.AllMassCells[0][0];

        var cell = _map.GetCellWithNumber(cellId + different);

        cellId += different;


        return cell;
    }

    public MapCell GetUpLineCell(int cellId)
    {
        var different = _mapModel.AllMassCells[1][0] - _mapModel.AllMassCells[0][0];

        var cell = _map.GetCellWithNumber(cellId + different);

        return cell;
    }

    public MapCell GetDownLineCell(ref int cellId)
    {
        var different = _mapModel.AllMassCells[1][0] - _mapModel.AllMassCells[0][0];

        var cell = _map.GetCellWithNumber(cellId - different);

        cellId -= different;

        return cell;
    }

    public MapCell GetDownLineCell(int cellId)
    {
        var different = _mapModel.AllMassCells[1][0] - _mapModel.AllMassCells[0][0];

        var cell = _map.GetCellWithNumber(cellId - different);

        return cell;
    }


    public MapCell GetLeftDoubleCell(int cellId)
    {
        var different = Math.Abs(_mapModel.AllMassCells[0][0] - _mapModel.AllMassCells[0][2]);

        var cell = _map.GetCellWithNumber(cellId - different);

        var cellThis = _map.GetCellWithNumber(cellId);
        if (cellThis == null || cell == null) return null;

        if (Vector2.Distance(cellThis.transform.position, cell.transform.position) >= 4f)
        {
            return null;
        }

        return cell;
    }

    public MapCell GetRightDoubleCell(int cellId)
    {
        var different = Math.Abs(_mapModel.AllMassCells[0][0] - _mapModel.AllMassCells[0][2]);

        var cell = _map.GetCellWithNumber(cellId + different);

        var cellThis = _map.GetCellWithNumber(cellId);
        if (cellThis == null || cell == null) return null;

        if (Vector2.Distance(cellThis.transform.position, cell.transform.position) >= 4f)
        {
            return null;
        }

        return cell;
    }

    // Это можно оптимизировать! Смотри как лучник находит player!
    /// <summary>
    /// Находит ближайшую клетку из шести возможных направлений.
    /// </summary>
    /// <returns>Ближайшая MapCell</returns>
    private MapCell GetClosestCell(MapCell from, MapCell to)
    {
        var idCell = from.Number;

        // Получаем все 6 возможных соседей
        var up = GetUpLineCell(idCell);
        var down = GetDownLineCell(idCell);
        var leftUp = GetLeftUpDiagonal(idCell);
        var rightUp = GetRightUpDiagonal(idCell);
        var leftDown = GetLeftDownDiagonal(idCell);
        var rightDown = GetRightDownDiagonal(idCell);

        // Проверяем, не достигли ли мы цели сразу
        if (up == to || down == to || leftUp == to || rightUp == to || leftDown == to || rightDown == to)
        {
            return to;
        }

        // Создаём список возможных клеток с их дистанцией до цели
        List<(MapCell cell, float distance)> candidates = new List<(MapCell, float)>
    {
        (up, up != null ? Vector2.Distance(up.transform.position, to.transform.position) : float.MaxValue),
        (down, down != null ? Vector2.Distance(down.transform.position, to.transform.position) : float.MaxValue),
        (leftUp, leftUp != null ? Vector2.Distance(leftUp.transform.position, to.transform.position) : float.MaxValue),
        (rightUp, rightUp != null ? Vector2.Distance(rightUp.transform.position, to.transform.position) : float.MaxValue),
        (leftDown, leftDown != null ? Vector2.Distance(leftDown.transform.position, to.transform.position) : float.MaxValue),
        (rightDown, rightDown != null ? Vector2.Distance(rightDown.transform.position, to.transform.position) : float.MaxValue)
    };

        // Выбираем клетку с минимальной дистанцией
        var closestCell = candidates.OrderBy(c => c.distance).FirstOrDefault();

        return closestCell.cell; // Возвращаем ближайшую клетку
    }

    /// <summary>
    /// Метод позволяет проложить путь из клетки к клетке, меняя бездну и делая из нее обычные клетки. 
    /// Путь находиться кратчайший
    /// </summary>
    /// <param name="from"></param>
    /// <param name="to"></param>
    public void FindWayTo(MapCell from, MapCell to)
    {
        if (from.IsAbyss)
        {
            _mapModel.WisdomCells.Add(new(from.X, from.Y));
            from.SetStandart();
        }

        if (from == null || to == null)
        {
            return;
        }

        MapCell currentCell = from;
        while (currentCell != to)
        {

            currentCell = GetClosestCell(currentCell, to);
            if (currentCell.IsAbyss)
            {
                _mapModel.WisdomCells.Add(new (currentCell.X, currentCell.Y));
                currentCell.SetStandart();
            }

                
        }
    }

    public void OnEvent(CanAction @event)
    {
        _canAction = true;

        _mapModel.Player.CanAction = true;
    }

    public void OnEvent(CanNotAction @event)
    {
        _canAction = false;

        _mapModel.Player.CanAction = false;
    }
}

