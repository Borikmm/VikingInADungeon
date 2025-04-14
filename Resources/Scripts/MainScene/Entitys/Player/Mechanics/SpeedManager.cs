
using System;
using System.Text.RegularExpressions;
using UnityEngine;

public class SpeedManager
{
    /// <summary>
    /// Скорость игрока. 
    /// </summary>
    private int _speed = 0;

    public int Speed => _speed;


    private int _maxSpeed = 5;
    /// <summary>
    /// Сколько осталось до двойного хода
    /// </summary>
    private int moveSkipRemain;

    /// <summary>
    /// Сколько осталось до двойного хода
    /// </summary>
    private int moveSkipRemainMax = 5;


    private int ostatok = 0;



    private int colDoubleMove = -1;


    /// <summary>
    /// Сколько надо ходов сделать для двойного
    /// </summary>
    public static int ColIterForDouble;


    public void Init(int speed)
    {
        _speed = speed;
        moveSkipRemain = moveSkipRemainMax;
    }

    public bool CheckDoubleMove()
    {
        if (MSManager.MapHollow)
        {
            return false;
        }



        if (colDoubleMove > 0)
        {
            colDoubleMove -= 1;

            if (colDoubleMove == 0)
            {
                colDoubleMove = -1;
                return false;
            }

            return true;
        }

        moveSkipRemain -= _speed + ostatok;
        // 5 - 5 = 0 Тут надо добавить один двойной ход
        // 5 - 10 = -5 Тут надо добавить два двойных хода
        // 5 - 7 = -2 Тут надо добавить один двойной ход и к остатку дать 2
        // 2 - 6 = -4 Тут надо добавить один двойной ход и к остатку дать 4
        // 1 - 6 = -5 Тут надо добавить два двойных хода
        // 1 - 7 = -6 Тут надо добавить два двойных хода и к остатку дать 1
        if (moveSkipRemain <= 0)
        {
            colDoubleMove = 1 + Math.Abs(moveSkipRemain / 5);
            ostatok = Math.Abs(moveSkipRemain % 5);
            moveSkipRemain = moveSkipRemainMax;
            return true;
        }

        return false;
        
    }


    public void AddSpeed(int speed)
    {
        if (_speed + speed <= _maxSpeed)
        {
            _speed += speed;
        }

        if (_speed != 0)
            ColIterForDouble = moveSkipRemainMax / _speed;
    }

    public void SubSpeed(int speed)
    {
        if (_speed - speed <= 0)
        {
            _speed += speed;
        }

        if (_speed != 0)
            ColIterForDouble = moveSkipRemainMax / _speed;
    }
}

