using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Класс для работы с режимами игрока
/// </summary>
public class PlayerVikingModsManager : PlayerModsManager
{
    private Map _map;
    private PlayerModel _model;

    public PlayerAttackMode PlayerAttackMode;
    private PlayerVikingRangeAttackMode PlayerVikingRangeAttackMode;
    private PlayerVikingMoveMode PlayerVikingMoveMode;


    public PlayerVikingModsManager(Map map, PlayerViking player, PlayerModel model, VikingUIManager man, GameObject axe)
    {
        PlayerVikingMoveMode = new(map, player, model);
        PlayerAttackMode = new(map, player, model);
        PlayerVikingRangeAttackMode = new(map, player, model, man, axe);
        _map = map;
        _model = model;
    }

    public override void ChangeMode(PlayerMods mode)
    {
        _map.Presenter.ClearPlayerMove();
        switch (mode)
        {
            case PlayerMods.Idle:
                break;
            case PlayerMods.Move:
                PlayerModeNow = PlayerVikingMoveMode;
                break;
            case PlayerMods.SwordAttack:
                PlayerModeNow = PlayerAttackMode;
                break;
            case PlayerMods.RangeAttack:

                if (_model.IsHaveWeapon)
                    PlayerModeNow = PlayerVikingRangeAttackMode;
                break;
            case PlayerMods.SpartaAttack:
                break;
        }
        PlayerModeNow?.ModeSeeCells();
    }

    public override void RedrawModeAction()
    {
        if (PlayerModeNow != null)
        {
            _map.Presenter.ClearPlayerMove();
            PlayerModeNow.ModeSeeCells();
        }
    }

    public override async UniTask ModeNowAction(MapCell cell)
    {
        await PlayerModeNow.ModeAction(cell);
    }

}

