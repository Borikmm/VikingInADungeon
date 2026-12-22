using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;


public class PlayerArcherMoveMode : PlayerMode
{

    public PlayerArcherMoveMode(Map map, PlayerArcher thisplayer, PlayerModel model) : base(map, thisplayer, model)
    {
    }

    public override void InfinityAction()
    {

    }

    public async override UniTask ModeAction(MapCell cell)
    {
        BootStrap.EventBus.Raise(new CanNotAction());


        _map.Presenter.ClearPlayerMove();

        // Ждём завершения движения
        await _thisPlayer.MovePlayerAsync(cell);

        _map.Presenter.MoveFromCellToCell(_thisPlayer.ThisMapSell, cell, _thisPlayer.gameObject);
        // После завершения движения выполняем код
        _map.Presenter.ChangePlayerPos((cell.X, cell.Y));

        List<IPlayerInteraction> inter = cell.GiveInteractAllObjectsInside();

        if (inter != null)
        {
            foreach (IPlayerInteraction interact in inter)
            {

                // Проверяем, что это за объект для взаимодействия
                cell.RemoveObjectInside(((MonoBehaviour)interact).gameObject);

                interact.Interact();

            }
        }

    }

    public override void ModeSeeCells()
    {
        foreach (var cell in _map.Presenter.GetNeighbors(_thisPlayer.ThisMapSell))
        {
            if (!cell.IsAbyss && (!cell.EntityInside || !cell.EntityInside.IsAlife))
            {
                _map.Presenter.RecolorToGreenCell(cell);
            }
        }
    }
}
