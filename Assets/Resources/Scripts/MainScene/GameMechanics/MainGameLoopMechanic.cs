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
        await UniTask.WhenAll(_map.entitiesOnMap.ToArray()
            .Select(entity => Allies.RespondAsync(_map, entity)));


        if (IsTutor || !_player || _player.XP <= 0) return;

        if (inCombat)
        {
            _player.Build.EndTurn();
        }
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

