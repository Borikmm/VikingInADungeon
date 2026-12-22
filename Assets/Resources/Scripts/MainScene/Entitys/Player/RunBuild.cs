using System;

public enum HeroPath
{
    None, Berserker, Guardian, Thrower, Sniper, Scout
}

public enum FloorBonus
{
    None, Block, FreeStep, Strike
}

public sealed class RunBuild
{
    public const int Capacity = 5;
    public const int RuneCapacity = 2;
    public const int HeartChanceDenominator = 30;
    public HeroPath Path { get; private set; }
    public FloorBonus Bonus { get; private set; }
    public int Arrows { get; private set; } = Capacity;
    public int DamageUpgrades { get; private set; }
    public int HealthUpgrades { get; private set; }
    public int StrikeRunes { get; private set; }
    public int ShieldRunes { get; private set; }
    public bool IsAiming { get; private set; }
    public int ArmorPoints { get; private set; }
    public bool IsBossFloor { get; private set; }
    public int Steps { get; private set; }
    public bool CanShoot => Arrows > 0;
    public int Reflection => Path == HeroPath.Guardian ? (IsBossFloor ? 2 : 1) : 0;

    public void Choose(HeroPath path)
    {
        if (Path == HeroPath.None)
        {
            Path = path;
            ArmorPoints = Path == HeroPath.Guardian ? 1 : 0;
        }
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
        ArmorPoints = Path == HeroPath.Guardian ? 1 : 0;
        IsBossFloor = boss;
        IsAiming = false;
        Steps = 0;
        Arrows = boss ? Capacity : Math.Min(Capacity, Arrows + 3);
    }

    public void Wait()
    {
        IsAiming = Path == HeroPath.Sniper;
        Arrows = Math.Min(Capacity, Arrows + 1);
    }

    public bool Step(bool inCombat)
    {
        if (Path == HeroPath.Scout && inCombat && ++Steps == 2)
        {
            Steps = 0;
            Arrows = Math.Min(Capacity, Arrows + 1);
        }

        if (Bonus != FloorBonus.FreeStep || !inCombat)
        {
            return false;
        }
        Bonus = FloorBonus.None;
        return true;
    }

    // The HUD and the actual hit use the same calculation. Only committing a hit spends charges.
    public int PreviewAttack(int power, bool armed)
    {
        int weapon = armed ? DamageUpgrades : 0;
        int rune = StrikeRunes > 0 ? 2 : 0;
        int bonus = Bonus == FloorBonus.Strike ? 3 : 0;
        return power + weapon + rune + bonus;
    }

    public int ShotDamage => CanShoot
        ? PreviewAttack(IsBossFloor ? 5 : 2, true) + (IsAiming ? 4 : 0)
        : 0;

    public bool TryShoot(out int damage)
    {
        damage = ShotDamage;
        if (!CanShoot)
        {
            return false;
        }
        Arrows--;
        ConsumeAttackBonus();
        IsAiming = false;
        return true;
    }

    public int Attack(int damage, bool armed)
    {
        int result = PreviewAttack(damage, armed);
        ConsumeAttackBonus();
        return result;
    }

    private void ConsumeAttackBonus()
    {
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
            damage *= 2;
        }
        if (ArmorPoints > 0)
        {
            ArmorPoints--;
            damage--;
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
        return damage;
    }
}
