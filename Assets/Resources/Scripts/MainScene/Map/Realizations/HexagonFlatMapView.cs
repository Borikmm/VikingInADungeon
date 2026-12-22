using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Hexagon Top class view
/// </summary>
public class HexagonFlatMapView : MapView
{

    protected override void SpawnMap(float firstMag, int twoMag)
    {
        float width, height;

        width = _mapModel.CellDist * 1.5f;
        height = Mathf.Sqrt(3) * _mapModel.CellDist;

        int num_cell = 1;



        _mapModel.InitMassCells(_mapModel.X, _mapModel.Y);



        bool is_chet = true;
        // Инициализируем вложенные списки
        for (int y = 0; y < _mapModel.Y; y++)
        {
            // Создаем новый список для строки
            List<MapCell> row = new List<MapCell>();
            for (int x = 0; x < _mapModel.X; x++, num_cell++)
            {
                // Смещение для нечетных строк/столбцов
                float xOffset = x * width;
                float yOffset = (y + firstMag * (x % ((float)twoMag))) * height;

                // Создаем клетку
                Vector3 position = new Vector3(xOffset, yOffset, 0) + transform.position;


                var cell = CreateCell(position, x, y, num_cell);



                // Добавляем элементы в строку

                var cellScript = cell.GetComponent<MapCell>();


                cellScript.Init(_startColor);

                row.Add(cellScript); // Можно заменить 0 на любое значение

                // Добавление номера клетки в список свободных клеток
                _mapModel.WisdomCells.Add((x, y));

                _mapModel.NumberDictMapCells.Add(num_cell, cellScript);

                _mapModel.NumCellAndChet.Add(num_cell, is_chet);

                is_chet = !is_chet;

                _mapModel.AllMassCells[y][x] = num_cell;

            }

            is_chet = !is_chet;

            // Добавляем строку в двухмерный список

            _mapModel.MapCells.Add(row);


            

        }
    }
}

