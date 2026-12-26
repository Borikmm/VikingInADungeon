using Cysharp.Threading.Tasks;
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
        // Запускаем все действия одновременно и ждём их завершения

        if (inCombat)
        {
            await Allies.FightAsync(_map);
            if (!this || !_map || !_player || _player.XP <= 0)
            {
                return;
            }
        }
        var actors = _map.entitiesOnMap.ToArray();
        var presenter = _map.Presenter;
        var routes = !IsTutor && actors.Length > 1 ? new EnemyRoutes(_map, actors) : null;
        presenter.EnemyRoutes = routes;
        try
        {
            var order = routes?.InOrder(actors) ?? actors;
            await UniTask.WhenAll(order.Select(entity => IsTutor ? Allies.RespondAsync(_map, entity) : FieldEvents.RespondAsync(_map, entity)));
        }
        finally
        {
            presenter.EnemyRoutes = null;
        }


        if (!IsTutor && _map)
        {
            await FieldEvents.AfterTurnAsync(_map);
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
