using Cysharp.Threading.Tasks;
using UnityEngine;



public enum PlayerMods
{
    Idle,
    Move,
    SwordAttack,
    RangeAttack,
    SpartaAttack
}


/// <summary>
/// Базовый класс игрока. Содержит инфу общую для всех игроков, а также функционал.
/// </summary>
public abstract class Player : BaseEntity, IEventReceiver<ChangePlayerMode>, IEventReceiver<EnemyDead>
{
    [SerializeField] private int _xpPlayer;



    // XP bar
    [SerializeField] GameObject _playerXPBarPrefub;
    protected GameObject _xpBar;
    protected XPBar _playerXPBar;
    protected UnityEngine.UI.Image _portrait;


    // Control UI
    [SerializeField] protected GameObject _playerUI;

    protected PlayerUIManager _UIManager;

    // Менеджер режимов атаки
    protected PlayerModsManager _modsManager;


    // Модель игрока, которая содержит всякое
    protected PlayerModel _model;


    public PlayerModel Model => _model;
    internal bool HasAxe => this is PlayerViking && _model.IsHaveWeapon;
    internal int MeleePower => IsTutor ? _model.HandDamage : this is PlayerArcher
        ? Build.IsBossFloor ? DataBook.Int("archer.bossKnife", 2) // Урон ножа по боссу
            : DataBook.Int("archer.knife", 1) // Урон ножа
        : Build.IsBossFloor ? DataBook.Int("viking.bossMelee", 5) // Урон топора вблизи по боссу
            : DataBook.Int("viking.melee", 1); // Урон топора вблизи
    internal int ThrowPower => Build.IsBossFloor
        ? DataBook.Int("viking.bossThrow", 7) // Урон броска по боссу
        : DataBook.Int("viking.throw", 2); // Урон броска
    public RunBuild Build { get; private set; } = new();
    public int MaxHealth => _playerXPBar.StartXP;
    public FloorBonus NextBonus { get; set; }
    private bool _healOnKill;
    private bool _shieldPending;
    public bool IsBusy { get; private set; }
    public bool CanUseItem => CanAction && !IsBusy && !IsTutor && _xp > 0 && !MSManager.MapHollow &&
        Map && !Map.Presenter.ReadingStory && !AchievementsManager.Instance.IsRevealing && Time.timeScale > 0;

    public void EndItemTurn()
    {
        Build.CancelDash();
        CompleteAction(false);
    }

    public void ToggleDash()
    {
        if (!CanUseItem || Build.Bonus != FloorBonus.FreeStep)
        {
            return;
        }
        Build.ToggleDash();
        if (Build.DashReady)
        {
            BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
        }
        RefreshStatus();
    }

    public void ChoosePath(HeroPath path)
    {
        if (Build.Path != HeroPath.None)
        {
            return;
        }
        Build.SkillUsed += AchievementsManager.Instance.RecordSkill;
        Build.Choose(path);
        if (path == HeroPath.Berserker)
        {
            PlusMaxXP(RunBuild.BerserkerHealth);
            _model.RadiusAttack = 2;
        }
        else if (path == HeroPath.Guardian)
        {
            PlusMaxXP(RunBuild.GuardianHealth);
        }
        else if (path == HeroPath.Thrower)
        {
            _model.RangeAttack = 2.4f;
        }
        if (this is PlayerViking viking)
        {
            viking.RefreshPath();
        }
        else if (this is PlayerArcher)
        {
            SagaArt.FitArcher(_spriteRenderer, path);
            _portrait.sprite = HubArt.Portrait(path, true, Expedition.Skin?.Tier ?? 0);
        }
        if (Map.TryGetComponent<RunGuidance>(out var guidance))
        {
            guidance.RefreshClass();
        }
        RefreshStatus();
    }

    public void RefreshStatus()
    {
        if (_shieldPending && _xp > 0)
        {
            _shieldPending = !GuardianShield.TryDrop(this, _spriteRenderer);
        }
        _playerXPBar.DisplayWard(Build.Ward, Build.WardCapacity);
        _UIManager.Refresh(this);
        _doubleTurnBadge?.Refresh(_speedManager);
    }

    // Canvas чтобы просто спавнить UI
    private Transform _canvas;


    // Механика скорости игрока и двойного хода
    private SpeedManager _speedManager;
    private DoubleTurnBadge _doubleTurnBadge;



    [HideInInspector] public PlayerSkillsManager SkillsManager;
    [HideInInspector] public EffectsReloadingManager EffectsReloadManager;



    public PlayerMode ModeNow => _modsManager.PlayerModeNow;



    [HideInInspector] public bool IsTutor = false;


    /// <summary>
    /// Переменная говорит, можно ли игроку сменять режим атаки сейчас
    /// </summary>
    public bool CanAction = true;


    public void RedrawMayBeMove()
    {
        _modsManager.RedrawModeAction();
    }


    public void InfinityAction()
    {
        if (CanAction && _modsManager != null)
        {
            _modsManager.InfinityAction();
        }
    }


    public void SetArmorToHP(int value)
    {
        _model.Armor = value;
        _playerXPBar.Armor = value;
        _playerXPBar.SetHeartArmor(value);
    }

    public void DeleteUI()
    {
        Destroy(_playerUI);
    }


    public void AddSpeed(int col)
    {
        _speedManager.AddSpeed(col);

        _model.Speed = _speedManager.Speed;

        _doubleTurnBadge ??= new DoubleTurnBadge(_canvas);
        _doubleTurnBadge.Refresh(_speedManager);


    }

    public void AddDamage(int value)
    {
        _model.HandDamage += value;
        _model.BaseHandDamage += value;
        _model.RangeDamage += value;
    }

    public void AddAttackRange(int col)
    {
        _model.RadiusAttack += col;
    }

    public void ChangeArmor(int value)
    {
        _model.Armor += value;

        // Меняем армор у xpBar
        _playerXPBar.Armor = _model.Armor;
    }



    /// <summary>
    /// Когда игрок нажал на зеленую клетку, то отправляем ее текущему моду чтобы он ее обработал
    /// </summary>
    /// <param name="to"></param>
    public async UniTask ActionFromMode(MapCell to)
    {
        // Это событие нужно для сброса Ragemode
        if (IsBusy || _xp <= 0)
        {
            return;
        }
        IsBusy = true;
        BootStrap.EventBus.Raise(new CanNotAction());
        BootStrap.EventBus.Raise(new NextIterAlways());
        bool moving = ModeNow is PlayerVikingMoveMode || ModeNow is PlayerArcherMoveMode;
        await _modsManager.ModeNowAction(to);
        if (!this)
        {
            return;
        }
        IsBusy = false;
        if (!MainGameLoopMechanic.CanIter)
        {
            MainGameLoopMechanic.CanIter = true;
            return;
        }
        CompleteAction(moving && Build.Step(!MSManager.MapHollow));
    }

    public bool CheckSkipCycle()
    {
        if (!CanAction || IsBusy || _xp <= 0 || MSManager.MapHollow ||
            !AchievementsManager.Instance.CheckReward("SkipCycle"))
        {
            return true;
        }
        Build.Wait();
        if (Build.Path == HeroPath.Thrower && MSManager.PlayerAxe != null && this is PlayerViking viking)
        {
            viking.SetAxe(MSManager.PlayerAxe);
            AchievementsManager.Instance.AddProgress("ThrowerReturn", 1);
        }
        return CompleteAction(false);
    }

    private bool CompleteAction(bool freeStep)
    {
        bool continueTurn = freeStep || (!MSManager.MapHollow && _speedManager.CheckDoubleMove());
        RefreshStatus();
        if (!continueTurn)
        {
            NextIter();
            return false;
        }
        _modsManager.RedrawModeAction();
        BootStrap.EventBus.Raise(new CanAction());
        return true;
    }

    protected virtual void NextIter()
    {
        BootStrap.EventBus.Raise(new NextIter());
    }


    public void RedrawModeAction()
    {
        _modsManager.RedrawModeAction();
    }

    protected override void Dead()
    {
        _isAlife = false;
        BootStrap.EventBus.Raise(new GameOver());
    }

    public virtual void SetIsTutor()
    {
        IsTutor = true;
    }

    public virtual void ResetPlayer()
    {
        _shieldPending = false;
        Build = new RunBuild { IsArcher = this is PlayerArcher };
        NextBonus = FloorBonus.None;
        _model.ResetModel();

        _playerXPBar.ResetInit();

        SetInitialStats();


        _speedManager.Init(0);

        _playerXPBar.Armor = _model.Armor;
        _playerXPBar.SetXp(_xp);
        


        // Тут лучше сделать выключение всех скилов или вообще сброс менеджера
        SkillsManager.OffSkill(SkillsMap.VikingDefense);

        _doubleTurnBadge?.Refresh(_speedManager);
    }

    /// <summary>
    /// Что делать при переходе на следующий этаж
    /// </summary>
    public void OnEvent(EnemyDead @event)
    {
        AchievementsManager.Instance.PathKill(Build.Path, HasAxe, Build.IsBossFloor);
        if (_healOnKill && _xp > 0)
        {
            _healOnKill = false;
            Heal(RunBuild.StrikeHeal);
        }
        if (this is PlayerArcher)
        {
            AchievementsManager.Instance.AddProgress("ArcherKnife", 1);
            ((ArcherUIManager)_UIManager).MeeleAttackButton.gameObject.SetActive(
                AchievementsManager.Instance.CheckAchievement("ArcherKnife"));
        }
    }

    public void NextStage(bool boss)
    {
        _healOnKill = NextBonus == FloorBonus.Strike;
        _shieldPending = false;
        Build.Descend(boss, NextBonus);
        if (Build.Path == HeroPath.Guardian)
        {
            GuardianShield.Equip(_spriteRenderer);
        }
        NextBonus = FloorBonus.None;
        _speedManager.ResetRemain();
        RefreshStatus();
    }

    protected abstract void SetStartWeapon();

    public override async UniTask GetDamage(int damage, BaseEntity whoAttacked)
    {
        // Damage is applied synchronously before the hit flash yields. Other enemies can
        // strike during that flash, so remember this hit's actual loss immediately.
        int before = _xp;
        var hit = GetDamage(damage);
        bool counter = Build.Reflection > 0 && _xp < before;
        await hit;
        if (this && _xp > 0 && counter && whoAttacked && whoAttacked.IsAlife)
        {
            await whoAttacked.GetDamage(Build.Reflection);
        }
    }

    public override async UniTask<bool> GetDamage(int damage)
    {
        if (_xp <= 0)
        {
            return true;
        }
        int block = Build.ArmorPoints;
        int loss = Build.TakeHit(damage);
        if (block > 0 && Build.ArmorPoints == 0 && loss < _xp && Build.Path == HeroPath.Guardian)
        {
            _shieldPending = true;
        }
        RefreshStatus();
        if (loss == 0)
        {
            return false;
        }
        _playerXPBar.GetDamage(loss);
        int taken = _xp - _playerXPBar.XP;
        _xp = _playerXPBar.XP;
        if (taken > 0)
        {
            CombatFloat.Damage(this, taken);
        }
        if (taken > 0 && _xp > 0)
        {
            BootStrap.MusicManager.PlaySound("Hurt");
        }
        var achievements = AchievementsManager.Instance;
        achievements.AddProgress("Get50Damage", taken);
        achievements.AddProgress("Get100Damage", taken);
        if (_xp <= 0)
        {
            Dead();
            return true;
        }
        await GetDamageAnimation(0.15f);
        return false;
    }

    public virtual void InitPlayer()
    {
        Build.IsArcher = this is PlayerArcher;
        _canvas = GameObject.Find("Canvas").transform;
        SpawnXPBar();
        SpawnPlayerUI();
        InitModel();
        InitUIManager();

        _speedManager = new SpeedManager();
        _speedManager.Init(_model.Speed);
    }

    protected abstract void InitUIManager();

    private void SpawnPlayerUI()
    {
        _playerUI = Instantiate(_playerUI);
        _playerUI.transform.SetParent(_canvas, false);
        _playerUI.transform.SetAsFirstSibling();

        SkillsManager = _playerUI.GetComponentInChildren<PlayerSkillsManager>();
        SkillsManager.Init(this);


        EffectsReloadManager = _playerUI.GetComponentInChildren<EffectsReloadingManager>();
    }


    protected abstract void InitModel();


    protected abstract void ChangeStartXP();


    private void SetInitialStats()
    {
        _xp = _xpPlayer;
        if (!IsTutor)
        {
            _xp = this is PlayerArcher
                ? DataBook.Int("archer.health", 4) // Начальное здоровье Лучника
                : DataBook.Int("viking.health", 5); // Начальное здоровье Викинга
            _xp += Expedition.ExtraHealth;
            Build.WeaponPower = Expedition.AxePower;
        }
        ChangeStartXP();
        Build.WardLimit = _xp;
    }

    protected override void InitEntity()
    {
        SetInitialStats();

        _playerXPBar.Armor = _model.Armor;
        _playerXPBar.SetXp(_xp);


        BootStrap.EventBus.Register(this as IEventReceiver<ChangePlayerMode>);

        BootStrap.EventBus.Register(this as IEventReceiver<EnemyDead>);
        InitModsManager();
        _UIManager.Arrange(this);
        _portrait = SagaHud.Health(_playerXPBar, this);
        if (!IsTutor && Map.TryGetComponent<RunGuidance>(out var guidance))
        {
            guidance.Init(Map, this, _portrait);
            Campaign.RestoreHero(this);
        }
    }

    protected abstract void InitModsManager();

    public virtual void OnEvent(ChangePlayerMode @event)
    {
        if (@event.Mode != PlayerMods.Move && Build.DashReady)
        {
            Build.CancelDash();
            RefreshStatus();
        }
        _modsManager.ChangeMode(@event.Mode);
        _UIManager.MarkSelection();
    }

    private void SpawnXPBar()
    {
        _xpBar = Instantiate(_playerXPBarPrefub);
        _xpBar.transform.SetParent(_canvas, false);

        _playerXPBar = _xpBar.GetComponent<XPBar>();

        _xpBar.transform.SetAsFirstSibling();
    }


    public void PlusMaxXP(int col)
    {
        _xp += col;
        _playerXPBar.PlusMaxXP(col);
        Build.WardLimit = MaxHealth;
    }


    public void FullHeal()
    {
        _playerXPBar.Heal(MaxHealth);
        _xp = _playerXPBar.StartXP;
    }

    public void Heal(int col)
    {
        _playerXPBar.Heal(col);
        if (_playerXPBar.XP > _xp)
        {
            BootStrap.MusicManager.PlaySound("Heal");
        }
        _xp = _playerXPBar.XP;
    }


    
}
