using System.Collections.Generic;
using UnityEngine;
public enum TypeMap
{
    Flat,
    Point
}
public struct LevelSettings
{
    public int X;
    public int Y;
    public TypeMap TypeMap;

    public LevelSettings(int x, int y, TypeMap typeMap)
    {
        X = x;
        Y = y;
        TypeMap = typeMap;
    }
}

public class Map : MonoBehaviour
{

    [SerializeField] private GameObject _playerPrefubViking;
    [SerializeField] private GameObject _playerPrefubArcher;


    [SerializeField] private int _x;
    [SerializeField] private int _y;


    public int X => _x;
    public int Y => _y;
    public int Size => _y * _x;
    internal bool IsExit(MapCell cell) => _model.StairPosition == (cell.X, cell.Y);


    [SerializeField] private float _mag1 = 0.5f;
    [SerializeField] private int _mag2 = 2;

    [SerializeField] private float _cellDist;
    [SerializeField] private float _cellSize;

    private HexagonFlatMapView _view1;
    private HexagonPointMapView _view2;
    private MapView _currentMap;
    private MapModel _model;
    private MapPresenter _presenter;


    [SerializeField] private TypeMap typeMap;



    public List<BaseEntity> entitiesOnMap => _model.EntitysOnMap;
    public List<List<MapCell>> MapCells => _model.MapCells;

    public MapPresenter Presenter => _presenter;
    internal FieldEvents Events { get; set; }
    internal DeepBattle Deep { get; set; }


    public MapModel Model => _model;

    private EntitysManager _entitysManager;

    public EntitysManager EntitysManager => _entitysManager;


    public bool Skip = false;


    /// <summary>
    /// Получаем клетку в которой содержится игрок
    /// </summary>
    /// <returns></returns>
    public MapCell GetPlayerCell()
    {
        return _model.MapCells[_model.PlayerPosition.Item2][_model.PlayerPosition.Item1];
    }



    public (int, int) GetRandomWisdomPosition()
    {
        // Keep the intended exit free when placing the scroll.
        var candidates = _model.WisdomCells.FindAll(pos => pos != _model.StairPosition);
        return candidates[UnityEngine.Random.Range(0, candidates.Count)];
    }


    public void SpawnEntityFromOPrefub(string name, (int, int) pos)
    {
        if (_model.SpawnEntitys.ContainsKey(name))
        {
            var objectS = GameObject.Instantiate(_model.SpawnEntitys[name].PrefubWithScript);

            // Вот это бы убрать отдельно. Создать полиморфный метод где передается не имя а сам обьект
            if (name == "axe")
            {
                var axe = objectS.GetComponent<AxeThrow>();
                axe.Init(2);
            }

            Presenter.SetEntityOnCell(pos.Item1, pos.Item2, objectS);
        }
        else
        {
            Debug.LogWarning("Нету обьекта для спавна");
        }
    }


    /// <summary>
    /// Получаем массив определенной клетки
    /// </summary>
    public int[] GetMassWithNumberCell(int number)
    {
        try
        {
            return _model.AllMassCells[number / _model.Y];
        }
        catch
        {
            return null;
        }
    }


    /// <summary>
    /// Получаем определенный массив из списка массивов
    /// </summary>
    public int[] GetMassWithNumber(int number, int add=0)
    {
        try
        {
            return _model.AllMassCells[(number - 1) / _model.X + add];
        }
        catch
        {
            return null;
        }
    }

    public int GetIndexCellInMas(int[] mas, int number)
    {
        for (int i = 0; i < mas.Length; i++)
        {
            if (mas[i] == number)
            {
                return i;
            }
        }
        return -1;
    }


    public bool GetChetNumCell(int num_cell)
    {
        return _model.NumCellAndChet[num_cell];
    }


    public MapCell GetCellWithNumber(int number)
    {
        try
        {
            return _model.NumberDictMapCells[number];
        }
        catch
        {
            return null;
        }
    }

    public MapCell GetCellWithXY(int x, int y)
    {
        return _model.MapCells[y][x];
    }


    public void SetNewLevelSettings(LevelSettings settings)
    {
        _x = settings.X;
        _y = settings.Y;
        typeMap = settings.TypeMap;
    }


    public void SpawnEnemys(int colEnemys, EnemyType enemyType, int floor = 0)
    {
        for (int i = 0; i < colEnemys; i++)
        {
            bool isRanged = enemyType == EnemyType.archer || enemyType == EnemyType.mag;
            var pos = _model.Grid.ChooseSpawn(_model.WisdomCells, _model.PlayerPosition,
                _model.StairPosition, isRanged, _model.EntitysOnMap.Count == 0);
            if (!pos.HasValue)
            {
                Debug.LogWarning($"Нет безопасной свободной клетки для {enemyType}.");
                return;
            }

            var enemy = _entitysManager.CreateEnemy(enemyType);
            if (floor > 0)
            {
                enemy.AssignRank(enemyType, RunFloors.Rank(floor, enemyType, i));
                Allies.RollRare(this, enemy);
            }
            SpawnEnemyOnCell(enemy, pos.Value.x, pos.Value.y);

        }
    }


    public void SpawnEnemyOnCell(EnemyType enemyType, int x, int y)
    {
        SpawnEnemyOnCell(_entitysManager.CreateEnemy(enemyType), x, y);
    }

    public void SpawnEnemyOnCell(Enemy enemy, int x, int y)
    {
        enemy.Map = this;
        _presenter.SetEntityOnCell(x, y, enemy.gameObject);
        if (enemy.ThisMapSell != null)
        {
            _model.EntitysOnMap.Add(enemy);
        }
    }


    public void SpawnAbbys(int numberOfAbysses, int minAbyssSize, int maxAbyssSize)
    {
        _currentMap.GenerateAbysses(numberOfAbysses, minAbyssSize, maxAbyssSize);
    }

    public void SpawnLandscape(int floor)
    {
        var progress = AchievementsManager.Instance;
        var pits = new HashSet<(int, int)>();
        foreach (var cell in _model.NumberDictMapCells.Values)
        {
            if (cell.IsAbyss || cell.HasAlly)
            {
                pits.Add((cell.X, cell.Y));
            }
        }
        var plan = _model.Grid.PlanLandscape(_model.WisdomCells, pits, _model.PlayerPosition, _model.StairPosition,
            floor, progress.CheckAchievement("FirstBlood"), progress.CheckReward("Loot"), progress.CheckReward("Rocks"));
        foreach (var entry in plan)
        {
            var cell = GetCellWithXY(entry.Key.x, entry.Key.y);
            if (entry.Value == FloorObject.Rock)
            {
                _model.WisdomCells.Remove(entry.Key);
                cell.MakeRock();
                continue;
            }

            var pickup = new GameObject("Floor pickup").AddComponent<FloorPickup>();
            _presenter.SetEntityOnCell(cell.X, cell.Y, pickup.gameObject);
            pickup.Init(cell, _model.Player, entry.Value);
        }
        DungeonDecor.Place(this, floor);
    }

    public Player SpawnPlayer(int x, int y, PlayerClasses typePlayer)
    {
        if (!HeroRoster.Archer) typePlayer = PlayerClasses.viking;
        // Можно вынести это в objectPool
        var player = BootStrap.ObjectsPool.GetObject<Player>();

        // Переменная для того, чтобы в режиме большой ренджи атаки позиция игрока обновилась
        bool move = false;
        if (player == null)
        {
            switch (typePlayer)
            {
                case PlayerClasses.viking:
                    player = Instantiate(_playerPrefubViking);
                    break;
                case PlayerClasses.archer:
                    player = Instantiate(_playerPrefubArcher);
                    break;
            }



            var a = player.GetComponentInChildren<Player>();
            a.InitPlayer();
        }
        else
        {
            move = true;
        }

        _presenter.SetEntityOnCell(x, y, player);


        if (move)
        {
            player.GetComponentInChildren<Player>().Move(null);
        }

        _model.PlayerPosition = (x, y);

        var playerScript = player.GetComponentInChildren<Player>();

        _model.Player = playerScript;
        _model.Player.Map = this;

        return playerScript;
    }

    /// <summary>
    /// Перерисовка карты.
    /// </summary>
    public void RedrawMap()
    {
        Events = null;

        _presenter.ClearPlayerMove();
        // Удаляем клетки
        _model.ClearMap();

        RebuildComponents();
        Physics2D.SyncTransforms();

        // Определяем новую позицию лестницы
        _model.FindStairPosition(_presenter.GetPositionsStair());
    }


    /// <summary>
    /// Первая генерация
    /// </summary>
    public void StartGenerate()
    {
        GetComponents();
        InitMPV();
    }

    private void GetComponents()
    {
        // Разные типы карты
        _view1 = GetComponent<HexagonFlatMapView>();
        _view2 = GetComponent<HexagonPointMapView>();

        // Сервис который занимается спавном врагов
        _entitysManager = GetComponent<EntitysManager>();
    }


    private void RebuildComponents()
    {
        _currentMap.ReInit(_mag1, _mag2);
    }

    private void InitMPV()
    {
        _currentMap = typeMap == TypeMap.Flat ? _view1 : _view2;


        _model = new SimpleMapModel(_currentMap, _x, _y, _cellSize, _cellDist, EntitysHolder.BaseEntities);

        _presenter = new SimpleMapPresenter(_model, this);

        _currentMap.Init(_presenter, _model, _mag1, _mag2);

        // Определяем позицию лестницы
        _model.FindStairPosition(_presenter.GetPositionsStair());

    }

    /// <summary>
    /// API для перемещения из клетки в клетку
    /// </summary>
    /// <param name="from"></param>
    /// <param name="to"></param>
    public void MoveToCell(MapCell from, MapCell to, GameObject what)
    {
        _presenter.MoveFromCellToCell(from, to, what);
    }


    public void Skipcycle()
    {
        if (Skip || _model?.Player == null || !_model.Player.CanAction)
        {
            return;
        }
        Skip = true;

        // Тут мфы проверяем, не будет ли игрок пропускать этот ход как скорость
        if (_model.Player.CheckSkipCycle())
        {
            Skip = false;
        }
    }
    /// <summary>
    /// Проверяем, пустая клетка, или на клетке труп. Возвращает да если пустая или на ней труп
    /// </summary>
    /// <param name="cell"></param>
    /// <returns></returns>
    public static bool ThisCellCanAction(MapCell cell)
    {
        bool haveGrave = true;
        // или занятые клетки живыми
        if (cell.EntityInside is BaseEntity)
        {
            if (cell.EntityInside.IsAlife)
            {
                haveGrave = false;
            }
        }

        return !cell.IsBlocked && cell.Hollow && haveGrave;
    }

    public static bool ThisCellHaveLifeEntity(MapCell cell)
    {
        if (cell.IsBlocked) return false;
        if (!cell.Hollow)
        {
            if (cell.EntityInside != null)
            {
                if (cell.EntityInside.IsAlife)
                {
                    return true;
                }
            }
            return false;
        }
        else
        {
            return false;
        }
    }

    internal void SpawnBoss()
    {
        SpawnEnemyOnCell(EnemyType.Boss, _model.X / 2, _model.Y / 2);
    }
}
