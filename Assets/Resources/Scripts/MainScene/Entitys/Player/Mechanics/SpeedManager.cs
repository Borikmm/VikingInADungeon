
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


    private int _colMoveRemain;

    /// <summary>
    /// Сколько осталось до двойного хода
    /// </summary>
    private int moveSkipRemainMax = 5;


    public static int ColMoveForNextDoubleMove;

    public void Init(int speed)
    {
        _speed = speed;
        ResetRemain();

        ColMoveForNextDoubleMove = moveSkipRemainMax - _speed;
    }

    public void ResetRemain()
    {
        _colMoveRemain = 0;

    }

    public bool CheckDoubleMove()
    {
        // Проверяем не пустали ли карта, или скорость равна 0, тогда ничего не делаем
        if (MSManager.MapHollow || _speed == 0)
        {
            return false;
        }

        if (_colMoveRemain >= moveSkipRemainMax - _speed)
        {
            ResetRemain();
            return true;
        }

        _colMoveRemain += 1;

        return false;

    }


    public void AddSpeed(int speed)
    {
        if (_speed + speed <= _maxSpeed)
        {
            _speed += speed;
        }

        ColMoveForNextDoubleMove = moveSkipRemainMax - _speed;
    }

    public void SubSpeed(int speed)
    {
        if (_speed - speed <= 0)
        {
            _speed += speed;
        }

        ColMoveForNextDoubleMove = moveSkipRemainMax - _speed;
    }
}

