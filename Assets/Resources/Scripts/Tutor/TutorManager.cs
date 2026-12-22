using Cysharp.Threading.Tasks;
using UnityEngine;
using DG.Tweening;
using System.Threading;
using System;

public class TutorManager : MSManager, IEventReceiver<NextIter>, IEventReceiver<TutorGiveAxe>, IEventReceiver<EnemyDead>,
    IEventReceiver<TutorEnemyClosest>
{

    [SerializeField] private StepMenager _firstStep;


    private int _colStep = 0;

    private bool need = false;
    private bool need1 = false;
    private bool need2 = false;

    private CancellationTokenSource _cts;

    public static bool SkipTutorS = false;
    public bool runAction = false;

    public async void OnEvent(NextIter @event)
    {
        _colStep++;

        if (_colStep == 2)
        {
            if (SkipTutorS)
            {
                Finish();
                return;
            }

            runAction = true;

            await SecondStep();


            if (SkipTutorS)
            {
                Finish();
                return;
            }

            runAction = false;
        }

        if (need)
        {
            if (SkipTutorS)
            {
                Finish();
                return;
            }
            runAction = true;

            BootStrap.EventBus.Raise(new CanNotAction());

            map.Presenter.ClearPlayerMove();

            await _firstStep.RunThirdStep(() =>
            {
                var enemy = map.EntitysManager.CreateEnemy(EnemyType.warriorTutor);
                map.SpawnEnemyOnCell(enemy, 5, 5);
            });

            BootStrap.EventBus.Raise(new CanAction());



            if (SkipTutorS)
            {
                Finish();
                return;
            }

            need = false;

            runAction = false;
        }


        if (need1)
        {
            if (SkipTutorS)
            {
                Finish();
                return;
            }


            BootStrap.EventBus.Raise(new CanNotAction());

            map.Presenter.ClearPlayerMove();


            var stair = map.Model.StairPosition;
            await _firstStep.RunFifthStep(map.GetCellWithXY(stair.Item1, stair.Item2).transform.position);


            if (SkipTutorS)
            {
                Finish();
                return;
            }


            BootStrap.EventBus.Raise(new CanAction());

            need1 = false;
        }
    }

    protected async override void Start()
    {
        InitManagers();
        GenerateMap();
        _player = SpawnPlayer();
        _player.SetIsTutor();
        BootStrap.EventBus.Raise(new CanNotAction());

        // Инициализация CancellationTokenSource
        _cts = new CancellationTokenSource();
        try
        {
            await FirstStep(_cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Обработка отмены (опционально)
        }

        Register();
        loop.InitPlayer(_player);
    }

    protected override void Register()
    {
        BootStrap.EventBus.Register(this as IEventReceiver<NextIter>);
        BootStrap.EventBus.Register(this as IEventReceiver<TutorGiveAxe>);
        BootStrap.EventBus.Register(this as IEventReceiver<EnemyDead>);
        BootStrap.EventBus.Register(this as IEventReceiver<TutorEnemyClosest>);
        base.Register();
    }

    private async UniTask FirstStep(CancellationToken ct)
    {
        runAction = true;
        map.SpawnEntityFromOPrefub("axe", (3, 3));
        ((PlayerViking)_player).CleanWeapon();

        try
        {
            await _firstStep.RunFirstStep(ct, (PlayerViking)_player);
        }
        catch (OperationCanceledException)
        {
            Debug.Log("aa");
        }



        if (SkipTutorS)
        {
            Finish();
            return;
        }


        BootStrap.EventBus.Raise(new CanAction());
        runAction = false;

    }

    private async UniTask SecondStep()
    {
        runAction = true;
        BootStrap.EventBus.Raise(new CanNotAction());

        map.Presenter.ClearPlayerMove();

        await _firstStep.RunSecondStep();
        BootStrap.EventBus.Raise(new CanAction());
        runAction = false;
    }


    private void Finish()
    {
        // Отмена задачи FirstStep
        //if (_cts != null)
        //{
        //    Debug.Log("efef");
        //    _cts.Cancel();
        //    _cts.Dispose();
        //    _cts = null;
        //}

        DOTween.KillAll(); // Остановка всех анимаций
        BootStrap.GameInfoManager.ChangeProperty("newGame", false);
        AchievementsManager.Instance.AddProgress("Training", 1);
        BootStrap.LoadScene(1);
    }


    public void OnEvent(TutorGiveAxe @event)
    {
        need = true;
    }

    public void OnEvent(EnemyDead @event)
    {
        need1 = true;
    }

    public async void OnEvent(TutorEnemyClosest @event)
    {
        if (need2) return;
        need2 = true;

        runAction = true;
        if (SkipTutorS)
        {
            Finish();
            return;
        }



        MainGameLoopMechanic.IsTutor = true;
        BootStrap.EventBus.Raise(new CanNotAction());
        map.Presenter.ClearPlayerMove();

        await _firstStep.RunSixthStep(((PlayerViking)_player));

        BootStrap.EventBus.Raise(new CanAction());
        MainGameLoopMechanic.IsTutor = false;


        if (SkipTutorS)
        {
            Finish();
            return;
        }
        runAction = false;
    }


    public void SkipTutor()
    {
        if (!runAction)
        {
            Finish();
        }

        //Finish();
        SkipTutorS = true;
    }
}

