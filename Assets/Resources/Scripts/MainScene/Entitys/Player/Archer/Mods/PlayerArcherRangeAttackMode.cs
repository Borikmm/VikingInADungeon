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
        BootStrap.MusicManager.PlaySound("Arrow");
        _arrow = GameObject.Instantiate(_arrowPrefub, _thisPlayer.transform.position, Quaternion.identity).gameObject;
        SagaArt.Fit(_arrow.GetComponent<SpriteRenderer>(), SagaArt.Item(6), 0.62f, 0.19f, 80);
        _arrow.transform.rotation = Quaternion.Euler(_arrow.transform.rotation.eulerAngles.x, _arrow.transform.rotation.eulerAngles.y, Mathf.Atan2(target.position.y - _arrow.transform.position.y, target.position.x - _arrow.transform.position.x) * Mathf.Rad2Deg);

        // Находим точку перед целью
        float stopDistance = 0.1f; // Расстояние, на котором останавливаемся перед целью
        Vector3 stopBeforeTarget = Vector3.MoveTowards(target.position, _thisPlayer.transform.position, stopDistance);
        // Вычисляем расстояние от начальной точки до точки остановки
        float distance = Vector3.Distance(_thisPlayer.transform.position, stopBeforeTarget);

        // Вычисляем длительность анимации: время = расстояние / скорость
        float duration = distance / _arrowSpeed;

        // Выполняем анимацию с вычисленной длительностью
        await _arrow.transform.DOMove(stopBeforeTarget, duration).SetEase(Ease.InQuad).AsyncWaitForCompletion();
    }

    public async override UniTask ModeAction(MapCell cell)
    {
        bool chain = cell == _map.Events?.Chain;
        var target = cell.EntityInside as Enemy;
        if ((!chain && (!target || !target.IsAlife)) || !_thisPlayer.Build.TryShoot(out int damage))
        {
            return;
        }
        _map.Presenter.ClearPlayerMove();
        await ShoutAnimation(cell.transform);
        Object.Destroy(_arrow);
        if (!_thisPlayer || !cell)
        {
            return;
        }
        if (chain)
        {
            await _map.Events.CutAsync();
        }
        else if (await BattleSkills.Attack(_thisPlayer, target, damage))
        {
            AchievementsManager.Instance.AddProgress("Kill10Range", 1);
            AchievementsManager.Instance.AddProgress("Kill50Range", 1);
        }
        if (_thisPlayer && !_thisPlayer.Build.CanShoot)
        {
            BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
        }
    }

    public override void ModeSeeCells()
    {
        if (!_thisPlayer.Build.CanShoot)
        {
            return;
        }
        var from = _thisPlayer.ThisMapSell;
        const int range = 2;
        if (!_model.IsHaveWeapon)
        {
            return;
        }
        var chain = _map.Events?.Chain;
        if (chain && FlatHexGrid.Distance((from.X, from.Y), (chain.X, chain.Y)) <= range)
        {
            _map.Presenter.RecolorToGreenCell(chain);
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
