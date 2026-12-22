
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RageBar : MonoBehaviour, IEventReceiver<NextIterAlways>
{

    [SerializeField] private int _maxColRage = 10;

    [SerializeField] private TMP_Text _rageText;

    public int RagePerKill = 1;

    private PlayerViking _playerViking;

    [SerializeField] private int _durationRage = 2;
    private int _durationRageRemaining;



    private bool _isLostRage = false;

    [SerializeField] private Slider _slider;

    public void Init(PlayerViking player)
    {
        _playerViking = player;

        ResetRageDuration();

        BootStrap.EventBus.Register(this as IEventReceiver<NextIterAlways>);
    }

    private void ResetRageDuration()
    {
        _durationRageRemaining = _durationRage;
    }

    public void AddRage()
    {
        if (_isLostRage) return;

        if (_slider.value + RagePerKill >= _maxColRage)
        {
            _slider.value = _maxColRage;
            RAGE();
            return;
        }

        _slider.value += RagePerKill;
    }


    private void RAGE()
    {
        _playerViking.AddSpeed(5);
        _playerViking.AddDamage(20);
        _playerViking.AddAttackRange(1);


        _isLostRage = true;

        _rageText.enabled = true;
    }

    private void UnRAGE()
    {
        _playerViking.AddSpeed(-5);
        _playerViking.AddDamage(-20);
        _playerViking.AddAttackRange(-1);

        _isLostRage = false;

        ResetRageDuration();

        _rageText.enabled = false;
    }

    public void OnEvent(NextIterAlways @event)
    {
        if (_isLostRage)
        {
            _durationRageRemaining--;


            _slider.value = (int)((_durationRageRemaining * _maxColRage) / _durationRage);


            if (_durationRageRemaining == 0)
            {
                UnRAGE();
            }
        }
    }
}

