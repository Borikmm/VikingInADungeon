using System;

public partial class SpeedManager
{
    public const int MaxRank = 2;
    public int Speed { get; private set; }
    private int _speedRemaining;
    private int _agilityPeriod;
    private int _agilityRemaining;
    public int Remaining => _agilityRemaining == 0 ? _speedRemaining :
        _speedRemaining == 0 ? _agilityRemaining : Math.Min(_speedRemaining, _agilityRemaining);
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

    internal static int AgilityInterval(int rank) => rank <= 0 ? 0 :
        Math.Max(1, DataBook.Int("thrower.interval" + rank, 6 - rank));

    public void Init(int speed)
    {
        // RageBar can temporarily add 5 on top of a permanent reward.
        Speed = Math.Max(0, speed);
        StartFloor(0);
    }

    public void StartFloor(int agilityRank)
    {
        _agilityPeriod = AgilityInterval(agilityRank);
        ResetRemain();
    }

    public void ResetRemain()
    {
        _speedRemaining = Interval(Speed);
        _agilityRemaining = _agilityPeriod;
        ColMoveForNextDoubleMove = Remaining;
        BonusTurn = false;
    }

    public bool CheckDoubleMove()
    {
        // Only regular actions advance the counter. A bonus action cannot grant another bonus.
        if (BonusTurn)
        {
            BonusTurn = false;
            return false;
        }
        // Advance each learned talent on the same regular action. Coincident triggers
        // are still a double turn, so the next action never starts another chain.
        if (_speedRemaining > 0 && --_speedRemaining == 0)
        {
            _speedRemaining = Interval(Speed);
            BonusTurn = true;
        }
        if (_agilityRemaining > 0 && --_agilityRemaining == 0)
        {
            _agilityRemaining = _agilityPeriod;
            BonusTurn = true;
        }
        return BonusTurn;
    }

    public void AddSpeed(int speed)
    {
        Speed = Math.Max(0, Speed + speed);
        _speedRemaining = Interval(Speed);
        ColMoveForNextDoubleMove = Remaining;
    }

    public void SubSpeed(int speed)
    {
        AddSpeed(-speed);
    }
}
