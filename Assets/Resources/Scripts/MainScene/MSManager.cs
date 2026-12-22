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

    /// <summary>
    /// Текущий этаж
    /// </summary>
    protected int _stage = 1;
    public int BossStage = 20;
    /// <summary>
    /// Зачищенная ли карта (есть ли на ней враги)
    /// </summary>
    public static bool MapHollow;

    // Временная заглушка
    protected async virtual void Start()
    {
        InitManagers();
        GenerateMap();
        if (!AchievementsManager.Instance.CheckReward("SkipCycle"))
        {
            _skipButton.SetActive(false);
        }
        _player = SpawnPlayer();

        if (_randomAbbyss && AchievementsManager.Instance.CheckReward("Abbyss"))
        {
            ChangeParametresAbbyss();
        }

        if (_colAbbyss > 0)
            SpawnAbbys(_colAbbyss, _minColAbbyss, _maxColAbbyss);
        SpawnEnemys(_stage);

        await UnLightOverlay(1.5f);
        Register();
        rewardsManager.Init(_player);
        loop.InitPlayer(_player);
        //AchievementsManager.Instance.AddProgress("Test", 1);
    }

    private void ChangeParametresAbbyss()
    {
        _colAbbyss = Random.Range(3, 6);
        _minColAbbyss = Random.Range(7, 10);
        _maxColAbbyss = Random.Range(3, 6) + _minColAbbyss;
    }


    protected void InitManagers()
    {
        if (scoreManager!= null) scoreManager.Init(_skipButton);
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
    protected void RebuildLevel()
    {
        map.RedrawMap();
        SpawnPlayer();

        if (_randomAbbyss && AchievementsManager.Instance.CheckReward("Abbyss"))
        {
            ChangeParametresAbbyss();
        }

        if (_stage != BossStage)
            SpawnAbbys(_colAbbyss, _minColAbbyss, _maxColAbbyss);

        SpawnEnemys(_stage);

        if (_stage == 3)
        {
            if (!AchievementsManager.Instance.CheckReward("RewardsPanel"))
            {
                var randomPos = map.GetRandomWisdomPosition();
                map.SpawnEntityFromOPrefub("Scroll", randomPos);
            }
        }
    }
    protected void SpawnAbbys(int numberOfAbysses, int minAbyssSize, int maxAbyssSize)
    {
        map.SpawnAbbys(numberOfAbysses, minAbyssSize, maxAbyssSize);
    }

    /// <summary>
    /// Начать с самого начала
    /// </summary>
    public void ReloadLevel()
    {
        _stage = 1;
        scoreManager.ResetStage();

        if (PlayerAxe != null)
            ((PlayerViking)_player).SetAxe(PlayerAxe);

        RebuildLevel();
        _gameOverPanel.SetActive(false);
        _gameOverPanel.GetComponent<CanvasGroup>().alpha = 0f;


        _player.ResetPlayer();

        rewardsManager.ResetRewards();
    }
    protected void GenerateMap()
    {
        map.StartGenerate();
    }

    protected void SpawnEnemys(int col)
    {
        if (col == 1)
        {
            map.SpawnEnemys(1, EnemyType.warrior);
            //map.SpawnBoss();
            return;
        }
        if (col == BossStage)
        {
            map.SpawnBoss();
            return;
        }

        // Основное распределение по соотношению 4:2:1
        int col_warrior = (4 * col) / 7;
        int col_archer = (2 * col) / 7;
        int col_mage = (1 * col) / 7;

        // Корректируем остаток
        int totalSpawned = col_warrior + col_archer + col_mage;
        int remaining = col - totalSpawned;

        while (remaining > 0)
        {
            if (remaining > 0) { col_warrior++; remaining--; }
            if (remaining > 0) { col_archer++; remaining--; }
            if (remaining > 0) { col_mage++; remaining--; }
        }

        // Спавним врагов
        if (AchievementsManager.Instance.CheckAchievement("Stage5"))
        {
            map.SpawnEnemys(col_archer, EnemyType.archer);
        }
        else
        {
            col_warrior += col_archer;
        }

        if (AchievementsManager.Instance.CheckAchievement("Stage10"))
        {
            map.SpawnEnemys(col_mage, EnemyType.mag);
        }
        else
        {
            col_warrior += col_mage;
        }
        map.SpawnEnemys(col_warrior, EnemyType.warrior);

        if (col > 0)
        {
            MapHollow = false;
        }

    }


    /// <summary>
    /// Конец игры
    /// </summary>
    /// <param name="event"></param>
    public async void OnEvent(GameOver @event)
    {
        _gameOverPanel.SetActive(true);

        var group = _gameOverPanel.GetComponent<CanvasGroup>();

        await GameOverDelay(group);
    }


    private async UniTask GameOverDelay(CanvasGroup group)
    {
        var completionSource = new UniTaskCompletionSource();
        group
            .DOFade(1f, 2f)
            .OnComplete(() => completionSource.TrySetResult());

        await completionSource.Task;  // Ждём завершения анимации
    }

    public void OnEvent(NextLevel @event)
    {
        NextLevel();
    }
    private async UniTask LightOverlay()
    {
        _overlay.enabled = true;
        _overlay.DOFade(1, 0.6f);
        await UniTask.Delay(600);
    }

    private async UniTask UnLightOverlay()
    {
        _overlay.enabled = true;
        _overlay.DOFade(0, 0.8f);
        await UniTask.Delay(800);
        _overlay.enabled = false;
    }

    private async UniTask UnLightOverlay(float time)
    {
        _overlay.enabled = true;
        _overlay.DOFade(0, time);
        await UniTask.Delay(800);
        _overlay.enabled = false;
    }

    private async void NextLevel()
    {
        await LightOverlay();

        rewardsManager.gameObject.SetActive(false);
        _stage += 1;

        scoreManager.PlusStageScore();

        if (PlayerAxe != null)
            ((PlayerViking)_player).SetAxe(PlayerAxe);

        RebuildLevel();

        await UnLightOverlay();


        switch (_stage)
        {
            case 5:
                if (!AchievementsManager.Instance.CheckAchievement("Stage5"))
                {
                    AchievementsManager.Instance.AddProgress("Stage5", 1);
                    ((PlayerViking)_player).OnRangeAttack();
                }
                break;
            case 10:
                if (!AchievementsManager.Instance.CheckAchievement("Stage10"))
                {
                    AchievementsManager.Instance.AddProgress("Stage10", 1);
                }
                break;
            case 15:
                if (!AchievementsManager.Instance.CheckAchievement("Stage15"))
                {
                    AchievementsManager.Instance.AddProgress("Stage15", 1);
                }
                break;
            case 20:
                if (!AchievementsManager.Instance.CheckAchievement("Stage20"))
                {
                    AchievementsManager.Instance.AddProgress("Stage20", 1);
                }
                break;
        }

        map.Skip = false;
        EffectsManager.CanWinter = true;


        _player.NextStage();

    }

    public void OnEvent(GiveRewards @event)
    {
        if (_stage == BossStage)
        {
            scoreManager.Win();
            return;
        }


        if (AchievementsManager.Instance.CheckReward("RewardsPanel"))
        {
            rewardsManager.gameObject.SetActive(true);
            rewardsManager.SetRewards();
        }
        else
        {
            NextLevel();
        }
    }

    public void ExitInMenu()
    {
        DOTween.KillAll();
        BootStrap.LoadScene(0);
    }

    public void OnnAchivements()
    {
        BootStrap.Achivements.transform.GetChild(0).gameObject.SetActive(true);
    }

}
