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
    public bool ReadingStory { get; set; }
    internal EnemyRoutes EnemyRoutes { get; set; }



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
        // A free step can break a wind-up before the next enemy turn.
        foreach (var actor in _mapModel.EntitysOnMap)
        {
            if (actor is Brute brute)
            {
                brute.CancelIfOutOfReach(pos);
            }
        }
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
        if (to.HasAlly && what == _mapModel.Player.gameObject)
        {
            to.Helper.SwapWithHero(from);
        }
        ReserveMove(from, to, what);
        FinishMove(to, what);
    }

    internal void FinishMove(MapCell to, GameObject what)
    {
        to.Attach(what);

        var entity = what.GetComponent<BaseEntity>();
        if (entity != null)
        {
            // меняем текущую клетку у обьекта, который передвигается
            entity.ThisMapSell = to;
            entity.Move(to);
            if (entity is Enemy enemy) _map.Deep?.Entered(enemy);
        }

    }

    // Transfer occupancy once. Finishing an animation must never clear a follower's reservation.
    internal void ReserveMove(MapCell from, MapCell to, GameObject what)
    {
        _map.Events?.Leaving(from);
        _map.Events?.Entered(to);
        to.SetObjectOnCellBaforeAnim(what);
        to.ContainsObjects.Add(what);
        from.RemoveObjectInside(what);


        if (from.ContainsObjects.Count == 0 && !from.HasAlly)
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
        if ((AchievementsManager.Instance && AchievementsManager.Instance.IsRevealing) ||
            ReadingStory || !_canAction || _mapModel.Player == null || !_mapModel.Player.CanAction || _mapModel.Player.IsBusy ||
            !_mapModel.Grid.Contains((x, y)))
        {
            return;
        }

        var cell = _mapModel.MapCells[y][x];
        if (cell.HasAlly && cell.Helper.CanSwap && cell.Helper.IsAlife)
        {
            bool swap = _mapModel.Player.ModeNow is PlayerVikingMoveMode or PlayerArcherMoveMode &&
                _map.Events?.Aiming != true && !SeeEnemysMove && cell.CanHeroEnter && GreenCells.Contains(cell) &&
                Allies.Distance(_mapModel.Player.ThisMapSell, cell) == 1;
            if (!swap)
            {
                Allies.Inspect(_map, cell.Helper);
                return;
            }
        }
        if (cell.EntityInside == _mapModel.Player && BattleSkills.CancelStep(_mapModel.Player))
        {
            return;
        }
        if (_map.Events?.Click(cell) == true)
        {
            return;
        }
        if (_mapModel.Player.IsTutor && MSManager.MapHollow && _mapModel.StairPosition == (x, y) &&
            !GreenCells.Contains(cell))
        {
            // Leave the walkable steps lit when the player tries the distant exit.
            return;
        }
        if (!_mapModel.Player.IsTutor && MSManager.MapHollow &&
            cell.GiveInteractAllObjectsInside().OfType<Stair>().FirstOrDefault() is Stair exit)
        {
            ClearPlayerMove();
            BootStrap.EventBus.Raise(new CanNotAction());
            try
            {
                exit.Interact();
            }
            finally
            {
                // There is no movement action to consume the stair's turn suppression.
                MainGameLoopMechanic.CanIter = true;
            }
            return;
        }

        if (!SeeEnemysMove && (!cell.IsBlocked || _map.Events?.CanStrikeFixture(cell) == true) && GreenCells.Contains(cell))
        {
            _canAction = false;
            _mapModel.Player.CanAction = false;
            await _mapModel.Player.ActionFromMode(cell);
            return;
        }

        ClearPlayerMove();
        if (cell.EntityInside == _mapModel.Player)
        {
            BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
        }
        else if (cell.EntityInside is IShowRangeAttack ranged && cell.EntityInside.IsAlife)
        {
            ranged.ShowAttackRange();
        }
    }

    public void RecolorToGreenCell(MapCell cell)
    {
        if (cell == null || (cell.IsBlocked && _map.Events?.CanStrikeFixture(cell) != true) || GreenCells.Contains(cell))
        {
            return;
        }

        // A ranged threat is a preview only. A warned boss tile can still be selected.
        var tint = SeeEnemysMove ? new Color(1f, 0.53f, 0.1f) : _cellMoveColor;
        bool targetCrate = cell.HasCrate && _mapModel.Player.ModeNow is PlayerAttackMode or PlayerVikingRangeAttackMode;
        bool danger = cell.ColorNow == Color.red || cell.ColorNow == ChainHound.SplashTint;
        cell.SetTint(danger ? cell.ColorNow : tint, targetCrate || cell.Fixture, danger && !SeeEnemysMove);
        GreenCells.Add(cell);
    }

    public void RecolorToAnyColorCell(MapCell cell, Color color)
    {
        if (cell == null || cell.IsBlocked)
        {
            return;
        }
        cell.ColorNow = color;
        cell.SetTint(color);
    }

    public void SetEntityOnRandomCell(BaseEntity entity)
    {
        var pos = _mapModel.Grid.ChooseSpawn(_mapModel.WisdomCells, _mapModel.PlayerPosition,
            _mapModel.StairPosition, entity is Archer || entity is Mag, _mapModel.EntitysOnMap.Count == 0);
        if (pos.HasValue)
        {
            SetEntityOnCell(pos.Value.x, pos.Value.y, entity.gameObject);
        }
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
        var options = new List<int>();
        for (int x = 1; x < _mapModel.X; x += 2)
        {
            if (_mapModel.WisdomCells.Contains((x, _mapModel.Y - 1)))
            {
                options.Add(x);
            }
        }
        return options;
    }

    private MapCell Step(ref int cellId, HexDirection direction)
    {
        if (!_mapModel.NumberDictMapCells.TryGetValue(cellId, out var from))
        {
            return null;
        }

        var next = FlatHexGrid.Step((from.X, from.Y), direction);
        if (!_mapModel.Grid.Contains(next))
        {
            return null;
        }

        var cell = _mapModel.MapCells[next.y][next.x];
        cellId = cell.Number;
        return cell;
    }

    public MapCell GetLeftUpDiagonal(int cellId) => GetLeftUpDiagonal(ref cellId);
    public MapCell GetLeftUpDiagonal(ref int cellId) => Step(ref cellId, HexDirection.LeftUp);

    public MapCell GetRightUpDiagonal(int cellId) => GetRightUpDiagonal(ref cellId);
    public MapCell GetRightUpDiagonal(ref int cellId) => Step(ref cellId, HexDirection.RightUp);

    public MapCell GetLeftDownDiagonal(int cellId) => GetLeftDownDiagonal(ref cellId);
    public MapCell GetLeftDownDiagonal(ref int cellId) => Step(ref cellId, HexDirection.LeftDown);

    public MapCell GetRightDownDiagonal(int cellId) => GetRightDownDiagonal(ref cellId);
    public MapCell GetRightDownDiagonal(ref int cellId) => Step(ref cellId, HexDirection.RightDown);

    public MapCell GetUpLineCell(int cellId) => GetUpLineCell(ref cellId);
    public MapCell GetUpLineCell(ref int cellId) => Step(ref cellId, HexDirection.Up);

    public MapCell GetDownLineCell(int cellId) => GetDownLineCell(ref cellId);
    public MapCell GetDownLineCell(ref int cellId) => Step(ref cellId, HexDirection.Down);

    public List<MapCell> GetDiagonals(int cellId)
    {
        return new[]
        {
            GetLeftUpDiagonal(cellId),
            GetRightUpDiagonal(cellId),
            GetLeftDownDiagonal(cellId),
            GetRightDownDiagonal(cellId)
        }.Where(cell => cell != null).ToList();
    }

    public MapCell GetLeftDoubleCell(int cellId) => GetHorizontalCell(cellId, -2);
    public MapCell GetRightDoubleCell(int cellId) => GetHorizontalCell(cellId, 2);

    private MapCell GetHorizontalCell(int cellId, int offset)
    {
        if (!_mapModel.NumberDictMapCells.TryGetValue(cellId, out var cell) ||
            !_mapModel.Grid.Contains((cell.X + offset, cell.Y)))
        {
            return null;
        }

        return _mapModel.MapCells[cell.Y][cell.X + offset];
    }

    public IEnumerable<MapCell> GetNeighbors(MapCell from)
    {
        for (var direction = HexDirection.Up; direction <= HexDirection.RightDown; direction++)
        {
            var pos = FlatHexGrid.Step((from.X, from.Y), direction);
            if (_mapModel.Grid.Contains(pos))
            {
                yield return _mapModel.MapCells[pos.y][pos.x];
            }
        }
    }

    internal MapCell NextStepToward(MapCell from, MapCell to)
    {
        return FindOpenStep(from, to, null);
    }

    internal MapCell FindOpenStep(MapCell from, MapCell to, HashSet<MapCell> avoid)
    {
        bool CanEnter((int x, int y) position)
        {
            var cell = _mapModel.MapCells[position.y][position.x];
            if (cell == to)
            {
                return !cell.IsBlocked;
            }
            if (avoid != null && avoid.Contains(cell))
            {
                return false;
            }
            return from.EntityInside is Player ? cell.CanHeroEnter : cell.CanEnemyEnter;
        }

        var step = _mapModel.Grid.FirstStep((from.X, from.Y), (to.X, to.Y), CanEnter);
        if (!step.HasValue)
        {
            return null;
        }
        var result = _mapModel.MapCells[step.Value.y][step.Value.x];
        return result.EntityInside != null && result.EntityInside.IsAlife ? null : result;
    }

    // Compatibility for explicitly carving a direct path. Normal generation never needs it.
    public void FindWayTo(MapCell from, MapCell to)
    {
        if (from == null || to == null)
        {
            return;
        }

        var current = from;
        while (current != null)
        {
            if (current.IsAbyss)
            {
                current.SetStandart();
                _mapModel.WisdomCells.Add((current.X, current.Y));
            }
            var step = _mapModel.Grid.FirstStep((current.X, current.Y), (to.X, to.Y), _ => true);
            current = step.HasValue ? _mapModel.MapCells[step.Value.y][step.Value.x] : null;
        }
    }

    public void OnEvent(CanAction @event)
    {
        _canAction = true;

        if (_mapModel.Player != null)
        {
            _mapModel.Player.CanAction = true;
        }
    }

    public void OnEvent(CanNotAction @event)
    {
        FieldEvents.CancelAim(_map);
        _canAction = false;
        if (_mapModel.Player != null)
        {
            _mapModel.Player.CanAction = false;
        }
    }
}
