using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public class MainGameLoopMechanic : MonoBehaviour, IEventReceiver<NextIter>
{
    [SerializeField] private Map _map;

    public static bool CanIter = true;
    public static bool IsTutor = false;


    private Player _player;


    void Start()
    {
        BootStrap.EventBus.Register(this);
    }

    public void InitPlayer(Player player)
    {
        _player = player;
    }


    private void Update()
    {
        // Делаем бесконечное действие для активного сейчас плеер мода
        if (_player)
        {
            _player.InfinityAction();
        }
    }

    public void Register()
    {
        BootStrap.EventBus.Register(this);
    }

    /// <summary>
    /// Каждая итерация хода. 
    /// </summary>
    public async void NewIter()
    {
        Resolving = true;
        try
        {
            await ResolveTurn();
        }
        finally
        {
            Resolving = false;
        }
    }

    internal bool Resolving { get; private set; }

    private async UniTask ResolveTurn()
    {
        BootStrap.EventBus.Raise(new CanNotAction());
        bool inCombat = !MSManager.MapHollow;

        if (inCombat)
        {
            if (_map.Deep != null)
            {
                await _map.Deep.BeforeReply();
                if (!this || !_map || !_player || _player.XP <= 0) return;
            }
            await Allies.FightAsync(_map);
            if (!this || !_map || !_player || _player.XP <= 0)
            {
                return;
            }
        }
        var actors = _map.entitiesOnMap.ToArray();
        var presenter = _map.Presenter;
        var routes = !IsTutor && actors.Length > 1 ? new EnemyRoutes(_map, actors) : null;
        // Остальные противники отвечают одновременно. Сдвиг героя меняет цель всего отряда,
        // поэтому толчки разрешаем по одному, после завершения движения и атак.
        List<Brute> pushes = null;
        UniTask Respond(BaseEntity actor)
        {
            if (IsTutor)
            {
                return Allies.RespondAsync(_map, actor);
            }
            if (actor is Brute { IsRare: true, IsCharging: false } brute &&
                Allies.Distance(brute.ThisMapSell, _map.GetPlayerCell()) <= 2)
            {
                (pushes ??= new List<Brute>()).Add(brute);
                return UniTask.CompletedTask;
            }
            return FieldEvents.RespondAsync(_map, actor);
        }
        presenter.EnemyRoutes = routes;
        try
        {
            var order = routes?.InOrder(actors) ?? actors;
            // Freeze leadership before any counterattack can kill the leading half.
            var responders = order.Where(actor => actor is not DungeonBoss { Follower: true }).ToArray();
            await UniTask.WhenAll(responders.Select(Respond));
        }
        finally
        {
            presenter.EnemyRoutes = null;
        }
        if (pushes != null)
        {
            foreach (var brute in pushes)
            {
                if (brute && brute.IsAlife && _map && _player && _player.IsAlife)
                {
                    await FieldEvents.RespondAsync(_map, brute);
                }
            }
        }

        if (!IsTutor && _map)
        {
            await FieldEvents.AfterTurnAsync(_map);
            _map.Deep?.AfterReply();
            foreach (var actor in actors)
            {
                if (actor && actor is Enemy enemy)
                {
                    enemy.Rooted = false;
                }
            }
        }

        if (IsTutor || !_player) return;

        if (inCombat)
        {
            _player.Build.EndTurn();
        }
        if (_player.XP <= 0) return;
        _player.RedrawMayBeMove();
        _player.RefreshStatus();

        // Возвращаем возможность скипнуть
        _map.Skip = false;


        BootStrap.EventBus.Raise(new CanAction());
    }

    public void OnEvent(NextIter @event)
    {
        if (CanIter)
        {
            NewIter();
        }
        else
        {
            CanIter = true;
        }
    }
}
