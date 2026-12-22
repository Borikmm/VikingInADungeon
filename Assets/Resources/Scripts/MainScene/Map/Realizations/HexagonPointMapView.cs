using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;


public class HexagonPointMapView : MapView
{

    protected override void SpawnMap(float firstMag, int twoMag)
    {
        float width, height;


        width = Mathf.Sqrt(3) * _mapModel.CellDist;
        height = _mapModel.CellDist * 1.5f;
        int num_cell = 1;
        // Инициализируем вложенные списки
        for (int y = 0; y < _mapModel.Y; y++)
        {
            // Создаем новый список для строки
            List<MapCell> row = new List<MapCell>();
            for (int x = 0; x < _mapModel.X; x++)
            {
                // Смещение для нечетных строк/столбцов
                float xOffset = (x + firstMag * (y % twoMag)) * width;
                float yOffset = y * height;

                // Создаем клетку
                Vector3 position = new Vector3(xOffset, yOffset, 0) + transform.position;

                var cell = CreateCell(position, x, y, num_cell);

                // Добавляем элементы в строку
                row.Add(cell.GetComponent<MapCell>()); // Можно заменить 0 на любое значение


                // Добавление номера клетки в список свободных клеток
                _mapModel.WisdomCells.Add((x, y));
            }
            // Добавляем строку в двухмерный список
            _mapModel.MapCells.Add(row);
        }
    }
}

