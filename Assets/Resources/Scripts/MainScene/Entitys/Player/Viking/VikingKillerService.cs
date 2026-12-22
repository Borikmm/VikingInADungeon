public class KillTimer
{
    private int _colNow = 0;
    private int _targetCol;

    private bool _isActive = false;

    /// <summary>
    /// Вспомогательная переменная, чтобы учитывать ее в других скриптах. Обозначает то, что таймер сбросился, 
    /// а значит действие должно произойти
    /// </summary>
    public bool IsAction = false;

    public void ResetAction()
    {
        IsAction = false;
    }


    public KillTimer(int reloadTime)
    {
        _targetCol = reloadTime;
    }

    public void SetActive()
    {
        _isActive = true;
    }

    public void Dissble()
    {
        _isActive = false;
    }

    public bool Action()
    {
        if (!_isActive) return false;
        
        _colNow++;

        if (_colNow >= _targetCol)
        {
            _colNow = 0;
            IsAction = true;
            return true;
        }

        return false;
    }

}

public class VikingKillerService : IEventReceiver<EnemyDead>
{

    private PlayerViking _player;

    // 
    public KillTimer KillTimerXP;
    public KillTimer KillTimerSpeed;
    public KillTimer KillTimerDamage;


    public VikingKillerService(PlayerViking player)
    {
        _player = player;
        InitTimers();


        BootStrap.EventBus.Register(this);
    }

    private void InitTimers()
    {
        KillTimerXP = new KillTimer(2);
        KillTimerSpeed = new KillTimer(5);
        KillTimerDamage = new KillTimer(10);
    }


    public void Dis()
    {
        KillTimerXP.Dissble();
        KillTimerSpeed.Dissble();
        KillTimerDamage.Dissble();
    }

    private void Kill()
    {
        
        var res = KillTimerXP.Action();
        if (res)
        {
            _player.Heal(1);
            KillTimerXP.ResetAction();
        }

        KillTimerSpeed.Action();


        var res2 = KillTimerDamage.Action();
        if (res2)
        {
            _player.AddDamage(10);
            KillTimerXP.ResetAction();
        }



        // Говорим игроку что он кого то убил
        _player.KillEnemy();

    }

    public void OnEvent(EnemyDead @event)
    {
        Kill();
    }
}

