using System.Collections.Generic;
using UnityEngine;


public abstract class MapView : MonoBehaviour
{
    [SerializeField] protected GameObject _cellPrefub;

    protected Color _startColor;


    protected MapPresenter _mapPresenter;
    protected MapModel _mapModel;

    public void Init(MapPresenter mapPresenter, MapModel mapModel, float firstMag, int twoMag)
    {
        _startColor = _cellPrefub.GetComponent<SpriteRenderer>().sharedMaterial.GetColor("_Tint");

        _mapPresenter = mapPresenter;
        _mapModel = mapModel;

        
        SpawnMap(firstMag, twoMag);
    }

    public void ReInit(float firstMag, int twoMag)
    {
        SpawnMap(firstMag, twoMag);
    }

    protected abstract void SpawnMap(float firstMag, int twoMag);

    protected GameObject CreateCell(Vector3 position, int x, int y, int numCell)
    {

        var cell = Instantiate(_cellPrefub, position, Quaternion.identity);
        cell.transform.SetParent(transform);
        // Опционально: задаем имя клетки для удобства
        cell.name = $"HexCell_{x}_{y}_Num{numCell}";
        cell.transform.localScale = cell.transform.localScale * _mapModel.CellSize;


        var script = cell.GetComponent<MapCell>();

        script.Number = numCell;
        script.X = x;
        script.Y = y;

        return cell;
    }


    // Очистка текущих пропастей
    void ClearAbysses()
    {
        foreach (var row in _mapModel.MapCells)
        {
            foreach (var cell in row)
            {
                if (cell.IsAbyss)
                {
                    cell.SetStandart();
                }
            }
        }
    }

    // Генерация пропастей
    public void GenerateAbysses(int numberOfAbysses, int minAbyssSize, int maxAbyssSize)
    {
        if (numberOfAbysses == 0) return;



        for (int i = 0; i < numberOfAbysses; i++)
        {
            // Случайная точка старта пропасти
            (int, int) pos = _mapModel.WisdomCells[UnityEngine.Random.Range(0, _mapModel.WisdomCells.Count)];

            _mapModel.WisdomCells.Remove(pos);

            // Генерация случайного размера пропасти
            int abyssSize = UnityEngine.Random.Range(minAbyssSize, maxAbyssSize);

            // Список для хранения клеток пропасти
            HashSet<MapCell> newAbyss = new HashSet<MapCell>();

            // Расширение пропасти
            ExpandAbyss(pos.Item1, pos.Item2, abyssSize, newAbyss);

        }

        
        // Проверяем, можно ли добраться до игрока
        var stairPos = _mapModel.StairPosition;
        var stairCell = _mapModel.MapCells[stairPos.Item2][stairPos.Item1];

        _mapPresenter.FindWayTo(stairCell, _mapModel.Player.ThisMapSell);

    }

    // Расширение пропасти из начальной точки
    void ExpandAbyss(int startX, int startY, int size, HashSet<MapCell> abyssCells)
    {
        Queue<MapCell> queue = new Queue<MapCell>();

        // Добавляем начальную клетку
        var startCell = _mapModel.MapCells[startY][startX];
        queue.Enqueue(startCell);
        abyssCells.Add(startCell);

        // Направления для расширения (шестиугольная сетка)
        (int dx, int dy)[] directions = new (int, int)[]
        {
            (-1, 0), (+1, 0),  // Соседи слева и справа
            (0, -1), (0, +1),  // Верхний и нижний
            (-1, -1), (+1, +1) // Диагональные соседи
        };

        // Расширяем пропасть по соседним клеткам
        while (queue.Count > 0 && abyssCells.Count < size)
        {
            var currentCell = queue.Dequeue();

            foreach (var (dx, dy) in directions)
            {
                int nx = currentCell.X + dx;
                int ny = currentCell.Y + dy;

                if (IsInsideBounds(nx, ny) && !abyssCells.Contains(_mapModel.MapCells[ny][nx]) && _mapModel.MapCells[ny][nx].Hollow)
                {
                    var neighborCell = _mapModel.MapCells[ny][nx];

                    // Случайное добавление клетки в пропасть
                    if (UnityEngine.Random.value > 0.7f) // 30% шанс добавить клетку
                    {
                        abyssCells.Add(neighborCell);

                        _mapModel.WisdomCells.Remove((nx, ny));

                        queue.Enqueue(neighborCell);
                    }
                }

                if (abyssCells.Count >= size)
                {
                    break;
                }
            }
        }


        // Помечаем клетки как пропасть
        foreach (var cell in abyssCells)
        {
            cell.MakeAbyss();
        }
    }

    // Проверка на границы карты
    bool IsInsideBounds(int x, int y)
    {
        return y >= 0 && y < _mapModel.MapCells.Count && x >= 0 && x < _mapModel.MapCells[y].Count;
    }

}

