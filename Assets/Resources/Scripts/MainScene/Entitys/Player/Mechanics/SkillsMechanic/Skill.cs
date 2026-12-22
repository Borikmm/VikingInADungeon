
using UnityEngine;
using UnityEngine.UI;


public abstract class Skill : MonoBehaviour, IEventReceiver<NextIterAlways>
{

    public SkillsMap TypeSkill;
    [SerializeField] protected Image _filledImage;


    [HideInInspector] public int Duration;
    private int _durationRemaining;



    protected int _reload_time;
    private int _reload_time_remaining;


    public bool CanUse = true;
    public bool UsingNow = false;


    private bool _isInit = false;


    public virtual void Init()
    {
        if (_isInit) return;
        InitSkill();
        ResetTimerRemaining();
        ResetDurationTimerRemaining();
        BootStrap.EventBus.Register(this);
        _isInit = true;
    }

    public virtual void OffSkill()
    {
        ResetTimerRemaining();
        ResetDurationTimerRemaining();
    }

    protected abstract void InitSkill();


    /// <summary>
    /// Что происходит когда скилл работает
    /// </summary>
    protected virtual void SkillAction()
    {
        
    }

    protected virtual void RunSkill()
    {
        CanUse = false;
        UsingNow = true;
    }

    protected virtual void StopSkill()
    {

    }

    /// <summary>
    /// Что происходит каждый цикл
    /// </summary>
    protected virtual void NextIter()
    {
        if (UsingNow)
        {
            SkillAction();
            ReloadDurationTimerRemaining();
            return;
        }
            

        if (!CanUse)
            ReloadTimerRemaining();
    }


    private void ReloadDurationTimerRemaining()
    {
        _durationRemaining--;




        if (_durationRemaining == 0)
        {
            UsingNow = false;
            ResetDurationTimerRemaining();
            StopSkill();

            // Включаем перезарядку и спрайт перезарядки
            _filledImage.enabled = true;
        }
    }


    private void ReloadTimerRemaining()
    {
        _reload_time_remaining--;

        _filledImage.fillAmount = (float)(_reload_time_remaining) / (float)(_reload_time);


        if (_reload_time_remaining == 0)
        {
            CanUse = true;
            ResetTimerRemaining();

            // Сбрасываем спрайт перезарядки
            _filledImage.fillAmount = 1f;
            _filledImage.enabled = false;
        }
    }

    private void ResetTimerRemaining()
    {
        _reload_time_remaining = _reload_time;
    }

    private void ResetDurationTimerRemaining()
    {
        _durationRemaining = Duration;
    }

    public void OnEvent(NextIterAlways @event)
    {
        NextIter();
    }
}
