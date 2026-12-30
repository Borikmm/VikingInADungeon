using System;
using System.Collections.Generic;
using UnityEngine;

// Keep the order append-only. Passage holds ranks. Turn checkpoints also remember spent charges.
public enum Feat
{
    Pierce, Breath, Gather, Finish, Cover, Retreat,
    Intercept, Split, Stock, Charge, Roll, Wall,
    Chase, Disarm, Thorns, Dent, Skin, Chime,
    Crowd, Grit, Press, Overflow, Pin, Rest,
    Chips, Bounce, Push, Barrel, ReturnHit, Hook,
    Giant, Hunger, Lure, Call, CheatDeath, Thor,
    HuntSeal, ThunderRing, SmokeTrail, ReturnBanner, FlameLegacy
}

[Serializable]
public sealed class RunSkills
{
    public int[] Ranks = new int[Feats.All.Length];
    public int GiantKills, HungerKills;
    public int GiantHealth, HungerDamage;
    public int ThorLeft, RescueFloor;
    public bool Rescued;
    public Feat[] LegacyOrder;
    public int LegacyIndex;
    public Feat PendingLesson;
    [NonSerialized] private int[] _spent;
    [NonSerialized] internal bool Charged;
    [NonSerialized] internal int GritPower;
    internal bool Grit => GritPower > 0;

    internal void Wound(int hearts)
    {
        int rank = Rank(Feat.Grit);
        if (rank == 0 || hearts <= 0) return;
        int cap = Feats.Cap(Feat.Grit, rank);
        if (GritPower < cap && Spend(Feat.Grit))
        {
            GritPower = (int)Math.Min(cap, GritPower + (long)hearts * Power(Feat.Grit));
        }
    }
    [NonSerialized] internal bool Covered;
    [NonSerialized] internal bool BonusStep;
    [NonSerialized] internal bool HasRune;
    [NonSerialized] internal bool Killed;

    internal int[] ChargesUsed
    {
        get => _spent;
        set
        {
            _spent = value;
            if (_spent != null)
            {
                Array.Resize(ref _spent, Feats.All.Length);
            }
        }
    }

    public RunSkills Copy()
    {
        var copy = new RunSkills
        {
            GiantKills = GiantKills,
            ThorLeft = ThorLeft,
            RescueFloor = RescueFloor,
            Rescued = Rescued,
            LegacyOrder = (Feat[])LegacyOrder?.Clone(),
            LegacyIndex = LegacyIndex,
            PendingLesson = PendingLesson,
            HungerKills = HungerKills,
            GiantHealth = GiantHealth,
            HungerDamage = HungerDamage
        };
        foreach (var feat in Feats.All)
        {
            copy.Ranks[(int)feat] = Rank(feat);
        }
        return copy;
    }

    public int Rank(Feat feat) => Ranks == null || (int)feat >= Ranks.Length
        ? 0 : Math.Clamp(Ranks[(int)feat], 0, Feats.Limit(feat));

    public bool CanLearn(Feat feat)
    {
        if (Rank(feat) >= Feats.Limit(feat))
        {
            return false;
        }
        int group = Feats.Group(feat);
        if (group == 0 || Rank(feat) > 0)
        {
            return true;
        }
        foreach (var other in Feats.All)
        {
            if (group == Feats.Group(other) && Rank(other) > 0)
            {
                return false;
            }
        }
        return true;
    }

    public bool Learn(Feat feat)
    {
        if (!CanLearn(feat))
        {
            return false;
        }
        if (Ranks == null || Ranks.Length < Feats.All.Length)
        {
            Array.Resize(ref Ranks, Feats.All.Length);
        }
        Ranks[(int)feat] = Rank(feat) + 1;
        if (feat == Feat.Giant || feat == Feat.Hunger)
        {
            RefreshGrowth();
        }
        return true;
    }

    internal void RecordKill()
    {
        if (Rank(Feat.Giant) > 0) GiantKills++;
        if (Rank(Feat.Hunger) > 0) HungerKills++;
        RefreshGrowth();
    }

    // The rank at the time of rescue sets the deadline. Learning a new rank never moves it.
    internal int Rescue(int floor, int maximum)
    {
        int rank = Rank(Feat.CheatDeath);
        if (rank == 0 || floor < RescueFloor || Rescued) return 0;
        RescueFloor = floor + Temple.Cooldown(rank);
        Rescued = true;
        int power = Power(Feat.CheatDeath);
        return Math.Min(maximum, rank == 1 ? power : (int)((maximum * (long)power + 99) / 100));
    }

    private void RefreshGrowth()
    {
        // A rank change uses the entire count since acquisition, even if a lower rank was capped.
        GiantHealth = Math.Max(GiantHealth, Growth(Feat.Giant, GiantKills));
        HungerDamage = Math.Max(HungerDamage, Growth(Feat.Hunger, HungerKills));
    }

    private int Growth(Feat feat, int kills)
    {
        int rank = Rank(feat);
        if (rank == 0) return 0;
        long earned = (long)(kills / Feats.Step(feat, rank)) * Power(feat);
        return (int)Math.Min(earned, Feats.Cap(feat, rank));
    }

    internal int UntilGrowth(Feat feat)
    {
        int rank = Rank(feat);
        if (rank == 0 || feat is not (Feat.Giant or Feat.Hunger)) return 0;
        int earned = feat == Feat.Giant ? GiantHealth : HungerDamage;
        if (earned >= Feats.Cap(feat, rank)) return 0;
        int kills = feat == Feat.Giant ? GiantKills : HungerKills;
        return Math.Max(1, (earned / Power(feat) + 1) * Feats.Step(feat, rank) - kills);
    }

    public int Power(Feat feat) => Rank(feat) == 0 ? 0 : Feats.Power(feat, Rank(feat));
    public int Remaining(Feat feat)
    {
        int rank = Rank(feat);
        if (rank == 0)
        {
            return 0;
        }
        if (feat == Feat.Thor && ThorLeft <= 0) return 0;
        if (feat == Feat.CheatDeath && RescueFloor > Campaign.CurrentFloor) return 0;
        int uses = Feats.Uses(feat, rank);
        return uses == 0 ? int.MaxValue : Math.Max(0, uses - (_spent?[(int)feat] ?? 0));
    }

    public bool Ready(Feat feat) => Remaining(feat) > 0;
    public bool Spend(Feat feat)
    {
        int remaining = Remaining(feat);
        if (remaining == 0)
        {
            return false;
        }
        if (remaining < int.MaxValue)
        {
            _spent ??= new int[Feats.All.Length];
            _spent[(int)feat]++;
            if (feat == Feat.Thor) ThorLeft--;
        }
        return true;
    }

    internal void OnFloor()
    {
        Rescued = false;
        _spent = null;
        GritPower = 0;
        Killed = Charged = Covered = HasRune = BonusStep = false;
    }
}
