using UnityEngine;

/// <summary>
/// Класс который говорит, что обьект наследник является целой последовательность. наград и прокачки
/// </summary>
public abstract class BaseLineReward : BaseReward
{
    [SerializeField] protected int _idReward;
    [SerializeField] protected string _idName;
    protected bool _canSuccess;
    protected bool _reload = false;

    /// <summary>
    /// Id награды, чтобы разрешать и запрещать их в будущем.
    /// </summary>
    public int IdReward => _idReward;
    public string IdName => _idName;
    public bool CanSuccess => _canSuccess;
    public bool Reload => _reload;


    public void Unsuccessable()
    {
        _canSuccess = false;
    }

    public void ReloadThisReward()
    {
        _reload = true;
    }

    public void UnReloadThisReward()
    {
        _reload = false;
    }
}

