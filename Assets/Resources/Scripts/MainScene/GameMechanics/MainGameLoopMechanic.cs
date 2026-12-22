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
        // Запускаем все действия одновременно и ждём их завершения

        await UniTask.WhenAll(_map.entitiesOnMap
            .Select(entity => ((IMainLoopAction)entity).Action()));


        if (IsTutor) return;

        _player.RedrawMayBeMove();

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

