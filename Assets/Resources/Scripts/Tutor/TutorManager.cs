using DG.Tweening;
using UnityEngine;

public class TutorManager : MSManager, IEventReceiver<TutorGiveAxe>,
    IEventReceiver<TutorEnemyClosest>, IEventReceiver<EnemyDead>, IEventReceiver<CanAction>
{
    [SerializeField] private StepMenager _firstStep;

    internal enum Beat
    {
        Wake, Axe, Walk, Found, Skeleton, Health, Danger, Turns, Approach, Strike, Victory, Leave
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

    internal static (string title, string line) Lines(Beat beat) => beat switch
    {
        Beat.Wake => (DataBook.Text("TutorManager.01", "Где я?.. Кто я?"), DataBook.Text("TutorManager.02", "Кругом одни камни…")),
        Beat.Axe => (DataBook.Text("TutorManager.03", "Ой, что там блестит?"), DataBook.Text("TutorManager.04", "Да это же мой топор!")),
        Beat.Walk => (DataBook.Text("TutorManager.05", "Нажми на викинга."), DataBook.Text("TutorManager.06", "Иди по точкам к топору.")),
        Beat.Found => (DataBook.Text("TutorManager.07", "Ага, этот топор мне пригодится!"), DataBook.Text("TutorManager.08", "Нужно найти выход отсюда…")),
        Beat.Skeleton => (DataBook.Text("TutorManager.09", "Что за шум?.. Скелет!"), DataBook.Text("TutorManager.10", "Надо быть осторожнее.")),
        Beat.Health => (DataBook.Text("TutorManager.11", "Сердца — твоё здоровье."), DataBook.Text("TutorManager.12", "Враги отнимают их ударами.")),
        Beat.Danger => (DataBook.Text("TutorManager.13", "Если здоровье на нуле,"), DataBook.Text("TutorManager.14", "ты проиграешь.")),
        Beat.Turns => (DataBook.Text("TutorManager.15", "Вы ходите по очереди."), DataBook.Text("TutorManager.16", "Сначала ты, затем скелет.")),
        Beat.Approach => (DataBook.Text("TutorManager.17", "Твой ход!"), DataBook.Text("TutorManager.18", "Шагни к скелету.")),
        Beat.Strike => (DataBook.Text("TutorManager.19", "Скелет рядом!"), DataBook.Text("TutorManager.20", "Жми «Удар», затем на скелета.")),
        Beat.Victory => (DataBook.Text("TutorManager.21", "Внизу ждёт первый босс."), DataBook.Text("TutorManager.22", "Победи его на 20-м этаже!")),
        Beat.Leave => (DataBook.Text("TutorManager.23", "Шагни на лестницу."), DataBook.Text("TutorManager.24", "Она ведёт вниз.")),
        _ => throw new System.ArgumentOutOfRangeException(nameof(beat))
    };

    private void Enter(Beat beat)
    {
        _beat = beat;
        var (title, line) = Lines(beat);
        BootStrap.GameInfoManager.MarkRead("Intro-" + beat);
        bool reading = beat is not (Beat.Walk or Beat.Approach or Beat.Strike or Beat.Leave);
        map.Presenter.ReadingStory = reading;
        if (reading)
        {
            map.Presenter.ClearPlayerMove();
        }
        switch (beat)
        {
            case Beat.Wake:
                _firstStep.Present(title, line, true, _player.transform);
                break;
            case Beat.Axe:
                _firstStep.Present(title, line, true,
                    map.GetCellWithXY(3, 3).transform, 82);
                break;
            case Beat.Walk:
                _firstStep.Present(title, line, false);
                break;
            case Beat.Found:
                _firstStep.Present(title, line, true, _player.transform);
                BootStrap.MusicManager.PlaySound("AxeFound");
                break;
            case Beat.Skeleton:
                BootStrap.MusicManager.PlaySound("Rattle");
                map.SpawnEnemyOnCell(EnemyType.warriorTutor, 6, 4);
                _firstStep.Present(title, line, true, map.GetCellWithXY(6, 4).transform);
                break;
            case Beat.Health:
                _firstStep.Present(title, line, true, hearts: true);
                break;
            case Beat.Danger:
                _firstStep.Present(title, line, true, hearts: true);
                break;
            case Beat.Turns:
                _firstStep.Present(title, line, true, map.GetCellWithXY(6, 4).transform);
                break;
            case Beat.Approach:
                _firstStep.Present(title, line, false);
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
                break;
            case Beat.Strike:
                _firstStep.Present(title, line, false);
                _firstStep.RevealAttack(((PlayerViking)_player).MilleeButton);
                break;
            case Beat.Victory:
                var (x, y) = map.Model.StairPosition;
                _firstStep.Present(title, line, true,
                    map.GetCellWithXY(x, y).transform, 85);
                break;
            case Beat.Leave:
                _firstStep.Present(title, line, false);
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
                break;
        }
    }

    public void OnEvent(TutorGiveAxe @event)
    {
        if (_beat == Beat.Walk)
        {
            Enter(Beat.Found);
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
