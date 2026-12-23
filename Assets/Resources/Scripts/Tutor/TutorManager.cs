using DG.Tweening;
using UnityEngine;

public class TutorManager : MSManager, IEventReceiver<TutorGiveAxe>,
    IEventReceiver<TutorEnemyClosest>, IEventReceiver<EnemyDead>, IEventReceiver<CanAction>
{
    [SerializeField] private StepMenager _firstStep;

    private enum Beat
    {
        Wake, Axe, Walk, Noise, Skeleton, Health, Danger, Turns, Approach, Strike, Victory, Leave
    }

    private Beat _beat;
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
        map.Presenter.ReadingStory = true;
        _firstStep.Bind(Advance);
        // Allow the hero and the HUD to initialise before fading in the first line.
        DOVirtual.DelayedCall(.55f, () => Enter(Beat.Wake), false).SetLink(gameObject);
    }

    protected override void Register()
    {
        BootStrap.EventBus.Register(this as IEventReceiver<TutorGiveAxe>);
        BootStrap.EventBus.Register(this as IEventReceiver<TutorEnemyClosest>);
        BootStrap.EventBus.Register(this as IEventReceiver<EnemyDead>);
        BootStrap.EventBus.Register(this as IEventReceiver<CanAction>);
    }

    private void Advance()
    {
        if (!_firstStep.IsSettled || !map.Presenter.ReadingStory || _isLeaving)
        {
            return;
        }
        BootStrap.MusicManager.PlaySound("Button");
        Enter(_beat + 1);
    }

    private void Enter(Beat beat)
    {
        _beat = beat;
        bool reading = beat is not (Beat.Walk or Beat.Approach or Beat.Strike or Beat.Leave);
        map.Presenter.ReadingStory = reading;
        if (reading)
        {
            map.Presenter.ClearPlayerMove();
        }
        switch (beat)
        {
            case Beat.Wake:
                _firstStep.Present("Где я?.. Кто я?", "Кругом одни камни…", true, _player.transform);
                break;
            case Beat.Axe:
                _firstStep.Present("Ой, что там блестит?", "Да это же мой топор!", true,
                    map.GetCellWithXY(3, 3).transform, 82);
                break;
            case Beat.Walk:
                _firstStep.Present("Нажми на викинга.", "Иди по точкам к топору.", false);
                break;
            case Beat.Noise:
                _firstStep.Present("Топор у меня! Пора в путь.", "Тише… Что за шум?", true, _player.transform);
                BootStrap.MusicManager.PlaySound("Rattle");
                break;
            case Beat.Skeleton:
                map.SpawnEnemyOnCell(EnemyType.warriorTutor, 6, 4);
                _firstStep.Present("Скелет!", "Надо быть осторожнее.", true, map.GetCellWithXY(6, 4).transform);
                break;
            case Beat.Health:
                _firstStep.Present("Сердца — твоё здоровье.", "Враги отнимают их ударами.", true, hearts: true);
                break;
            case Beat.Danger:
                _firstStep.Present("Если здоровье на нуле,", "ты проиграешь.", true, hearts: true);
                break;
            case Beat.Turns:
                _firstStep.Present("Вы ходите по очереди.", "Сначала ты, затем скелет.", true, map.GetCellWithXY(6, 4).transform);
                break;
            case Beat.Approach:
                _firstStep.Present("Твой ход!", "Шагни к скелету.", false);
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
                break;
            case Beat.Strike:
                _firstStep.Present("Скелет рядом!", "Жми «Удар», затем на скелета.", false);
                _firstStep.RevealAttack(((PlayerViking)_player).MilleeButton);
                break;
            case Beat.Victory:
                var (x, y) = map.Model.StairPosition;
                _firstStep.Present("Внизу прячется босс.", "Победи его на 20-м этаже!", true,
                    map.GetCellWithXY(x, y).transform, 85);
                break;
            case Beat.Leave:
                _firstStep.Present("Нажми на лестницу.", "Идти к ней не нужно!", false);
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
                break;
        }
    }

    public void OnEvent(TutorGiveAxe @event)
    {
        if (_beat == Beat.Walk)
        {
            Enter(Beat.Noise);
        }
    }

    public void OnEvent(TutorEnemyClosest @event)
    {
        if (_beat == Beat.Approach)
        {
            Enter(Beat.Strike);
        }
    }

    public void OnEvent(EnemyDead @event)
    {
        _needsMoveMode = true;
        map.Presenter.ReadingStory = true;
    }

    public void OnEvent(CanAction @event)
    {
        if (_skipRequested)
        {
            SkipTutor();
            return;
        }

        if (map.Presenter.ReadingStory)
        {
            map.Presenter.ClearPlayerMove();
        }

        // Let the bones finish flying before dimming the board for the stairs.
        if (_needsMoveMode)
        {
            _needsMoveMode = false;
            DOVirtual.DelayedCall(.36f, () => Enter(Beat.Victory), false).SetLink(gameObject);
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
        BootStrap.GameInfoManager.MarkRead("SkipBasics");
        BootStrap.GameInfoManager.ChangeProperty("newGame", false);
        AchievementsManager.Instance.AddProgress("Training", 1);
        BootStrap.LoadScene(1);
    }
}
