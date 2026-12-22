using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

public class PlayeArcherRangeAttackMode : PlayerMode
{
    private ArcherUIManager _manager;


    private GameObject _arrowPrefub;
    private GameObject _arrow;
    private float _arrowSpeed;

    public PlayeArcherRangeAttackMode(Map map, Player thisplayer, PlayerModel model, ArcherUIManager manager
        , GameObject arrow, float arrowSpeed) : base(map, thisplayer, model)
    {
        _manager = manager;

        _arrowPrefub = arrow;
        _arrowSpeed = arrowSpeed;
    }



    public override void InfinityAction()
    {
    }

    private async UniTask ShoutAnimation(Transform target)
    {
        _arrow = GameObject.Instantiate(_arrowPrefub, _thisPlayer.transform.position, Quaternion.identity).gameObject;
        _arrow.transform.rotation = Quaternion.Euler(_arrow.transform.rotation.eulerAngles.x, _arrow.transform.rotation.eulerAngles.y, Mathf.Atan2(target.position.y - _arrow.transform.position.y, target.position.x - _arrow.transform.position.x) * Mathf.Rad2Deg);

        // Находим точку перед целью
        float stopDistance = 0.1f; // Расстояние, на котором останавливаемся перед целью
        Vector3 stopBeforeTarget = Vector3.MoveTowards(target.position, _thisPlayer.transform.position, stopDistance);
        // Вычисляем расстояние от начальной точки до точки остановки
        float distance = Vector3.Distance(_thisPlayer.transform.position, stopBeforeTarget);

        // Вычисляем длительность анимации: время = расстояние / скорость
        float duration = distance / _arrowSpeed;

        // Выполняем анимацию с вычисленной длительностью
        await _arrow.transform.DOMove(stopBeforeTarget, duration).AsyncWaitForCompletion();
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



                await ShoutAnimation(cell.transform);

                cell.SetObjectInside(_arrow);

                bool result = await cell.EntityInside.GetDamage(damage);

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

