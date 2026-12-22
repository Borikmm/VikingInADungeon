using DG.Tweening;
using UnityEngine;

public class TutorManager : MSManager, IEventReceiver<NextIter>, IEventReceiver<TutorGiveAxe>,
    IEventReceiver<TutorEnemyClosest>, IEventReceiver<EnemyDead>, IEventReceiver<CanAction>
{
    [SerializeField] private StepMenager _firstStep;

    private int _stepsToAxe;
    private bool _needsMoveMode;
    private bool _skipRequested;
    private bool _isLeaving;

    protected override void Start()
    {
        GenerateMap();
        _player = map.SpawnPlayer(_posPlayerX, _posPlayerY, PlayerClasses.viking);
        _player.SetIsTutor();
        ((PlayerViking)_player).CleanWeapon();
        map.SpawnEntityFromOPrefub("axe", (3, 3));

        Register();
        loop.InitPlayer(_player);
        _firstStep.ShowStart();
    }

    protected override void Register()
    {
        BootStrap.EventBus.Register(this as IEventReceiver<NextIter>);
        BootStrap.EventBus.Register(this as IEventReceiver<TutorGiveAxe>);
        BootStrap.EventBus.Register(this as IEventReceiver<TutorEnemyClosest>);
        BootStrap.EventBus.Register(this as IEventReceiver<EnemyDead>);
        BootStrap.EventBus.Register(this as IEventReceiver<CanAction>);
    }

    public void OnEvent(NextIter @event)
    {
        if (_stepsToAxe == 0)
        {
            _stepsToAxe++;
            _firstStep.ShowAxe();
        }
        else if (_stepsToAxe == 1)
        {
            _stepsToAxe++;
            _firstStep.ShowHealthRisk();
        }
    }

    public void OnEvent(TutorGiveAxe @event)
    {
        _stepsToAxe = 2;
        map.SpawnEnemyOnCell(EnemyType.warriorTutor, 5, 5);
        _firstStep.ShowEnemy();
    }

    public void OnEvent(TutorEnemyClosest @event)
    {
        ((PlayerViking)_player).OnnMellieButton();
        _firstStep.ShowAttack();
    }

    public void OnEvent(EnemyDead @event)
    {
        _needsMoveMode = true;
        _firstStep.ShowExit();
    }

    public void OnEvent(CanAction @event)
    {
        if (_skipRequested)
        {
            SkipTutor();
            return;
        }

        // Режим удара очищает подсветку после смерти цели.
        if (_needsMoveMode)
        {
            _needsMoveMode = false;
            BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
        }
    }

    public void SkipTutor()
    {
        // Во время анимации завершаем переход при возврате управления.
        if (_isLeaving)
        {
            return;
        }
        if (!_player.CanAction || _player.IsBusy)
        {
            _skipRequested = true;
            return;
        }

        _isLeaving = true;
        DOTween.KillAll();
        BootStrap.GameInfoManager.ChangeProperty("newGame", false);
        AchievementsManager.Instance.AddProgress("Training", 1);
        BootStrap.LoadScene(1);
    }
}
