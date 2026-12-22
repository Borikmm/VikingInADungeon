


public readonly struct TutorGiveAxe : IEvent
{

}

public readonly struct TutorEnemyClosest : IEvent
{

}

public readonly struct PlayerFullHeal : IEvent
{

}

public readonly struct CanAction : IEvent
{
}

public readonly struct CanNotAction : IEvent
{
}



public readonly struct PlayerChouseReward : IEvent
{
    public readonly BaseReward Reward;

    public PlayerChouseReward(BaseReward rew)
    {
        Reward = rew;
    }
}


public readonly struct GiveRewards : IEvent
{

}

public readonly struct NextIter : IEvent
{

}

/// <summary>
/// Это события я сделал для сброса Rage mode
/// </summary>
public readonly struct NextIterAlways : IEvent
{

}

public readonly struct GameOver : IEvent
{

}

public readonly struct NextLevel : IEvent
{
}


public readonly struct OnCellLeftClick : IEvent
{
    public readonly int X;
    public readonly int Y;

    public OnCellLeftClick(int x, int y)
    {
        X = x;
        Y = y;
    }
}

public readonly struct OnCellRightClick : IEvent
{
    public readonly int X;
    public readonly int Y;

    public OnCellRightClick(int x, int y)
    {
        X = x;
        Y = y;
    }
}

public readonly struct EnemyDead : IEvent
{

    public readonly Enemy Enemy;

    public EnemyDead(Enemy enemy)
    {
        Enemy = enemy; 
    }
}


public readonly struct ChangePlayerMode : IEvent
{

    public readonly PlayerMods Mode;

    public ChangePlayerMode(PlayerMods mode)
    {
        Mode = mode;
    }
}