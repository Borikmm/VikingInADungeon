using Cysharp.Threading.Tasks;
using UnityEngine;

public class PlayerVikingRangeAttackMode : PlayerMode
{
    private VikingUIManager _manager;
    private GameObject _axe;





    public PlayerVikingRangeAttackMode(Map map, Player thisplayer, PlayerModel model, VikingUIManager manager, GameObject axe) : base(map, thisplayer, model)
    {
        _manager = manager;
        _axe = axe;


    }



    public override void InfinityAction()
    {
    }

    public override async UniTask ModeAction(MapCell cell)
    {
        var target = cell.EntityInside as Enemy;
        bool chain = cell == _map.Events?.Chain;
        bool crate = cell.HasCrate;
        if (!_model.IsHaveWeapon || (!chain && !crate && (!target || !target.IsAlife)))
        {
            return;
        }

        _map.Presenter.ClearPlayerMove();
        await _manager.DropAxe(cell.transform.position);
        if (!_thisPlayer || !cell)
        {
            return;
        }

        _model.ResetWeapon();
        cell.SetObjectInside(_axe);
        MSManager.PlayerAxe = _axe.GetComponent<AxeThrow>();
        if (chain)
        {
            await _map.Events.CutAsync();
        }
        else if (crate)
        {
            // The axe and loot have separate interactions. Waiting recalls only the axe.
            cell.Pickup.BreakCrate();
            _axe.transform.position += new Vector3(.26f, -.06f);
            _axe.transform.rotation = Quaternion.Euler(0, 0, -21);
            await BattleSkills.ThrownCrate(_thisPlayer, cell);
        }
        else
        {
            int damage = _thisPlayer.Build.Throw(_thisPlayer.ThrowPower);
            BootStrap.MusicManager.PlaySound("Punch", .65f);
            if (await BattleSkills.Attack(_thisPlayer, target, damage, thrown: true))
            {
                AchievementsManager.Instance.AddProgress("Kill10Range", 1);
            }
        }
        BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
    }

    public override void ModeSeeCells()
    {
        if (!_model.IsHaveWeapon)
        {
            return;
        }

        var from = _thisPlayer.ThisMapSell;
        int range = _thisPlayer.Build.Path == HeroPath.Thrower ? 3 : 2;
        foreach (var row in _map.MapCells)
        {
            foreach (var cell in row)
            {
                if ((cell.HasCrate || cell == _map.Events?.Chain || (cell.EntityInside is Enemy enemy && enemy.IsAlife)) &&
                    FlatHexGrid.Distance((from.X, from.Y), (cell.X, cell.Y)) <= range)
                {
                    _map.Presenter.RecolorToGreenCell(cell);
                }
            }
        }
    }
}
