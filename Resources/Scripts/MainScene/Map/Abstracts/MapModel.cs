using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;


public abstract class MapModel
{
    /// <summary>
    /// Здесь хранятся все клетки
    /// </summary>
    public List<List<MapCell>> MapCells = new List<List<MapCell>>();


    /// <summary>
    /// Здесь хранятся все клетки по номерам
    /// </summary>
    public Dictionary<int, MapCell> NumberDictMapCells = new Dictionary<int, MapCell>();

    /// <summary>
    /// Здесь хранятся все массивы клеток 
    /// </summary>
    public List<int[]> AllMassCells;


    /// <summary>
    /// Здесь хранится четность клеток 
    /// </summary>
    public Dictionary<int, bool> NumCellAndChet = new();



    public (int, int) StairPosition;


    public void InitMassCells(int x, int y)
    {
        AllMassCells = new List<int[]>();


        for (int i = 0; i < y; i++)
        {
            AllMassCells.Add(new int[x]);
        }

    }

    public void FindStairPosition(List<int> positionCan)
    {
        if (positionCan.Count == 0)
        {
            Debug.Log("Негде заспавнить лестницу!");
            return;
        }

        StairPosition = (positionCan[UnityEngine.Random.Range(0, positionCan.Count)], Y - 1);
    }


    /// <summary>
    /// Список позиций свободных клеток в списке MapCells. Тут хранятся все ссылки на свободные клетки 
    /// </summary>
    public List<(int, int)> WisdomCells = new List<(int, int)>();


    /// <summary>
    /// Все сущности на поле, которые подвержены MainLoop
    /// </summary>
    public List<BaseEntity> EntitysOnMap = new List<BaseEntity>();


    /// <summary>
    /// Список окрашенных в зеленый клеток, их материалы
    /// </summary>
    public List<Material> MaterialsCellsMove = new List<Material>();

    /// <summary>
    /// Список окрашенных в зеленый клеток
    /// </summary>
    public List<MapCell> GreenCells = new List<MapCell>();


    public (int, int) PlayerPosition;

    public Player Player;


    protected int _x, _y;
    protected float _cellDist;
    protected float _cellSize;
    protected Dictionary<string, BaseEntityAsset> _spawnEntitys;

    public int X => _x;
    public int Y => _y;
    public float CellSize => _cellSize;
    public float CellDist => _cellDist;
    public Dictionary<string, BaseEntityAsset> SpawnEntitys => _spawnEntitys;


    protected MapView _mapView;

    public MapModel(MapView mapView, int x, int y, float cellSize, float cellDist, Dictionary<string, BaseEntityAsset> spawnEntitys)
    {
        _mapView = mapView;
        _cellDist = cellDist;

        _x = x;
        _y = y;
        _cellSize = cellSize;
        _spawnEntitys = spawnEntitys;
    }


    public void ClearMap()
    {

        foreach (var entity in EntitysOnMap)
        {
            BootStrap.ObjectsPool.SetObject(entity.gameObject);
        }

        if (Player != null)
        {
            BootStrap.ObjectsPool.SetObject(Player.gameObject);
        }



        foreach (var row in MapCells)
        {
            foreach (var mapCell in row)
            {
                UnityEngine.Object.Destroy(mapCell.gameObject);
            }
        }


        MapCells.Clear();
        WisdomCells.Clear();
        EntitysOnMap.Clear();
        MaterialsCellsMove.Clear();
        NumberDictMapCells.Clear();
        NumCellAndChet.Clear();
    }

}

