using Cysharp.Threading.Tasks;
using DG.Tweening;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;


public class PlayerVikingMoveMode : PlayerMode
{

    public PlayerVikingMoveMode(Map map, PlayerViking thisplayer, PlayerModel model) : base(map, thisplayer, model)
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
                if (interact is Stair stair && _thisPlayer.IsTutor)
                {
                    DOTween.KillAll();
                    BootStrap.GameInfoManager.ChangeProperty("newGame", false);
                    AchievementsManager.Instance.AddProgress("Training", 1);
                    BootStrap.LoadScene(1);
                    return;
                }

                // Проверяем, что это за объект для взаимодействия
                if (interact is AxeThrow axe)
                {
                    if (_thisPlayer.IsTutor)
                    {
                        BootStrap.EventBus.Raise(new TutorGiveAxe());
                    }

                    ((PlayerViking)_thisPlayer).SetAxe(axe);
                }

                cell.RemoveObjectInside(((MonoBehaviour)interact).gameObject);

                interact.Interact();

            }
        }
        BootStrap.EventBus.Raise(new CanAction());
    }

    public override void ModeSeeCells()
    {
        LayerMask layerMask = 1 << 6; // Слой, на котором находятся искомые объекты
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(_thisPlayer.transform.position, 1f, layerMask);
        foreach (Collider2D col in hitColliders)
        {
            var cell = col.GetComponent<MapCell>();


            if (cell == _thisPlayer.ThisMapSell) continue;

            if (cell.gameObject.layer == 7) continue;


            if (!cell.Hollow)
            {
                if (cell.EntityInside is BaseEntity && cell.EntityInside.IsAlife)
                {
                    continue;
                }

                // Это я сделал для коректного обносления после хода игрока и хода врага на зеленую клетку
                if (cell.EntityInside == null && cell.ContainsObjects.Count == 0)
                {
                    continue;
                }
            }

            // Проверяем живых мобов, чтобы на них нельзя было ходить

            _map.Presenter.RecolorToGreenCell(cell);
        }
    }
}

