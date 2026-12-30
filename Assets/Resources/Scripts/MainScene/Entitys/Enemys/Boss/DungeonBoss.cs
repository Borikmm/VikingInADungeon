using Cysharp.Threading.Tasks;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public enum StagesBoss
{
    Standart,
    Killer,
    Tank
}

public class DungeonBoss : Enemy
{
    internal static int Setting(string key, int first, int frost, int fire)
    {
        return Campaign.CurrentFloor switch
        {
            50 => DataBook.Int("frost." + key, frost),
            100 => DataBook.Int("fire." + key, fire),
            _ => DataBook.Int("boss." + key, first)
        };
    }

    internal static int MaxHealth => Setting("hp", 55, 135, 360);
    private static int ShieldThreshold => Setting("shield", 40, 90, 240);
    private static int KillerThreshold => Setting("fury", 15, 40, 120);
    private static int SplitThreshold => DataBook.Int("fire.split", 60);
    [SerializeField] private GameObject _UIPrefub;
    private GameObject _healthPanel;
    private Slider _xpSlider;
    private TMPro.TMP_Text _amount;
    private StagesManager _manager;
    private bool _shortCry;

    internal int HealthLimit => Split ? SplitThreshold / 2 : MaxHealth;
    internal int Phase => _manager.Phase;
    internal int Armor => _manager.Armor;
    internal BossTurn Turn { get; private set; }
    internal BossMotion Motion { get; private set; }
    internal string Role { get; private set; } = "";
    internal bool Split => Role.Length > 0;
    internal bool Active => this && Map && _isAlife && _xp > 0;
    internal DungeonBoss Partner => Map.entitiesOnMap.OfType<DungeonBoss>()
        .FirstOrDefault(other => other != this && other.Active);
    internal bool Follower => Role == "crown" && Partner;
    internal bool IsFinalDeath { get; private set; }

    internal void CaptureStage(EnemySnapshot saved)
    {
        saved.FightVersion = 1;
        saved.Role = Role;
        saved.Boss = Turn?.Copy() ?? new BossTurn();
        saved.FullHealth = HealthLimit;
        if (_manager == null) saved.Health = MaxHealth;
        saved.Phase = PhaseAt(saved.Health);
        saved.Armor = _manager?.Armor ?? 0;
    }

    internal static StagesBoss PhaseAt(int health)
    {
        if (health <= KillerThreshold) return StagesBoss.Killer;
        return health <= ShieldThreshold ? StagesBoss.Tank : StagesBoss.Standart;
    }

    internal static int MigrateHealth(int hp, int oldLimit, int newLimit) =>
        Mathf.Clamp((hp * newLimit + oldLimit - 1) / oldLimit, 1, newLimit);

    public override UniTask Action() => !Active || Follower ? UniTask.CompletedTask : _manager.Action();
    public override void Move(MapCell target) { }
    public void ChangeDamage(int damage) => _damage = damage;
    internal void RemoveArmor(int count) => _manager.RemoveArmor(count);
    internal void ShowPose() => Motion.Pose(Phase, Armor, Role);

    internal async UniTask Strike(string clip, MapCell target, int damage)
    {
        UniTask hit = UniTask.CompletedTask;
        await Motion.Play(clip, target, () => hit = Hit(damage));
        await hit;
    }

    internal UniTask Hit(int amount)
    {
        var hero = Active ? Map.Model.Player : null;
        return hero && hero.IsAlife && amount > 0 ? hero.GetDamage(amount, this) : UniTask.CompletedTask;
    }

    // The animation owns the transform. Commit the logical arrival once at contact,
    // before "Intercept" and before testing whether an announced attack can proceed.
    internal async UniTask Travel(string clip, MapCell destination, Action contact = null, int impact = 0)
    {
        var origin = ThisMapSell;
        var series = Turn;
        bool moving = destination && destination != origin && !Rooted;
        async UniTask Arrive()
        {
            if (!Active) return;
            if (moving) Map.MoveToCell(origin, destination, gameObject);
            contact?.Invoke();
            if (moving && ThisMapSell == destination) await BattleSkills.Approach(this);
            if (Active && Turn == series && impact > 0) await Hit(impact);
        }
        UniTask arrival = UniTask.CompletedTask;
        await Motion.Play(clip, destination, () => arrival = Arrive());
        await arrival;
    }

    internal UniTask StepCloser()
    {
        if (Rooted) return UniTask.CompletedTask;
        var target = Map.Presenter.NextStepToward(ThisMapSell, Map.GetPlayerCell());
        return target && target.CanEnemyEnter ? Travel("step", target) : UniTask.CompletedTask;
    }

    internal UniTask Ordinary(string ranged = null, int range = 2)
    {
        var hero = Map.GetPlayerCell();
        int distance = Allies.Distance(ThisMapSell, hero);
        if (distance == 1) return Strike("melee", hero, _damage);
        return ranged != null && distance >= range ? Strike(ranged, hero, _damage) : StepCloser();
    }

    public override async UniTask GetDamage(int damage, BaseEntity whoAttacked) => await GetDamage(damage);

    public override async UniTask<bool> GetDamage(int damage)
    {
        if (!Active || damage <= 0) return false;
        bool plated = Armor > 0;
        damage = _manager.Absorb(damage);
        if (damage == 0)
        {
            BootStrap.MusicManager.PlaySound("BossArmor");
            await Motion.Play(Armor == 0 ? "break" : "block");
            return false;
        }

        CombatFloat.Damage(this, Mathf.Min(_xp, damage));
        _xp = Mathf.Max(0, _xp - damage);
        if (_xp == 0)
        {
            await FinishDeath();
            return true;
        }

        int previous = Phase;
        _manager.UpdatePhase();
        BootStrap.MusicManager.PlaySound("BossArmor");
        BootStrap.MusicManager.PlaySound(_shortCry ? "BossPain" : "BossCry");
        _shortCry = !_shortCry;
        if (Campaign.CurrentFloor == 100 && !Split && _xp <= SplitThreshold)
        {
            await Divide(true);
            return false;
        }
        RefreshHealth();
        if (previous != Phase) await Motion.Play("phase", null, ShowPose);
        else await Motion.Play(plated && Armor == 0 ? "break" : "hurt");
        return false;
    }

    private async UniTask FinishDeath()
    {
        var survivor = Partner;
        IsFinalDeath = !survivor;
        Motion.Cancel();
        if (survivor) FireFight.LosePart(survivor);
        else BootStrap.MusicManager.PlaySound("BossFall");
        RefreshHealth();
        await Motion.Die(IsFinalDeath);
        if (this && Map) Dead();
    }

    protected override void Dead()
    {
        if (!_isAlife) return;
        if (IsFinalDeath) BootStrap.MusicManager.EndTheme(MusicManager.Theme.Siege);
        if (_healthPanel) Destroy(_healthPanel);
        base.Dead();
        if (IsFinalDeath) AchievementsManager.Instance.AddProgress("Finall", 1);
    }

    private void OnDestroy()
    {
        if (_healthPanel) Destroy(_healthPanel);
    }

    private async UniTask Divide(bool animate)
    {
        Motion.Cancel();
        Turn = new BossTurn();
        int crownHp = _xp / 2;
        var cell = crownHp > 0 ? BossBoard.CrownCell(this) : null;
        void Spawn()
        {
            if (!Active || Split) return;
            Role = "axe";
            _xp -= crownHp;
            ShowPose();
            if (cell)
            {
                var crown = (DungeonBoss)Map.EntitysManager.CreateEnemy(EnemyType.Boss);
                crown.RestoreState(new EnemySnapshot
                {
                    Type = EnemyType.Boss, Role = "crown", FightVersion = 1, Boss = Turn,
                    Health = crownHp, FullHealth = HealthLimit, Phase = StagesBoss.Killer, Cell = cell.Number
                });
                Map.SpawnEnemyOnCell(crown, cell.X, cell.Y);
                // A free extra attack can target it before Unity's next Start.
                crown.Start();
            }
            RefreshHealth();
            if (animate && cell) CombatFloat.BossHint(this, DataBook.Text("FireFight.Split", "Уничтожь обе части Владыки"));
        }
        if (animate) await Motion.Play("split", cell, Spawn);
        else Spawn();
    }

    protected override void Start()
    {
        if (_manager == null) base.Start();
    }

    protected override void InitEntity()
    {
        _enemyType = EnemyType.Boss;
        var saved = SavedState;
        Role = saved?.Role ?? "";
        _xp = saved?.Health ?? MaxHealth;
        if (saved is { FightVersion: 0 })
        {
            int oldLimit = Campaign.CurrentFloor switch { 50 => 86, 100 => 155, _ => 40 };
            _xp = MigrateHealth(_xp, oldLimit, MaxHealth);
        }
        var other = Split ? Partner : null;
        if (!other || other._manager == null) BootStrap.MusicManager.PlayTheme(MusicManager.Theme.Siege);
        Turn = other?.Turn ?? saved?.Boss ?? new BossTurn();
        Motion = BossMotion.Attach(this);
        _manager = new StagesManager(this);
        ShowPose();
        if (Campaign.CurrentFloor != 100) CreateBar();
        RefreshHealth();
        if (!Split && Campaign.CurrentFloor == 100 && _xp <= SplitThreshold) Divide(false).Forget();
        else if (saved != null) Turn.Present(this, true);
    }

    private void RefreshHealth()
    {
        if (Split)
        {
            int other = Partner?.XP ?? 0;
            if (Role == "axe") FireReport.Split(_xp, other);
            else FireReport.Split(other, _xp);
        }
        else if (Campaign.CurrentFloor == 100) FireReport.Lord(_xp, Phase);
        else if (_xpSlider)
        {
            _xpSlider.normalizedValue = (float)_xp / MaxHealth;
            _amount.text = $"{_xp} / {MaxHealth}";
        }
    }

    private void CreateBar()
    {
        _healthPanel = Instantiate(_UIPrefub, GameObject.Find("Canvas/BossReport").transform, false);
        _xpSlider = _healthPanel.GetComponentInChildren<Slider>();
        SagaHud.Place(_healthPanel.transform, .5f, .5f, 158, 26, 0, -17);
        SagaHud.Place(_xpSlider.transform, .5f, .5f, 152, 33);
        var track = _xpSlider.transform.Find("Background").GetComponent<Image>();
        track.color = new Color32(64, 21, 21, 255);
        var border = track.gameObject.AddComponent<Outline>();
        border.effectColor = new Color32(255, 190, 90, 255);
        border.effectDistance = new Vector2(2, -2);
        _xpSlider.fillRect.sizeDelta = Vector2.zero;
        _xpSlider.fillRect.GetComponent<Image>().color = new Color32(235, 62, 33, 255);
        foreach (var image in _healthPanel.GetComponentsInChildren<Image>())
        {
            image.raycastTarget = false;
        }
        _xpSlider.interactable = false;
        _xpSlider.normalizedValue = (float)_xp / MaxHealth;
        _amount = SagaHud.Text(_healthPanel.transform, $"{_xp} / {MaxHealth}", 20);
        _amount.font = SagaHud.Readable;
        _amount.fontStyle = TMPro.FontStyles.Bold;
        _amount.color = Color.white;
        _amount.raycastTarget = false;
        SagaHud.Place(_amount.transform, .5f, .5f, 142, 25);
    }
}
