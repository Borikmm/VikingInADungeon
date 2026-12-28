internal enum HitKind
{
    Axe, Throw, Fist, Shot, Knife
}

// One primary hit before the chosen target's position, health and defenses are known.
// The same snapshot powers both the attack and the HUD. Reading it never spends a bonus.
internal readonly struct HitPower
{
    internal readonly HitKind Kind;
    internal readonly HeroPath Path;
    internal readonly int Base;
    internal readonly int Weapon;
    internal readonly int Edge;
    internal readonly int PathBonus;
    internal readonly int Fury;
    internal readonly int Hunger;
    internal readonly int Swing;
    internal readonly int Aim;
    internal readonly bool Ambush;
    internal readonly int MovingShot;
    internal readonly int Charge;
    internal readonly int Grit;
    internal readonly int Rune;
    internal readonly int Strike;
    internal readonly int Potion;

    internal int Total => Base + Weapon + Edge + PathBonus + Hunger + Fury + Swing + Aim + MovingShot +
        Charge + Grit + Rune + Strike + Potion;

    internal HitPower(RunBuild build, HitKind kind, int power)
    {
        this = default;
        Kind = kind;
        if (kind == HitKind.Fist)
        {
            Base = RunBuild.Fist;
            return;
        }
        if (kind == HitKind.Shot && !build.CanShoot)
        {
            return;
        }
        Base = power;
        if (kind != HitKind.Knife)
        {
            Weapon = build.WeaponPower;
            Edge = build.DamageUpgrades;
            Path = build.Path;
            bool pathApplies = Path != HeroPath.None && Path != HeroPath.Guardian &&
                (Path != HeroPath.Thrower || kind == HitKind.Throw);
            PathBonus = pathApplies ? RunBuild.PathDamage : 0;
            Fury = build.Fury;
            Hunger = Path == HeroPath.Berserker ? build.Skills.HungerDamage : 0;
        }
        if (kind == HitKind.Throw && Path == HeroPath.Thrower)
        {
            Swing = build.AttackRank * RunBuild.ThrowBonus;
        }
        if (kind == HitKind.Shot)
        {
            Aim = build.IsAiming ? RunBuild.AimDamage : 0;
            Ambush = build.OpeningShots > 0;
            MovingShot = build.AfterStep ? build.AttackRank * RunBuild.ScoutBonus : 0;
        }
        Charge = build.Skills.Charged ? build.Skills.Power(Feat.Charge) : 0;
        Grit = kind == HitKind.Axe && build.Skills.Grit ? build.Skills.Power(Feat.Grit) : 0;
        Rune = build.StrikeRunes > 0 ? RunBuild.RuneDamage : 0;
        Strike = build.Bonus == FloorBonus.Strike ? RunBuild.StrikeDamage : 0;
        Potion = build.ExtraDamage;
    }
}
