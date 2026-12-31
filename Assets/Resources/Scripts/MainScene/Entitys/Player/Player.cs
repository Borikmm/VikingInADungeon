using Cysharp.Threading.Tasks;
using UnityEngine;
using System.Linq;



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
public abstract partial class Player : BaseEntity, IEventReceiver<ChangePlayerMode>, IEventReceiver<EnemyDead>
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
    private int _shieldsPending;
    public bool IsBusy { get; private set; }
    internal bool ReadyForSave => _modsManager != null && _portrait;
    public bool CanUseItem => CanAction && !IsBusy && !Build.Skills.BonusStep && !IsTutor && _xp > 0 && !MSManager.MapHollow &&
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
        RunCheckpoint.DeferSave();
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
        while (_shieldsPending > 0 && _xp > 0 && GuardianShield.TryDrop(this, _spriteRenderer))
        {
            _shieldsPending--;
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
        bool roll = moving && ThisMapSell && BattleSkills.Distance(ThisMapSell, to) > 1;
        var origin = ThisMapSell;
        Build.Skills.BonusStep = false;
        await _modsManager.ModeNowAction(to);
        if (moving && this && !IsTutor && MainGameLoopMechanic.CanIter)
        {
            if (roll && Build.Skills.Spend(Feat.Roll))
            {
                BattleSkills.Roll(this);
            }
            await FieldEvents.AfterStepAsync(this);
            if (this && _xp > 0)
            {
                BattleSkills.AfterStep(this);
                if (Map.Deep != null) await Map.Deep.Step(origin);
            }
        }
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
        if (_xp > 0)
        {
            bool free = moving && Build.Step(!MSManager.MapHollow);
            if (free)
            {
                Build.Skills.HasRune = false;
            }
            CompleteAction(free || BattleSkills.ExtraStep(this));
        }
    }

    // A cry only relocates enemies. Do not start a turn, reset effects or advance SpeedManager.
    internal async UniTask BattleCryAsync()
    {
        if (!CanUseItem || !Build.CanCry || Map.Events == null) return;
        var origin = ThisMapSell;
        var free = Map.Presenter.GetNeighbors(origin)
            .Where(cell => cell.CanEnemyEnter && cell.Hollow && !cell.DroppedShield).ToList();
        var targets = Map.entitiesOnMap.OfType<Enemy>()
            .Where(e => e && e.IsAlife && e.ThisMapSell && e is not (DungeonBoss or ChainHound or HostileRoger))
            .Select(e => (enemy: e, distance: BattleSkills.Distance(origin, e.ThisMapSell)))
            .Where(pair => pair.distance > 1 && pair.distance <= RunBuild.CryRange(Build.AttackRank))
            .OrderBy(pair => pair.distance).ThenBy(pair => pair.enemy.ThisMapSell.Number)
            .Take(Mathf.Min(free.Count, RunBuild.CryTargets(Build.AttackRank))).ToArray();
        if (targets.Length == 0)
        {
            PickupEffect.Label(origin, TalentArt.Get("fury"), DataBook.Text("Field.NoTargets", "Нет цели"));
            return;
        }

        Build.CrySpent = true;
        BeginFreeSkill();
        try
        {
            BootStrap.MusicManager.PlaySound("Punch");
            foreach (var target in targets)
            {
                var enemy = target.enemy;
                var cell = free.OrderBy(c => BattleSkills.Distance(c, enemy.ThisMapSell)).ThenBy(c => c.Number).First();
                free.Remove(cell);
                Map.Presenter.ReserveMove(enemy.ThisMapSell, cell, enemy.gameObject);
                await enemy.MovePlayerAsync(cell);
                if (!this || !Map || !enemy || !cell) return;
                Map.Presenter.FinishMove(cell, enemy.gameObject);
                if (Build.AttackRank == 4) enemy.Stun();
            }
        }
        finally
        {
            FinishFreeSkill();
        }
    }

    internal async UniTask ThunderAsync(Enemy enemy)
    {
        BeginFreeSkill();
        try
        {
            BootStrap.MusicManager.PlaySound("Break");
            await BattleSkills.Damage(enemy, Build.Skills.Power(Feat.Thor), Feat.Thor);
        }
        finally
        {
            FinishFreeSkill();
        }
    }

    private void BeginFreeSkill()
    {
        IsBusy = true;
        BootStrap.EventBus.Raise(new CanNotAction());
        Map.Presenter.ClearPlayerMove();
        RefreshStatus();
    }

    private void FinishFreeSkill()
    {
        if (!this || !Map) return;
        IsBusy = false;
        BootStrap.EventBus.Raise(new CanAction());
        RedrawMayBeMove();
        RefreshStatus();
        RunCheckpoint.DeferSave();
    }

    internal void BeginFieldAction()
    {
        IsBusy = true;
        BootStrap.EventBus.Raise(new CanNotAction());
        BootStrap.EventBus.Raise(new NextIterAlways());
    }

    internal void CompleteFieldAction()
    {
        IsBusy = false;
        if (_xp > 0)
        {
            CompleteAction(false);
        }
    }

    public bool CheckSkipCycle()
    {
        if (Build.Skills.BonusStep && CanAction && !IsBusy)
        {
            Build.Skills.BonusStep = false;
            return CompleteAction(false);
        }
        if (!CanAction || IsBusy || _xp <= 0 || MSManager.MapHollow ||
            !AchievementsManager.Instance.CheckReward("SkipCycle"))
        {
            return true;
        }
        Build.Wait();
        BattleSkills.Waiting(this);
        if (Build.Path == HeroPath.Thrower && MSManager.PlayerAxe != null && this is PlayerViking viking)
        {
            var axe = MSManager.PlayerAxe;
            BattleSkills.Returning(this, axe.GetComponentInParent<MapCell>());
            viking.SetAxe(axe);
            AchievementsManager.Instance.AddProgress("ThrowerReturn", 1);
        }
        return CompleteAction(BattleSkills.ExtraStep(this));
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
        BootStrap.MusicManager.PlaySound("ExtraAction");
        if (!freeStep)
        {
            _doubleTurnBadge?.Announce();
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
        _shieldsPending = 0;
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

    private bool _swinging;
    private int _swingKills;

    internal void BeginSwing()
    {
        _swinging = true;
        _swingKills = 0;
    }

    internal void EndSwing()
    {
        _swinging = false;
        if (_swingKills > 0 && _xp > 0)
        {
            ApplyGrowth(_swingKills);
        }
        _swingKills = 0;
    }

    private void ApplyGrowth(int kills)
    {
        var skills = Build.Skills;
        int health = skills.GiantHealth;
        int damage = skills.HungerDamage;
        for (int i = 0; i < kills; i++)
        {
            skills.RecordKill();
        }
        if (skills.GiantHealth > health)
        {
            PlusMaxXP(skills.GiantHealth - health);
            SkillFX.Signal(this, Feat.Giant, "+" + (skills.GiantHealth - health));
        }
        if (skills.HungerDamage > damage)
        {
            SkillFX.Signal(this, Feat.Hunger, "+" + (skills.HungerDamage - damage));
        }
        RefreshStatus();
    }

    public void OnEvent(EnemyDead @event)
    {
        AchievementsManager.Instance.PathKill(Build.Path, HasAxe, Build.IsBossFloor);
        if (_xp > 0)
        {
            if (Build.Path == HeroPath.Berserker && (Build.Skills.Rank(Feat.Giant) > 0 || Build.Skills.Rank(Feat.Hunger) > 0))
            {
                if (_swinging) _swingKills++;
                else ApplyGrowth(1);
            }
            if (Build.Path == HeroPath.Guardian)
            {
                GuardianShield.Recall(this);
            }
            int heal = _healOnKill ? RunBuild.StrikeHeal : 0;
            _healOnKill = false;
            if (!IsTutor)
            {
                heal += Endless.KillRecovery(Campaign.CurrentFloor, Build.Path is HeroPath.Berserker or HeroPath.Scout);
            }
            if (heal > 0 && _xp < MaxHealth)
            {
                Heal(heal);
            }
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
        _shieldsPending = 0;
        Build.Descend(boss, NextBonus);
        if (!IsTutor && _xp > 0 && _xp < MaxHealth)
        {
            int restored = Endless.Recovery(Campaign.CurrentFloor, MaxHealth);
            if (restored > 0)
            {
                Heal(restored);
            }
        }
        if (Build.Path == HeroPath.Guardian)
        {
            GuardianShield.Equip(_spriteRenderer);
        }
        NextBonus = FloorBonus.None;
        _speedManager.StartFloor(Build.Path == HeroPath.Thrower ? Build.SupportRank : 0);
        if (_speedManager.Remaining > 0)
        {
            _doubleTurnBadge ??= new DoubleTurnBadge(_canvas);
        }
        RefreshStatus();
    }

    protected abstract void SetStartWeapon();

    public override async UniTask GetDamage(int damage, BaseEntity whoAttacked)
    {
        // Damage is applied synchronously before the hit flash yields. Other enemies can
        // strike during that flash, so remember this hit's actual loss immediately.
        int before = _xp;
        int shield = Build.ArmorPoints;
        var hit = GetDamage(damage);
        var enemy = whoAttacked as Enemy;
        bool blocked = enemy && shield > Build.ArmorPoints;
        var skills = Build.Skills;
        if (blocked && !enemy.Dented && skills.Spend(Feat.Dent))
        {
            enemy.Dented = true;
            SkillFX.Signal(enemy, Feat.Dent);
        }
        bool chime = enemy && _xp > 0 && Build.Path == HeroPath.Guardian &&
            (Build.BrokeWard || Build.LostWard && skills.Rank(Feat.Chime) >= 4) && skills.Spend(Feat.Chime);
        bool thorns = blocked && skills.Ready(Feat.Thorns) && enemy.ThisMapSell && ThisMapSell &&
            BattleSkills.Distance(enemy.ThisMapSell, ThisMapSell) == 1 && skills.Spend(Feat.Thorns);
        bool counter = enemy && Build.Reflection > 0 && _xp < before;
        await hit;
        if (!this || _xp <= 0 || !whoAttacked || !whoAttacked.IsAlife)
        {
            return;
        }
        if (thorns)
        {
            await BattleSkills.Damage(enemy, skills.Power(Feat.Thorns), Feat.Thorns);
        }
        if (!whoAttacked || !whoAttacked.IsAlife)
        {
            return;
        }
        if (chime)
        {
            await BattleSkills.Damage(enemy, Build.CounterBase + skills.Power(Feat.Chime), Feat.Chime);
        }
        if (counter && enemy && enemy.IsAlife)
        {
            await BattleSkills.HeroDamage(enemy, Build.Reflection);
        }
    }

    public override UniTask<bool> GetDamage(int damage) => ReceiveAsync(damage, true);

    internal UniTask<bool> TakeHazardAsync(int damage) => ReceiveAsync(damage, false);

    internal UniTask<bool> FallAsync() => ReceiveAsync(_xp, false, true);

    private async UniTask<bool> ReceiveAsync(int damage, bool enemyHit, bool fall = false)
    {
        if (_xp <= 0)
        {
            return true;
        }
        int block = Build.ArmorPoints;
        int guard = Build.Guard;
        int ward = Build.Ward;
        int runes = Build.ShieldRunes;
        var skills = Build.Skills;
        bool charged = skills.Charged;
        int grit = skills.GritPower;
        bool surrounded = skills.Ready(Feat.Crowd) && Map &&
            BattleSkills.Neighbors(this, ThisMapSell).Skip(1).Any();
        // Бездна обходит щиты, но не защиту до начала следующего хода.
        int loss = fall ? skills.Rescued ? 0 : _xp : Build.ApplyDefense(damage, surrounded, enemyHit);
        int absorbed = ward - Build.Ward;
        if (block > Build.ArmorPoints)
        {
            BootStrap.MusicManager.PlaySound("ShieldBlock");
        }
        if (absorbed > 0)
        {
            BootStrap.MusicManager.PlaySound("WardBreak");
            _playerXPBar.BreakWard(ward, Build.Ward);
        }
        int taken = 0;
        if (loss > 0)
        {
            if (fall)
            {
                _playerXPBar.LoseAllHearts();
            }
            else
            {
                _playerXPBar.GetDamage(loss);
            }
            int restored = _playerXPBar.XP == 0 && !IsTutor ? skills.Rescue(Campaign.CurrentFloor, MaxHealth) : 0;
            if (restored > 0)
            {
                _playerXPBar.Heal(restored);
                SkillFX.Signal(this, Feat.CheatDeath);
                RunCheckpoint.DeferSave();
            }
            taken = Mathf.Max(0, _xp - _playerXPBar.XP);
            _xp = _playerXPBar.XP;
        }
        if (fall)
        {
            CombatFloat.Damage(this, taken);
        }
        else if (damage > 0)
        {
            CombatFloat.Received(this, taken, absorbed, guard > Build.Guard, block > Build.ArmorPoints,
                runes > Build.ShieldRunes);
        }
        if (!charged && skills.Charged)
        {
            SkillFX.Signal(this, Feat.Charge);
        }
        // Only actual red hearts lost count, including a lethal hit reduced by the temple.
        skills.Wound(taken);
        if (skills.GritPower > grit)
        {
            SkillFX.Signal(this, Feat.Grit);
        }
        if (block > Build.ArmorPoints && (Build.ArmorPoints == 0 || Build.DropsEachBlock))
        {
            _shieldsPending++;
        }
        RefreshStatus();
        if (loss == 0)
        {
            return false;
        }
        if (taken > 0 && _xp > 0)
        {
            BattleSkills.Armor(this, Feat.Breath);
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
        _xp = this is PlayerArcher
            ? DataBook.Int("archer.health", _xpPlayer)
            : DataBook.Int("viking.health", _xpPlayer);
        if (!IsTutor)
        {
            _xp += Expedition.ExtraHealth;
            Build.WeaponPower = Expedition.AxePower;
            ChangeStartXP();
        }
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
            gameObject.AddComponent<SkillFX>().Init(this, _canvas);
        }
    }

    protected abstract void InitModsManager();

    public virtual void OnEvent(ChangePlayerMode @event)
    {
        if (Build.Skills.BonusStep && @event.Mode != PlayerMods.Move)
        {
            return;
        }
        if (Map)
        {
            FieldEvents.CancelAim(Map);
        }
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


    internal void Revive()
    {
        FullHeal();
        _isAlife = true;
        Map.Skip = false;
        RedrawMayBeMove();
        RefreshStatus();
        BootStrap.EventBus.Raise(new CanAction());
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
