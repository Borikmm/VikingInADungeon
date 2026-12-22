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


    public void GenerateAbysses(int numberOfAbysses, int minAbyssSize, int maxAbyssSize)
    {
        var pits = _mapModel.Grid.GenerateAbysses(_mapModel.PlayerPosition, _mapModel.StairPosition,
            numberOfAbysses, minAbyssSize, maxAbyssSize);
        foreach (var pos in pits)
        {
            if (_mapModel.WisdomCells.Remove(pos))
            {
                _mapModel.MapCells[pos.y][pos.x].MakeAbyss();
            }
        }
    }
}
