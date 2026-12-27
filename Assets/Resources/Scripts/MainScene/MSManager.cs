using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
public class MSManager : MonoBehaviour, IEventReceiver<GameOver>, IEventReceiver<NextLevel>, IEventReceiver<GiveRewards>
{
    [SerializeField] protected Map map;
    [SerializeField] protected MainGameLoopMechanic loop;
    [SerializeField] protected BaseRewardsManager rewardsManager;
    [SerializeField] ScoreManager scoreManager;
    [SerializeField] GameObject _gameOverPanel;
    [SerializeField] GameObject _skipButton;
    [SerializeField] Image _overlay;
    [SerializeField] protected int _posPlayerX;
    [SerializeField] protected int _posPlayerY;
    [Header("------------Abbyss----------")]
    [SerializeField] protected bool _randomAbbyss;
    [SerializeField] protected int _colAbbyss;
    [SerializeField] protected int _minColAbbyss;
    [SerializeField] protected int _maxColAbbyss;
    [Header("----")]
    protected Player _player;
    public static AxeThrow PlayerAxe;

    protected int _stage = 1;
    public int Floor => _stage;
    public int BossStage = 20;
    public static bool MapHollow;
    private bool _changingFloor;
    private bool _checkedLastHeart;
    private bool _ended;
    private RunGuidance _guidance;
    private ExpeditionBar _bag;
    private bool _unlocking;
    private RunCheckpoint _checkpoint;
    private FloorSnapshot _resume;
    private bool _choosing;

    protected virtual void Start()
    {
        Campaign.Begin();
        _stage = Campaign.CurrentFloor;
        InitManagers();
        GenerateMap();
        _skipButton.SetActive(AchievementsManager.Instance.CheckReward("SkipCycle"));
        _checkpoint = map.gameObject.AddComponent<RunCheckpoint>();
        _resume = _checkpoint.Open(map);
        if (_resume == null)
        {
            _player = SpawnPlayer();
            PopulateFloor();
        }
        else
        {
            _player = _resume.Populate(map);
            _checkedLastHeart = _resume.HeartChecked;
            rewardsManager.HealUsed = _resume.HealUsed;
        }
        Register();
        rewardsManager.Init(_player);
        loop.InitPlayer(_player);
        _overlay.gameObject.SetActive(false);
        SagaHud.Game(this, _player, _gameOverPanel);
        _bag = ExpeditionBar.Create(_player, _gameOverPanel);
        _guidance = map.gameObject.AddComponent<RunGuidance>();
    }

    protected void InitManagers()
    {
        if (scoreManager != null)
        {
            scoreManager.Init(_skipButton, BossStage);
        }
    }

    protected virtual void Register()
    {
        BootStrap.EventBus.Register(this as IEventReceiver<GameOver>);
        BootStrap.EventBus.Register(this as IEventReceiver<NextLevel>);
        BootStrap.EventBus.Register(this as IEventReceiver<GiveRewards>);
    }


    protected void Unregister()
    {
        BootStrap.EventBus.Unregister(this as IEventReceiver<GameOver>);
        BootStrap.EventBus.Unregister(this as IEventReceiver<NextLevel>);
        BootStrap.EventBus.Unregister(this as IEventReceiver<GiveRewards>);
    }
    protected Player SpawnPlayer()
    {
        var pl = map.SpawnPlayer(_posPlayerX, _posPlayerY, BootStrap.GameInfoManager.PlayerClassNow);
        return pl;
    }
    private void RebuildLevel()
    {
        if (PlayerAxe && _player is PlayerViking viking)
        {
            viking.SetAxe(PlayerAxe);
        }
        map.RedrawMap();
        _player = SpawnPlayer();
        PopulateFloor();
    }

    private void PopulateFloor()
    {
        if (_stage >= 5 && !Campaign.IsBoss(_stage) && AchievementsManager.Instance.CheckReward("Abbyss"))
        {
            int groups = _stage >= 15 ? 4 : _stage >= 10 ? 3 : 2;
            if (_randomAbbyss)
            {
                map.SpawnAbbys(groups, groups + 1, groups + 3);
            }
            else
            {
                map.SpawnAbbys(_colAbbyss, _minColAbbyss, _maxColAbbyss);
            }
        }
        SpawnEnemys(_stage);
    }

    public void ReloadLevel()
    {
        if (_changingFloor || (_player && _player.IsBusy))
        {
            return;
        }
        _changingFloor = true;
        if (!_ended)
        {
            // One wear per equipped item. Restarting after defeat has already settled the gear.
            _ended = true;
            _checkpoint?.Stop();
            BootStrap.GameInfoManager.Pack.WearEquipped();
            Campaign.End();
            if (Campaign.Unlocked)
            {
                MenuManager.ReturnToHub = true;
                ExitInMenu();
                return;
            }
        }
        else if (_player && (_player.XP <= 0 || _stage == Campaign.Last) && BootStrap.GameInfoManager.Pack.Journey.HighestBoss >= 20)
        {
            MenuManager.ChooseStart = true;
            ExitInMenu();
            return;
        }
        DOTween.KillAll();
        BootStrap.LoadScene(1);
    }

    protected void GenerateMap()
    {
        map.StartGenerate();
        SagaHud.Board(map);
    }

    protected void SpawnEnemys(int floor)
    {
        MapHollow = false;
        _checkedLastHeart = false;
        Allies.Enter(map, floor, Campaign.IsBoss(floor));
        if (Campaign.IsBoss(floor))
        {
            map.SpawnBoss();
            FieldEvents.Enter(map, floor, true, false);
            return;
        }
        int archers = RunFloors.Archers(floor);
        int mages = RunFloors.Mages(floor);
        int tanks = RunFloors.Tanks(floor);
        int assassins = RunFloors.Assassins(floor);
        int brutes = RunFloors.Brutes(floor);
        int warriors = RunFloors.EnemyCount(floor) - archers - mages - tanks - assassins - brutes;
        map.SpawnEnemys(archers, EnemyType.archer, floor);
        map.SpawnEnemys(mages, EnemyType.mag, floor);
        map.SpawnEnemys(warriors, EnemyType.warrior, floor);
        map.SpawnEnemys(assassins, EnemyType.killer, floor);
        map.SpawnEnemys(tanks, EnemyType.tank, floor);
        map.SpawnEnemys(brutes, EnemyType.brute, floor);
        Allies.CrownKeeper(map);
        map.SpawnLandscape(floor);
        FieldEvents.Enter(map, floor, false, Allies.Forge);
    }

    public void OnEvent(GameOver @event)
    {
        if (_ended)
        {
            return;
        }
        _ended = true;
        BootStrap.EventBus.Raise(new CanNotAction());
        map.Presenter.ClearPlayerMove();
        if (_player.XP <= 0 && !BootStrap.GameInfoManager.Pack.Journey.Revived && YandexGameBridge.CanOfferHeal)
        {
            WaitForLastAttack().Forget();
            return;
        }
        Settle();
    }

    private async UniTask WaitForLastAttack()
    {
        await UniTask.WaitUntil(() => !loop.Resolving && !_player.IsBusy,
            cancellationToken: destroyCancellationToken);
        SaveTurn(true, true);
        _bag.OfferRevival(() =>
        {
            BootStrap.GameInfoManager.Pack.Journey.Revived = true;
            Expedition.Save();
            _ended = false;
            _player.Revive();
            SaveTurn(true);
        }, Settle);
    }

    private void Settle()
    {
        bool revived = BootStrap.GameInfoManager.Pack.Journey.Revived;
        _checkpoint?.Stop();
        var income = Campaign.End();
        bool won = _player.XP > 0;
        bool insured = Expedition.Finish(won);
        _bag.gameObject.SetActive(false);
        if (_player.XP <= 0)
        {
            BootStrap.MusicManager.BeginDefeat();
            HeroFall.Play(_player).OnComplete(() =>
            {
                BootStrap.MusicManager.PlaySound("DefeatSong", oneSound: true);
                ShowResult(insured, won, income, revived);
            });
            return;
        }
        ShowResult(insured, won, income, revived);
    }

    private void ShowResult(bool insured, bool won, RunIncome income, bool revived)
    {
        _gameOverPanel.transform.SetAsLastSibling();
        _gameOverPanel.SetActive(true);
        _bag.Finish(insured, won, income, revived);
        var group = _gameOverPanel.GetComponent<CanvasGroup>();
        group.DOFade(1, 0.25f).SetLink(_gameOverPanel);
    }

    public void OnEvent(NextLevel @event)
    {
        if (Campaign.Drafting)
        {
            CompleteDraftPick();
            return;
        }
        if (!_changingFloor && !_ended && !Allies.ExitLocked && !Campaign.IsBoss(_stage))
        {
            NextLevelAsync().Forget();
        }
    }

    private void CompleteDraftPick()
    {
        var journey = BootStrap.GameInfoManager.Pack.Journey;
        if (!_choosing || _ended || _changingFloor)
        {
            return;
        }
        if (!journey.LastPick)
        {
            journey.DraftStep++;
            _player.RefreshStatus();
            ShowRewards();
            return;
        }

        // All choices apply to this same board. Only now refresh armour, skill charges and opening moves.
        journey.DraftStep = 0;
        _choosing = false;
        _player.NextStage(false);
        _player.FullHeal();
        BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
        _guidance.ShowArrival();
        RunCheckpoint.DeferSave();
    }

    private async UniTask NextLevelAsync()
    {
        _changingFloor = true;
        BootStrap.EventBus.Raise(new CanNotAction());
        _overlay.gameObject.SetActive(true);
        _overlay.enabled = true;
        _overlay.color = new Color(0, 0, 0, 0);
        await _overlay.DOFade(1, 0.18f).AsyncWaitForCompletion();
        if (!this)
        {
            return;
        }
        AchievementsManager.Instance.ClearNotifications();
        _choosing = false;
        _stage++;
        Campaign.CurrentFloor = _stage;
        scoreManager.PlusStageScore();
        if (_stage == 4 && _player is PlayerViking viking)
        {
            viking.OnRangeAttack();
        }
        if (_stage % 5 == 0)
        {
            AchievementsManager.Instance.AddProgress("Stage" + _stage, 1);
        }

        RebuildLevel();
        _player.NextStage(Campaign.IsBoss(_stage));
        map.Skip = false;
        EffectsManager.CanWinter = true;
        await _overlay.DOFade(0, 0.18f).AsyncWaitForCompletion();
        if (!this)
        {
            return;
        }
        _overlay.gameObject.SetActive(false);
        _changingFloor = false;
        BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
        BootStrap.EventBus.Raise(new CanAction());
        _guidance.EnteredFloor(_stage);
    }

    public void OnEvent(GiveRewards @event)
    {
        if (Allies.ExitLocked || _ended || _unlocking || _changingFloor || rewardsManager.gameObject.activeSelf || AchievementsManager.Instance.IsRevealing)
        {
            return;
        }
        if (Campaign.IsBoss(_stage))
        {
            return;
        }

        CheckLastHeart();
        if (_stage == 3 || _stage == 4)
        {
            BeginPathChoiceAsync().Forget();
            return;
        }
        ShowRewards();
    }

    private async UniTask BeginPathChoiceAsync()
    {
        _unlocking = true;
        var progress = AchievementsManager.Instance;
        if (_stage == 3 && _player is PlayerViking)
        {
            progress.AddProgress("Stage4", 1);
        }
        if (_stage == 4)
        {
            progress.AddProgress("RewardScroll", 1);
        }
        if (progress.IsRevealing)
        {
            await UniTask.WaitUntil(() => !progress || !progress.IsRevealing,
                cancellationToken: destroyCancellationToken);
        }
        if (this && _stage == 3 && _player is PlayerViking)
        {
            await _guidance.TeachThrowAsync();
        }
        _unlocking = false;
        if (this && progress && !_ended && !_changingFloor && (_stage == 3 || _stage == 4))
        {
            ShowRewards();
        }
    }

    private void ShowRewards(FloorSnapshot previous = null)
    {
        rewardsManager.gameObject.SetActive(true);
        _choosing = true;
        if (previous != null) rewardsManager.RollRewards(_stage, previous.WoundedAtRoll, previous.Rejected);
        else rewardsManager.SetRewards(_stage);
        RunCheckpoint.DeferSave();
        _guidance.ShowRewards(rewardsManager, _stage);
    }

    private void CheckLastHeart()
    {
        if (_checkedLastHeart || !MapHollow || !_player || _player.IsTutor)
        {
            return;
        }
        _checkedLastHeart = true;
        Campaign.ClearFloor(_stage);
        if (_player.XP == 1)
        {
            Expedition.LastHeart(_stage);
            CombatFloat.Coin(_player, _stage);
        }
    }

    private void SaveTurn(bool force = false, bool pendingRevival = false)
    {
        if (!BootStrap.Instance || !_checkpoint || _changingFloor || _unlocking || _resume != null || !_player ||
            _player.IsBusy || loop.Resolving || (_bag && _bag.Throwing) || (_ended && !pendingRevival)) return;
        _checkpoint.Flush(_checkedLastHeart, _choosing, rewardsManager, force);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveTurn(true);
    }

    private void OnApplicationQuit() => SaveTurn(true);

    private void LateUpdate()
    {
        if (_resume != null)
        {
            if (!_player.ReadyForSave || map.Presenter.ReadingStory) return;
            var saved = _resume;
            _resume = null;
            if (saved.Hero.Health <= 0)
            {
                OnEvent(new GameOver());
                return;
            }
            Random.state = saved.Roll;
            if (saved.Choosing)
            {
                BootStrap.EventBus.Raise(new CanNotAction());
                ShowRewards(saved);
            }
            else
            {
                BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
                BootStrap.EventBus.Raise(new CanAction());
                _guidance.EnteredFloor(_stage);
                _player.RedrawMayBeMove();
            }
        }
        if (Campaign.Drafting)
        {
            if (!_player.ReadyForSave) return;
            if (!_choosing)
            {
                BootStrap.EventBus.Raise(new CanNotAction());
                ShowRewards();
            }
            SaveTurn();
            return;
        }
        if (DeveloperMode.Enabled)
        {
            DeveloperMode.TryWin(map, _player);
        }
        bool cleared = MapHollow && _guidance && !_ended && !_changingFloor && !_unlocking && _player &&
            !_player.IsBusy && !loop.Resolving && _player.XP > 0 && !Allies.ExitLocked &&
            !AchievementsManager.Instance.IsRevealing && !MainGameLoopMechanic.IsTutor;
        if (cleared) CheckLastHeart();
        SaveTurn();
        if (cleared && Campaign.IsBoss(_stage))
        {
            _ended = true;
            BossReturnAsync().Forget();
        }
    }

    private async UniTask BossReturnAsync()
    {
        BootStrap.EventBus.Raise(new CanNotAction());
        await UniTask.Delay(820, cancellationToken: destroyCancellationToken);
        await UniTask.WaitUntil(() => !_player.IsBusy && !AchievementsManager.Instance.IsRevealing,
            cancellationToken: destroyCancellationToken);
        CheckLastHeart();
        _changingFloor = true;
        _checkpoint.Stop();
        var income = Campaign.Return(_player, _stage);
        if (_stage == Campaign.Last)
        {
            _bag.gameObject.SetActive(false);
            _changingFloor = false;
            ShowResult(false, true, income, false);
            return;
        }
        ExitInMenu();
    }

    public void VisitHub()
    {
        if (!_ended || !_player || _player.XP > 0 || !Campaign.Unlocked)
        {
            return;
        }
        MenuManager.ReturnToHub = true;
        ExitInMenu();
    }

    public void ExitInMenu()
    {
        SaveTurn(true);
        _checkpoint?.Stop();
        _changingFloor = true;
        if (_ended && _stage == Campaign.Last && _player && _player.XP > 0)
        {
            BootStrap.GameInfoManager.Pack.Journey.LastBoss = 0;
            Expedition.Save();
        }
        DOTween.KillAll();
        BootStrap.LoadScene(0);
    }

    public void OnnAchivements()
    {
        BootStrap.Achivements.transform.SetAsLastSibling();
        AchievementsManager.Instance.UpdateUI();
        BootStrap.Achivements.transform.GetChild(0).gameObject.SetActive(true);
    }

}
