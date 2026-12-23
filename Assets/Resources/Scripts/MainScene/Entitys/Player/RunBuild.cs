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

public sealed class RunBuild
{
    public const int Capacity = 5;
    public const int RuneCapacity = 2;
    public const int HeartChanceDenominator = 30;
    public event Action<string> SkillUsed;
    public bool IsArcher { get; set; }
    public HeroPath Path { get; private set; }
    public FloorBonus Bonus { get; private set; }
    public int Arrows { get; private set; } = Capacity;
    public int DamageUpgrades { get; private set; }
    public int HealthUpgrades { get; private set; }
    public int AttackRank { get; private set; }
    public int SupportRank { get; private set; }
    public int FreeSteps { get; private set; }
    public int Guard { get; private set; }
    public int Fury { get; private set; }
    public int AimedShots { get; private set; }
    private bool _afterStep;
    public int StrikeRunes { get; private set; }
    public int ShieldRunes { get; private set; }
    public bool IsAiming => AimedShots > 0;
    public int ArmorPoints { get; private set; }
    public int MaxArmor => Path == HeroPath.Guardian ? (SupportRank > 0 ? 2 : 1) : 0;
    public int BlockPower => Path == HeroPath.Guardian && SupportRank == 2 ? 2 : 1;
    public bool IsBossFloor { get; private set; }
    public int Steps { get; private set; }
    public bool CanShoot => Arrows > 0;
    public int Reflection => Path == HeroPath.Guardian ? (IsBossFloor ? 2 : 1) + AttackRank : 0;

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
        if (Path != HeroPath.Guardian || ArmorPoints != 0)
        {
            return false;
        }
        ArmorPoints = MaxArmor;
        SkillUsed?.Invoke("GuardianShield");
        return true;
    }

    public bool CanUpgrade(PathTalent talent) => Path != HeroPath.None && (talent switch
    {
        PathTalent.Attack => AttackRank < 2,
        PathTalent.Support => SupportRank < 2,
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
        DamageUpgrades = Math.Min(2, DamageUpgrades + 1);
    }

    public void UpgradeHealth()
    {
        HealthUpgrades = Math.Min(2, HealthUpgrades + 1);
    }

    public void Descend(bool boss, FloorBonus bonus)
    {
        Bonus = bonus;
        ArmorPoints = MaxArmor;
        IsBossFloor = boss;
        Guard = Path == HeroPath.Berserker ? SupportRank : 0;
        Fury = 0;
        AimedShots = Path == HeroPath.Sniper ? AttackRank : 0;
        FreeSteps = Path is HeroPath.Thrower or HeroPath.Scout ? SupportRank : 0;
        _afterStep = false;
        Steps = 0;
        Arrows = boss ? Capacity : Math.Min(Capacity, Arrows + 3);
    }

    public void Wait()
    {
        _afterStep = false;
        if (Path == HeroPath.Sniper)
        {
            AimedShots = Math.Max(1, AimedShots);
        }
        Arrows = Math.Min(Capacity, Arrows + 1 + (Path == HeroPath.Sniper ? SupportRank : 0));
    }

    public bool Step(bool inCombat)
    {
        if (!inCombat)
        {
            return false;
        }
        _afterStep = Path == HeroPath.Scout;
        if (_afterStep && ++Steps == 2)
        {
            Steps = 0;
            if (Arrows < Capacity)
            {
                Arrows++;
                SkillUsed?.Invoke("ScoutArrow");
            }
        }

        if (FreeSteps > 0)
        {
            FreeSteps--;
            return true;
        }
        if (Bonus != FloorBonus.FreeStep)
        {
            return false;
        }
        Bonus = FloorBonus.None;
        return true;
    }

    // The HUD and the actual hit use the same calculation. Only committing a hit spends charges.
    public int PreviewAttack(int power, bool armed)
    {
        if (!armed && !IsArcher)
        {
            return 1;
        }
        int weapon = armed ? DamageUpgrades + (Path == HeroPath.None ? 0 : 1) + Fury : 0;
        int rune = StrikeRunes > 0 ? 2 : 0;
        int bonus = Bonus == FloorBonus.Strike ? 3 : 0;
        return power + weapon + rune + bonus;
    }

    public int PreviewThrow(int power) => PreviewAttack(power, true) + (Path == HeroPath.Thrower ? AttackRank : 0);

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

    public int ShotDamage => CanShoot
        ? PreviewAttack(IsBossFloor ? 5 : 2, true) + (IsAiming ? 4 : 0) + (_afterStep ? AttackRank : 0)
        : 0;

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
        if (armed || IsArcher)
        {
            ConsumeAttackBonus();
        }
        return result;
    }

    private void ConsumeAttackBonus()
    {
        _afterStep = false;
        Fury = 0;
        if (StrikeRunes > 0)
        {
            StrikeRunes--;
        }
        if (Bonus == FloorBonus.Strike)
        {
            Bonus = FloorBonus.None;
        }
    }

    public int TakeHit(int damage)
    {
        if (damage <= 0)
        {
            return 0;
        }
        if (Path == HeroPath.Berserker)
        {
            damage = Math.Max(0, damage * 2 - Guard);
            Guard = 0;
        }
        if (ArmorPoints > 0)
        {
            ArmorPoints--;
            damage = Math.Max(0, damage - BlockPower);
            SkillUsed?.Invoke("GuardianBlock");
        }
        if (damage > 0 && Bonus == FloorBonus.Block)
        {
            Bonus = FloorBonus.None;
            damage--;
        }
        if (damage > 0 && ShieldRunes > 0)
        {
            ShieldRunes--;
            damage--;
        }
        if (Path == HeroPath.Berserker && damage > 0)
        {
            Fury = AttackRank;
        }
        return damage;
    }
}
