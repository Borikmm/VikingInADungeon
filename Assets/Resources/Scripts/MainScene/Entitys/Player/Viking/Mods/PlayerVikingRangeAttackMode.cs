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

    public async override UniTask ModeAction(MapCell cell)
    {
        if (!cell.Hollow)
        {
            // Проверяем на клетке был враг
            var target = cell.EntityInside;
            if (target is Enemy)
            {
                // Проигрываем анимацию атаки
                int damage = _thisPlayer.Build.Attack(target is DungeonBoss ? _model.RangeDamage : 2, true);

                var waiting = await _manager.DropAxe(cell.transform.position);
                _model.ResetWeapon();

                BootStrap.MusicManager.PlaySound("Punch");

                bool result = await cell.EntityInside.GetDamage(damage);
                cell.SetObjectInside(_axe);

                MSManager.PlayerAxe = _axe.GetComponent<AxeThrow>();

                if (result)
                {
                    AchievementsManager.Instance.AddProgress("Kill10Range", 1);
                    AchievementsManager.Instance.AddProgress("Kill50Range", 1);
                }
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));

                // Отправляем сигнал обьекту что с ним повзоимодействовали

                _map.Presenter.ClearPlayerMove();

            }

        }

    }



    public override void ModeSeeCells()
    {
        var from = _thisPlayer.ThisMapSell;
        int range = _thisPlayer.Build.Path == HeroPath.Thrower ? 3 : 2;
        if (!_model.IsHaveWeapon)
        {
            return;
        }
        foreach (var enemy in _map.entitiesOnMap)
        {
            var cell = enemy.ThisMapSell;
            if (enemy.IsAlife && FlatHexGrid.Distance((from.X, from.Y), (cell.X, cell.Y)) <= range)
            {
                _map.Presenter.RecolorToGreenCell(cell);
            }
        }
    }
}
