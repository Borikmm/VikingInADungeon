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
    public HeroPath Path { get; private set; }
    public FloorBonus Bonus { get; private set; }
    public int Arrows { get; private set; } = Capacity;
    public int DamageUpgrades { get; private set; }
    public int HealthUpgrades { get; private set; }
    public bool IsAiming { get; private set; }
    public bool IsGuarding { get; private set; }
    public int Steps { get; private set; }
    public bool CanShoot => Arrows > 0;
    public int Reflection => Path == HeroPath.Guardian ? 2 : 0;

    public void Choose(HeroPath path)
    {
        if (Path == HeroPath.None)
        {
            Path = path;
        }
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
        IsGuarding = false;
        IsAiming = false;
        Steps = 0;
        Arrows = boss ? Capacity : Math.Min(Capacity, Arrows + 2);
    }

    public void Wait()
    {
        IsGuarding = Path == HeroPath.Guardian;
        IsAiming = Path == HeroPath.Sniper;
        Arrows = Math.Min(Capacity, Arrows + 1);
    }

    public bool Step(bool inCombat)
    {
        IsGuarding = false;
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

    public bool TryShoot(out int damage)
    {
        damage = 0;
        if (!CanShoot)
        {
            return false;
        }
        Arrows--;
        damage = Attack(5, true) + (IsAiming ? 4 : 0);
        IsAiming = false;
        return true;
    }

    public int Attack(int damage, bool armed)
    {
        IsGuarding = false;
        int extra = armed ? DamageUpgrades : 0;
        if (Bonus == FloorBonus.Strike)
        {
            Bonus = FloorBonus.None;
            extra += 3;
        }
        return damage + extra;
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
        if (IsGuarding)
        {
            IsGuarding = false;
            damage--;
        }
        if (damage > 0 && Bonus == FloorBonus.Block)
        {
            Bonus = FloorBonus.None;
            damage--;
        }
        return damage;
    }
}
