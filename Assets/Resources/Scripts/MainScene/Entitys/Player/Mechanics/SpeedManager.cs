using System;

public class SpeedManager
{
    public const int MaxRank = 2;
    public int Speed { get; private set; }
    public int Remaining { get; private set; }
    public bool BonusTurn { get; private set; }
    public static int ColMoveForNextDoubleMove { get; private set; }

    public static int Interval(int speed)
    {
        if (speed <= 0)
        {
            return 0;
        }
        if (speed == 1)
        {
            return Math.Max(1, DataBook.Int("speed.interval", 4)); // Период двойного хода I
        }
        int interval = DataBook.Int("speed.interval2", 3); // Период двойного хода II
        return Math.Max(1, interval + MaxRank - speed);
    }

    public void Init(int speed)
    {
        // RageBar can temporarily add 5 on top of a permanent reward.
        Speed = Math.Max(0, speed);
        ColMoveForNextDoubleMove = Interval(Speed);
        ResetRemain();
    }

    public void ResetRemain()
    {
        Remaining = Interval(Speed);
        BonusTurn = false;
    }

    public bool CheckDoubleMove()
    {
        // Only regular actions advance the counter. A bonus action cannot grant another bonus.
        if (Speed == 0 || BonusTurn)
        {
            BonusTurn = false;
            return false;
        }
        if (--Remaining > 0)
        {
            return false;
        }
        Remaining = Interval(Speed);
        BonusTurn = true;
        return true;
    }

    public void AddSpeed(int speed)
    {
        Init(Speed + speed);
    }

    public void SubSpeed(int speed)
    {
        AddSpeed(-speed);
    }
}
