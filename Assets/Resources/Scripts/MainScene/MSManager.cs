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
            if (_stage == 1)
            {
                BootStrap.MusicManager.PlaySound("Depart");
            }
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
        if (!_ended && _bag)
        {
            ExpeditionBar.ConfirmRestart(_gameOverPanel.transform.parent, () =>
            {
                if (_ended || _changingFloor) return;
                _ended = true;
                var pause = _gameOverPanel.transform.parent.Find("PausePanel");
                if (pause) pause.gameObject.SetActive(false);
                BootStrap.EventBus.Raise(new CanNotAction());
                map.Presenter.ClearPlayerMove();
                Settle(restart: true);
            });
            return;
        }

        // Retry on the result screen must never settle the same expedition twice.
        _changingFloor = true;
        if (_ended && AchievementsManager.Instance.CheckReward("PlayerArcher"))
        {
            MenuManager.ChooseHeroAfterDefeat = true;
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
        DungeonDecor.SetArena(map, floor);
        if (floor == 50) Glaciers.Place(map);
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
            BootStrap.GameInfoManager.Pack.Stats.Revivals++;
            BootStrap.GameInfoManager.Pack.Journey.Revived = true;
            Expedition.Save();
            _ended = false;
            _player.Revive();
            SaveTurn(true);
        }, () => Settle());
    }

    private void Settle(bool restart = false)
    {
        _checkpoint?.Stop();
        bool won = !restart && _player.XP > 0;
        string outcome = won ? null : ExpeditionBar.LossSummary();
        var income = Campaign.End(!won, restart);
        _bag.gameObject.SetActive(false);
        if (_player.XP <= 0)
        {
            var music = BootStrap.MusicManager;
            music.BeginDefeat();
            HeroFall.Play(_player).OnComplete(() =>
            {
                if (!this || !music || music != BootStrap.MusicManager) return;
                ShowResult(won, income, outcome);
            });
            return;
        }
        ShowResult(won, income, outcome);
    }

    private void ShowResult(bool won, RunIncome income, string outcome = null)
    {
        _gameOverPanel.transform.SetAsLastSibling();
        _gameOverPanel.SetActive(true);
        ExpeditionBar.Finish(_gameOverPanel.transform, _stage, income, outcome, won ? this : null);
        var group = _gameOverPanel.GetComponent<CanvasGroup>();
        group.DOFade(1, 0.25f).SetLink(_gameOverPanel);
    }

    public void OnEvent(NextLevel @event)
    {
        if (!_changingFloor && !_ended && !Allies.ExitLocked && !Campaign.IsBoss(_stage))
        {
            NextLevelAsync().Forget();
        }
    }

    private async UniTask NextLevelAsync()
    {
        _changingFloor = true;
        BootStrap.EventBus.Raise(new CanNotAction());
        _overlay.gameObject.SetActive(true);
        _overlay.enabled = true;
        _overlay.color = new Color(0, 0, 0, 0);
        await _overlay.DOFade(1, 0.18f).SetLink(gameObject).AsyncWaitForCompletion();
        if (!this)
        {
            return;
        }
        AchievementsManager.Instance.ClearNotifications();
        _choosing = false;
        _stage++;
        Campaign.CurrentFloor = _stage;
        scoreManager.PlusStageScore();
        if (_stage % 5 == 0)
        {
            AchievementsManager.Instance.AddProgress("Stage" + _stage, 1);
        }

        RebuildLevel();
        _player.NextStage(Campaign.IsBoss(_stage));
        DeepBattle.Enter(map, _stage);
        map.Skip = false;
        EffectsManager.CanWinter = true;
        await _overlay.DOFade(0, 0.18f).SetLink(gameObject).AsyncWaitForCompletion();
        if (!this)
        {
            return;
        }
        _overlay.gameObject.SetActive(false);
        if (_stage == RunFloors.ThrowFloor && _player is PlayerViking viking)
        {
            await UnlockThrowAsync(viking);
            if (!this) return;
        }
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
        if (_stage == 4)
        {
            BeginPathChoiceAsync().Forget();
            return;
        }
        ShowRewards();
    }

    private async UniTask UnlockThrowAsync(PlayerViking viking)
    {
        var progress = AchievementsManager.Instance;
        if (progress.CheckReward("AxeRangeAttack")) return;
        progress.AddProgress("Stage4", 1);
        viking.OnRangeAttack();
        if (!progress.CheckReward("AxeRangeAttack")) return;

        await UniTask.WaitUntil(() => !progress || !progress.IsRevealing,
            cancellationToken: destroyCancellationToken);
        if (this && progress && !_ended) await _guidance.TeachThrowAsync();
    }

    private async UniTask BeginPathChoiceAsync()
    {
        _unlocking = true;
        var progress = AchievementsManager.Instance;
        progress.AddProgress("RewardScroll", 1);
        if (progress.IsRevealing)
        {
            await UniTask.WaitUntil(() => !progress || !progress.IsRevealing,
                cancellationToken: destroyCancellationToken);
        }
        _unlocking = false;
        if (this && progress && !_ended && !_changingFloor && _stage == 4)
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
            // Older saves can have an unfinished opening draw over a live board.
            // Descent already contains the accepted cards. Only a cleared floor can offer a reward.
            if (saved.Choosing && saved.Cleared)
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
#if UNITY_EDITOR || VIKING_PLAYTEST
        if (DeveloperMode.Enabled)
        {
            DeveloperMode.TryWin(map, _player);
        }
#endif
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
            ShowResult(true, income);
            return;
        }
        ExitInMenu();
    }

    internal void ResolveVictory(bool keepPlaying)
    {
        var journey = BootStrap.GameInfoManager.Pack.Journey;
        if (_changingFloor || !_ended || journey.LastBoss != Campaign.Last) return;
        _changingFloor = true;
        if (keepPlaying)
        {
            journey.LastBoss = 0;
            journey.VictoryPage = 0;
            Expedition.Save();
            DOTween.KillAll();
            BootStrap.LoadScene(1);
            return;
        }
        Campaign.FinishVictory();
        MenuManager.ReturnToHub = true;
        ExitInMenu();
    }

    public void VisitHub()
    {
        if (!_ended || _changingFloor || !_gameOverPanel.activeSelf || !Campaign.Unlocked)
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
