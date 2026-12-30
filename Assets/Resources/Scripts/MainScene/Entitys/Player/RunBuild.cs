using System;

public enum HeroPath
{
    None, Berserker, Guardian, Thrower, Sniper, Scout
}

public enum FloorBonus
{
    None, Block, FreeStep, Strike
}

public enum PathTalent
{
    Attack, Support
}

public sealed partial class RunBuild
{
    public static int Capacity => DataBook.Int("archer.quiver", 5); // Вместимость колчана
    public static int RuneCapacity => DataBook.Int("rune.capacity", 2); // Максимум рун каждого вида
    public static int HeartChanceDenominator => DataBook.Int("crate.healOdds", 30); // Один шанс на это число ящиков, если герой ранен
    public static int PathDamage => DataBook.Int("path.weapon", 1); // Бонус оружия за выбор пути
    public static int BerserkerHealth => DataBook.Int("berserker.health", 3); // Бонус здоровья Берсерка
    public static int GuardianHealth => DataBook.Int("guardian.health", 2); // Бонус здоровья Стража
    public static int Counter => DataBook.Int("guardian.counter", 1); // Ответный удар Стража до талантов
    public static int CounterBoss => DataBook.Int("guardian.bossCounter", 2); // Ответный удар по боссу до талантов
    public static int AimDamage => DataBook.Int("sniper.aim", 4); // Бонус прицельного выстрела
    public static int ScoutSteps => DataBook.Int("scout.steps", 2); // Шагов до стрелы у Следопыта
    public static int StrikeDamage => DataBook.Int("reward.strike", 3); // Натиск, бонус к первой атаке
    public static int StrikeHeal => DataBook.Int("reward.strikeHeal", 1); // Натиск, лечение за первую победу
    public static int FloorWard => DataBook.Int("reward.ward", 2); // Оберег, синих сердец на этаж
    public static int WardUpgrades => DataBook.Int("reward.armorCap", 6); // Доспех, предел постоянных синих сердец
    public static int MaxDamageUpgrades => DataBook.Int("reward.edgeCap", 8); // Предел заточек
    public static int MaxHealthUpgrades => DataBook.Int("reward.heartCap", 10); // Предел закалок
    public int WeaponPower { get; set; }
    public static int CryTargets(int rank) => DataBook.Int("berserker.pull" + rank, rank == 1 ? 1 : 2);
    public static int CryRange(int rank) => DataBook.Int("berserker.range" + rank, rank <= 2 ? 2 : 3);
    public static int GuardReduction(int rank) => DataBook.Int("berserker.guard" + rank, Math.Max(1, rank - 1));
    public static int GuardHits(int rank) => rank <= 0 ? 0 :
        DataBook.Int("berserker.hits" + rank, rank == 1 ? 1 : rank == 4 ? 3 : 2);
    public static int ScoutBonus => DataBook.Int("scout.shot", 1); // Бонус Следопыта к выстрелу после шага за ранг
    public static int ReturnBonus => DataBook.Int("guardian.riposte", 1); // Бонус к ответному удару за ранг Отпора
    public static int ThrowBonus => DataBook.Int("thrower.throw", 1); // Бонус к броску за ранг Размаха
    public static int WaitArrows => DataBook.Int("archer.wait", 1); // Стрел за ожидание
    public static int Fist => DataBook.Int("viking.fist", 1); // Урон рукой без топора
    public static int RuneDamage => DataBook.Int("rune.power", 2); // Руна удара, бонус к атаке
    public static int RuneShield => DataBook.Int("rune.shield", 1); // Руна щита, поглощение за заряд

    public int WardLimit { get; set; } = 5;
    public int WardCapacity { get; private set; }
    public int Ward { get; private set; }
    public int BeerWard { get; private set; }

    internal void Drink()
    {
        Ward += 2 - BeerWard;
        BeerWard = 2;
    }
    public int ProtectedTurns { get; private set; }
    public int EmpoweredTurns { get; private set; }
    public int ExtraDamage { get; private set; }
    public bool DashReady { get; private set; }
    public event Action<string> SkillUsed;
    public bool IsArcher { get; set; }
    public HeroPath Path { get; private set; }
    public FloorBonus Bonus { get; private set; }
    private int? _arrows;
    public int Arrows
    {
        get => _arrows ?? Capacity;
        private set => _arrows = value;
    }
    public int DamageUpgrades { get; private set; }
    public int HealthUpgrades { get; private set; }
    public int AttackRank { get; private set; }
    public int SupportRank { get; private set; }
    public int FreeSteps { get; private set; }
    public int Guard { get; private set; }
    internal bool CrySpent { get; set; }
    internal bool CanCry => Path == HeroPath.Berserker && AttackRank > 0 && !CrySpent;
    public int AimedShots { get; private set; }
    private bool _afterStep;
    internal bool AfterStep => _afterStep;
    internal int OpeningShots { get; private set; }
    public int StrikeRunes { get; private set; }
    public int ShieldRunes { get; private set; }
    public bool IsAiming => AimedShots > 0;
    public int ArmorPoints { get; private set; }
    public static int ShieldUses => DataBook.Int("guardian.strength", 2);
    public static int ShieldBlock => DataBook.Int("guardian.block", 2);
    public static int AimCharges => DataBook.Int("sniper.shots", 1);
    public int MaxArmor => Path == HeroPath.Guardian
        ? (SupportRank > 0 ? ShieldUses : 1) + Skills.Power(Feat.Call) : 0;
    internal bool DropsEachBlock => Skills.Rank(Feat.Lure) > 0;
    internal bool FullBlock => Path == HeroPath.Guardian && SupportRank >= 3;
    public int BlockPower => Path == HeroPath.Guardian && SupportRank == 2 ? ShieldBlock : 1;
    public bool IsBossFloor { get; private set; }
    public int Steps { get; private set; }
    public bool CanShoot => Arrows > 0;
    internal int CounterBase => IsBossFloor ? CounterBoss : Counter;
    public int Reflection => Path == HeroPath.Guardian ? CounterBase + AttackRank * ReturnBonus : 0;
    internal bool LostWard { get; private set; }

    public RunSkills Skills { get; private set; } = new();
    internal int Incoming { get; private set; }
    internal int BeforeCrowd { get; private set; }
    internal int Prevented { get; private set; }
    internal bool BrokeWard { get; private set; }

    internal bool ExchangeRune(FloorObject spend)
    {
        if (spend == FloorObject.Power && StrikeRunes >= 2 && TryStoreRune(FloorObject.Shield))
        {
            StrikeRunes -= 2;
            return true;
        }
        if (spend == FloorObject.Shield && ShieldRunes >= 2 && TryStoreRune(FloorObject.Power))
        {
            ShieldRunes -= 2;
            return true;
        }
        return false;
    }

    internal void Restore(Descent run)
    {
        Skills = run.Skills?.Copy() ?? new RunSkills();
        AttackRank = Math.Clamp(run.Attack, 0, MaxRank(Path, PathTalent.Attack));
        SupportRank = Math.Clamp(run.Support, 0, MaxRank(Path, PathTalent.Support));
        // Save the actual number of cards, including all picks after the final boss.
        bool endless = run.Floor > Campaign.Last;
        DamageUpgrades = endless ? Math.Max(0, run.Damage) : Math.Clamp(run.Damage, 0, MaxDamageUpgrades);
        HealthUpgrades = endless ? Math.Max(0, run.Health) : Math.Clamp(run.Health, 0, MaxHealthUpgrades);
        BeerWard = Math.Clamp(run.BeerWard, 0, 2);
        WardCapacity = Math.Clamp(run.Armor, 0, Math.Min(WardLimit + HealthUpgrades + Skills.GiantHealth, WardUpgrades));
        StrikeRunes = Math.Clamp(run.PowerRunes, 0, RuneCapacity);
        ShieldRunes = Math.Clamp(run.ShieldRunes, 0, RuneCapacity);
    }

    public void AddArmor(int amount)
    {
        Ward = Math.Min(WardLimit + BeerWard, Ward + Math.Max(0, amount));
    }

    public void UpgradeArmor()
    {
        WardCapacity = Math.Min(Math.Min(WardLimit, WardUpgrades), WardCapacity + 1);
    }

    public void Protect(int turns)
    {
        ProtectedTurns += Math.Max(0, turns);
    }

    public void Empower(int turns, int amount)
    {
        if (turns <= 0 || amount <= 0)
        {
            return;
        }
        EmpoweredTurns += turns;
        ExtraDamage = amount;
    }

    // Only completed rounds count. This happens after the last enemy has resolved its hit.
    public void EndTurn()
    {
        Skills.Rescued = false;
        if (ProtectedTurns > 0)
        {
            ProtectedTurns--;
        }
        if (EmpoweredTurns > 0 && --EmpoweredTurns == 0)
        {
            ExtraDamage = 0;
        }
    }

    public void ToggleDash()
    {
        DashReady = Bonus == FloorBonus.FreeStep && !DashReady;
    }

    public void CancelDash()
    {
        DashReady = false;
    }

    public void Choose(HeroPath path)
    {
        if (Path == HeroPath.None)
        {
            Path = path;
            IsArcher = path is HeroPath.Sniper or HeroPath.Scout;
            ArmorPoints = MaxArmor;
        }
    }

    public bool RecoverShield()
    {
        if (Path != HeroPath.Guardian || ArmorPoints >= MaxArmor || (!DropsEachBlock && ArmorPoints != 0))
        {
            return false;
        }
        ArmorPoints = DropsEachBlock ? ArmorPoints + 1 : MaxArmor;
        SkillUsed?.Invoke("GuardianShield");
        return true;
    }

    public static int MaxRank(HeroPath path, PathTalent talent) =>
        (path, talent) switch
        {
            (HeroPath.Berserker, _) => 4,
            (HeroPath.Thrower, PathTalent.Support) => 4,
            (HeroPath.Guardian, PathTalent.Support) => 3,
            _ => 2
        };

    public bool CanUpgrade(PathTalent talent) => Path != HeroPath.None && (talent switch
    {
        PathTalent.Attack => AttackRank < MaxRank(Path, talent),
        PathTalent.Support => SupportRank < MaxRank(Path, talent),
        _ => false
    });

    public void Upgrade(PathTalent talent)
    {
        if (!CanUpgrade(talent))
        {
            return;
        }
        if (talent == PathTalent.Attack)
        {
            AttackRank++;
        }
        else
        {
            SupportRank++;
        }
        SkillUsed?.Invoke(Path + "Talent");
    }

    public FloorObject CrateContents(int roll, bool wounded)
    {
        if (wounded && roll == 0)
        {
            return FloorObject.Heart;
        }
        bool power = ShieldRunes == RuneCapacity || (roll % 2 == 0 && StrikeRunes < RuneCapacity);
        return power ? FloorObject.Power : FloorObject.Shield;
    }

    public bool TryStoreRune(FloorObject rune)
    {
        if (rune == FloorObject.Power && StrikeRunes < RuneCapacity)
        {
            StrikeRunes++;
            return true;
        }
        if (rune == FloorObject.Shield && ShieldRunes < RuneCapacity)
        {
            ShieldRunes++;
            return true;
        }
        return false;
    }

    public void UpgradeDamage()
    {
        if (Campaign.CurrentFloor > Campaign.Last || DamageUpgrades < MaxDamageUpgrades)
        {
            DamageUpgrades++;
        }
    }

    public void UpgradeHealth()
    {
        if (Campaign.CurrentFloor > Campaign.Last || HealthUpgrades < MaxHealthUpgrades)
        {
            HealthUpgrades++;
        }
    }

    public void Descend(bool boss, FloorBonus bonus)
    {
        Skills.OnFloor();
        Bonus = bonus;
        Ward = Math.Min(WardLimit, WardCapacity) + BeerWard;
        if (bonus == FloorBonus.Block)
        {
            AddArmor(FloorWard);
            Bonus = FloorBonus.None;
        }
        CancelDash();
        ArmorPoints = MaxArmor;
        IsBossFloor = boss;
        Guard = Path == HeroPath.Berserker ? GuardHits(SupportRank) : 0;
        CrySpent = false;
        AimedShots = Path == HeroPath.Sniper ? AttackRank * AimCharges : 0;
        OpeningShots = AimedShots;
        FreeSteps = Path == HeroPath.Scout ? SupportRank : 0;
        _afterStep = false;
        Steps = 0;
        int refill = DataBook.Int("archer.descent", 3); // Стрел на следующем этаже
        Arrows = boss ? Capacity : Math.Min(Capacity, Arrows + refill);
    }

    public void Wait()
    {
        CancelDash();
        _afterStep = false;
        if (Path == HeroPath.Sniper)
        {
            AimedShots = Math.Max(1, AimedShots);
        }
        Arrows = Math.Min(Capacity, Arrows + WaitArrows + (Path == HeroPath.Sniper ? SupportRank : 0));
    }

    public bool Step(bool inCombat)
    {
        if (!inCombat)
        {
            return false;
        }
        _afterStep = Path == HeroPath.Scout;
        if (_afterStep && ++Steps >= ScoutSteps)
        {
            Steps = 0;
            if (Arrows < Capacity)
            {
                Arrows++;
                SkillUsed?.Invoke("ScoutArrow");
            }
        }

        if (DashReady)
        {
            Bonus = FloorBonus.None;
            CancelDash();
            return true;
        }
        if (FreeSteps > 0)
        {
            FreeSteps--;
            return true;
        }
        return false;
    }

    internal HitPower MeleePreview(int power, bool armed) =>
        new(this, armed ? HitKind.Axe : IsArcher ? HitKind.Knife : HitKind.Fist, power);

    internal HitPower ThrowPreview(int power) => new(this, HitKind.Throw, power);

    public int PreviewAttack(int power, bool armed) => MeleePreview(power, armed).Total;

    public int PreviewThrow(int power) => ThrowPreview(power).Total;

    public int Throw(int power)
    {
        int damage = PreviewThrow(power);
        ConsumeAttackBonus();
        if (Path == HeroPath.Thrower)
        {
            SkillUsed?.Invoke("ThrowerHit");
        }
        return damage;
    }

    private int ArrowPower => IsBossFloor
        ? DataBook.Int("archer.bossDamage", 5) // Урон выстрела по боссу
        : DataBook.Int("archer.damage", 2); // Урон выстрела
    internal HitPower ShotPreview => new(this, HitKind.Shot, ArrowPower);
    public int ShotDamage => ShotPreview.Total;

    public bool TryShoot(out int damage)
    {
        damage = ShotDamage;
        if (!CanShoot)
        {
            return false;
        }
        Arrows--;
        if (IsAiming)
        {
            AimedShots--;
            OpeningShots = Math.Max(0, OpeningShots - 1);
            SkillUsed?.Invoke("SniperAim");
        }
        if (Path == HeroPath.Sniper)
        {
            SkillUsed?.Invoke("SniperShot");
        }
        if (_afterStep)
        {
            SkillUsed?.Invoke("ScoutShot");
        }
        ConsumeAttackBonus();
        return true;
    }

    public int Attack(int damage, bool armed)
    {
        int result = PreviewAttack(damage, armed);
        if (armed) Skills.GritPower = 0;
        if (armed || IsArcher)
        {
            ConsumeAttackBonus();
        }
        return result;
    }

    private void ConsumeAttackBonus()
    {
        _afterStep = false;
        if (StrikeRunes > 0)
        {
            StrikeRunes--;
        }
        if (Bonus == FloorBonus.Strike)
        {
            Bonus = FloorBonus.None;
        }
    }

    public int TakeHit(int damage) => ResolveHit(damage, false);

    internal int ResolveHit(int damage, bool surrounded) => ResolveLoss(damage, surrounded, true);

    internal int ResolveHazard(int damage, bool surrounded) => ResolveLoss(damage, surrounded, false);

    private int ResolveLoss(int damage, bool surrounded, bool enemyHit)
    {
        int loss = ApplyDefense(damage, surrounded, enemyHit);
        Skills.Wound(loss);
        return loss;
    }

    internal int ApplyDefense(int damage, bool surrounded, bool enemyHit)
    {
        BeforeCrowd = -1;
        Prevented = 0;
        LostWard = BrokeWard = false;
        Incoming = Math.Max(0, damage);
        if (damage <= 0 || ProtectedTurns > 0 || Skills.Rescued)
        {
            return 0;
        }
        if (Path == HeroPath.Berserker)
        {
            Incoming = damage * DataBook.Int("berserker.penalty", 2);
            damage = Incoming;
            if (enemyHit && Guard > 0)
            {
                damage = Math.Max(0, damage - GuardReduction(SupportRank));
                Guard--;
            }
            if (surrounded && damage > 0 && Skills.Spend(Feat.Crowd))
            {
                BeforeCrowd = damage;
                damage = Math.Max(0, damage - Skills.Power(Feat.Crowd));
            }
        }
        if (ArmorPoints > 0)
        {
            ArmorPoints--;
            damage = FullBlock ? 0 : Math.Max(0, damage - BlockPower);
            SkillUsed?.Invoke("GuardianBlock");
        }
        if (damage > 0 && ShieldRunes > 0)
        {
            ShieldRunes--;
            damage = Math.Max(0, damage - RuneShield);
        }
        if (damage > 0 && Skills.Covered)
        {
            Prevented = Math.Min(damage, Skills.Power(Feat.Cover));
            damage -= Prevented;
            Skills.Covered = false;
        }
        int absorbed = Math.Min(Ward, damage);
        damage -= absorbed;
        Ward -= absorbed;
        BeerWard = Math.Min(BeerWard, Ward);
        LostWard = absorbed > 0;
        BrokeWard = LostWard && Ward == 0;
        if (absorbed > 0 && !Skills.Charged)
        {
            Skills.Charged = Skills.Spend(Feat.Charge);
        }
        if (BrokeWard && !Skills.Covered)
        {
            Skills.Covered = Skills.Spend(Feat.Cover);
        }
        return damage;
    }
}
