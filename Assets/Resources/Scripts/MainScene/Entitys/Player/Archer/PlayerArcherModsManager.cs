using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Класс для работы с режимами игрока
/// </summary>
public class PlayerArcherModsManager : PlayerModsManager
{
    private Map _map;
    private PlayerModel _model;

    public PlayerAttackMode PlayerAttackMode;
    private PlayeArcherRangeAttackMode PlayerRangeAttackMode;
    private PlayerArcherMoveMode PlayerMoveMode;


    public PlayerArcherModsManager(Map map, PlayerArcher player, PlayerModel model, ArcherUIManager man, GameObject arrow, float arrowSpeed)
    {
        PlayerMoveMode = new(map, player, model);
        PlayerAttackMode = new(map, player, model);
        PlayerRangeAttackMode = new(map, player, model, man, arrow, arrowSpeed);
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
                PlayerModeNow = PlayerMoveMode;
                break;
            case PlayerMods.SwordAttack:
                if (!AchievementsManager.Instance.CheckAchievement("ArcherKnife"))
                {
                    return;
                }
                PlayerModeNow = PlayerAttackMode;
                break;
            case PlayerMods.RangeAttack:

                if (_model.IsHaveWeapon && _map.Model.Player.Build.CanShoot)
                    PlayerModeNow = PlayerRangeAttackMode;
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

