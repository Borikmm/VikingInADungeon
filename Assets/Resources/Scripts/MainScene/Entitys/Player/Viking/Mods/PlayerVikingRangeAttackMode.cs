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
                int damage = _model.RangeDamage;

                var waiting = await _manager.DropAxe(cell.transform.position);

                BootStrap.MusicManager.PlaySound("Punch");

                bool result = await cell.EntityInside.GetDamage(damage);
                cell.SetObjectInside(_axe);

                MSManager.PlayerAxe = _axe.GetComponent<AxeThrow>();

                if (result)
                {
                    if (!AchievementsManager.Instance.CheckAccessAchievement("Kill50Range"))
                    {
                        AchievementsManager.Instance.AddProgress("Kill10Range", 1);
                    }
                    else
                    {
                        AchievementsManager.Instance.AddProgress("Kill50Range", 1);
                    }
                }

                _model.ResetWeapon();

                // Отправляем сигнал обьекту что с ним повзоимодействовали

                _map.Presenter.ClearPlayerMove();

            }

        }
        BootStrap.EventBus.Raise(new CanAction());
    }



    public override void ModeSeeCells()
    {
        LayerMask layerMask = 1 << 6; // Слой, на котором находятся искомые объекты
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(_thisPlayer.transform.position, _model.RangeAttack, layerMask);
        foreach (Collider2D col in hitColliders)
        {
            var cell = col.GetComponent<MapCell>();

            // Проверки на атаки

            // Убираем саму себя клетку
            if (cell == _thisPlayer.ThisMapSell) continue;

            // Убираем пустые клетки
            if (cell.Hollow) continue;


            // Убираем клетки в которых не Entity: Building и др
            if (cell.EntityInside == null) continue;


            // Убираем мертвых
            if (!cell.EntityInside.IsAlife) continue;

            _map.Presenter.RecolorToGreenCell(cell);
        }
    }
}

