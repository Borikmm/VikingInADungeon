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
        if (_mapModel.EntitysOnMap.Remove(@event.Enemy))
        {
            // The death animation stays attached to the tile. Gameplay occupancy ends now.
            var cell = @event.Enemy.ThisMapSell;
            if (cell)
            {
                cell.RemoveObjectInside(@event.Enemy.gameObject);
                if (cell.Hollow && !cell.IsBlocked && !_mapModel.WisdomCells.Contains((cell.X, cell.Y)))
                {
                    _mapModel.WisdomCells.Add((cell.X, cell.Y));
                }
            }
            CheckEnemys();
            if (@event.Enemy.Map)
            {
                var battle = @event.Enemy.Map.Deep;
                if (MSManager.MapHollow) battle?.Finish();
                else battle?.Refresh();
            }
        }
    }

    // По хорошему эту проверку надо вынести вне Presenter.
    /// <summary>
    /// Проверяем сколько врагов на карте и если их нет то спавним лестницу
    /// </summary>
    internal void CheckEnemys()
    {
        if (_mapModel.EntitysOnMap.Count == 0)
        {
            // Вырубаем скорость
            EffectsManager.CanWinter = false;

            MSManager.MapHollow = true;
            if (Allies.ExitLocked || (!_mapModel.Player.IsTutor && Campaign.IsBoss(Campaign.CurrentFloor)))
            {
                return;
            }
            var exit = _mapModel.Grid.ChooseStair(_mapModel.WisdomCells, _mapModel.StairPosition);
            if (!exit.HasValue)
            {
                Debug.LogError("Не осталось свободной клетки для выхода.");
                return;
            }

            var pos = exit.Value;
            _mapModel.StairPosition = pos;
            var objectS = GameObject.Instantiate(_mapModel.SpawnEntitys["Stair"].PrefubWithScript);
            SetEntityOnCell(pos.Item1, pos.Item2, objectS);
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
