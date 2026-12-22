
using System;
using UnityEngine;
using UnityEngine.UI;


/// Моржно написать универсальный класс для управления заполнением различных обьектов
public class EffectReload : MonoBehaviour,  IEventReceiver<NextIter>
{
    private int _startReload;
    private int _reloadRemain;

    public string Name;

    private bool _isOn = false;

    [SerializeField] protected Image _filledImage;


    private bool _isInit = false;

    public void Init(int startReload)
    {
        _startReload = startReload + 1;
        ResetRemaining();

        if (_isInit ) return;
        BootStrap.EventBus.Register(this);
        _isInit = true;
    }


    public void OnReload()
    {
        _isOn = true;
    }

    public void ChangeReloadTimer(int num)
    {
        _startReload = num;
    }


    private void ResetRemaining()
    {
        _reloadRemain = _startReload;
    }

    /// <summary>
    /// Что происходит каждый цикл
    /// </summary>
    private void NextIter()
    {
        if (_isOn)
            Reload();
    }

    private void Reload()
    {
        _reloadRemain--;
        _filledImage.fillAmount = (float)(_reloadRemain) / (float)(_startReload);
        if (_reloadRemain == 1f)
        {
            ResetRemaining();
            // Сбрасываем спрайт перезарядки
            _filledImage.fillAmount = 0f;
        }
    }

    public void OnEvent(NextIter @event)
    {
        if (!MSManager.MapHollow)
        {
            NextIter();
        }
        else
        {
            _filledImage.fillAmount = 1;
            ResetRemaining();
        }    
    }
}

