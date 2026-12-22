using System.Collections.Generic;
using UnityEngine;


public class SimpleMapPresenter : MapPresenter, IEventReceiver<EnemyDead>, IEventReceiver<OnCellLeftClick>, IEventReceiver<OnCellRightClick>
{
    public SimpleMapPresenter(MapModel mapModel, Map map) : base(mapModel, map)
    {
        BootStrap.EventBus.Register(this as IEventReceiver<EnemyDead>);
        BootStrap.EventBus.Register(this as IEventReceiver<OnCellLeftClick>);
        BootStrap.EventBus.Register(this as IEventReceiver<OnCellRightClick>);
    }

    protected override void UnRegisterFromEvents()
    {
        BootStrap.EventBus.Unregister(this as IEventReceiver<EnemyDead>);
        BootStrap.EventBus.Unregister(this as IEventReceiver<OnCellLeftClick>);
        BootStrap.EventBus.Unregister(this as IEventReceiver<OnCellRightClick>);
    }

    public void OnEvent(EnemyDead @event)
    {
        if (_mapModel.EntitysOnMap.Contains(@event.Enemy))
            _mapModel.EntitysOnMap.Remove(@event.Enemy);
        else
        {
            Debug.Log("Попытка удалить обьект которого нет на карте!");
        }
        CheckEnemys();
    }

    // По хорошему эту проверку надо вынести вне Presenter. 
    /// <summary>
    /// Проверяем сколько врагов на карте и если их нет то спавним лестницу
    /// </summary>
    private void CheckEnemys()
    {
        if (_mapModel.EntitysOnMap.Count == 0)
        {
            // Вырубаем скорость
            EffectsManager.CanWinter = false;

            (int, int) pos = _mapModel.StairPosition;
            var objectS = GameObject.Instantiate(_mapModel.SpawnEntitys["Stair"].PrefubWithScript);
            SetEntityOnCell(pos.Item1, pos.Item2, objectS);

            MSManager.MapHollow = true;
        }
    }


    public void OnEvent(OnCellLeftClick @event)
    {
        OnCellClicked(@event.X, @event.Y);
    }

    public void OnEvent(OnCellRightClick @event)
    {
        ClearPlayerMove();
    }


}

