using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class CampaignRecord
{
    public bool Hub;
    public bool Bone;
    public int Gems;
    public int Selected = -1;
    public int[] Levels = new int[3];
    public int[] Ready = new int[3];
    public int Roger;
    public int RogerPower;
    public int RogerUpgrades;
    public List<string> Talents = new();
    public int LastBoss;
    public Descent Passage;

    internal bool Remember(string id)
    {
        if (Talents.Contains(id))
        {
            return false;
        }
        Talents.Add(id);
        return true;
    }

    internal void Restore()
    {
        Talents ??= new List<string>();
        Array.Resize(ref Levels, 3);
        Array.Resize(ref Ready, 3);
        for (int i = 0; i < Levels.Length; i++)
        {
            Levels[i] = Mathf.Clamp(Levels[i], 0, Fellowship.MaxLevel);
            Ready[i] = Mathf.Clamp(Ready[i], 0, Campaign.Last + 10);
        }
        if (Selected < 0 || Selected > 2 || Levels[Selected] == 0)
        {
            Selected = -1;
        }
        Gems = Mathf.Max(0, Gems);
        if (!Hub || Passage == null || Passage.Floor < 21 || Passage.Floor > Campaign.Last ||
            !Enum.IsDefined(typeof(HeroPath), Passage.Path))
        {
            ClearRun();
            return;
        }
        if (RogerUpgrades <= 0 && (Roger > 0 || RogerPower > 0))
        {
            // До появления древа в записи были только суммарные бонусы Роджера.
            int health = Mathf.Max(1, DataBook.Int("reward.rogerHealth", 1));
            int power = Mathf.Max(1, DataBook.Int("reward.rogerPower", 1));
            RogerUpgrades = Mathf.Max(1, Mathf.Max(Roger / health, RogerPower / power));
        }
        TalentTree.Recover(this);
    }

    internal void ClearRun()
    {
        Passage = null;
        Roger = RogerPower = RogerUpgrades = 0;
        Array.Clear(Ready, 0, Ready.Length);
    }
}

// Только постоянные прибавки за текущий забег. Оружие и облик заново читаются из рюкзака.
[Serializable]
public sealed class Descent
{
    public int Floor;
    public bool Archer;
    public HeroPath Path;
    public int Attack;
    public int Support;
    public int Health;
    public int Damage;
    public int Armor;
    public int Speed;
    public int PowerRunes;
    public int ShieldRunes;
    public FloorBonus Bonus;

    internal Descent() { }

    public Descent(Player hero, int next)
    {
        var build = hero.Build;
        Floor = next;
        Archer = hero is PlayerArcher;
        Path = build.Path;
        Attack = build.AttackRank;
        Support = build.SupportRank;
        Health = build.HealthUpgrades;
        Damage = build.DamageUpgrades;
        Armor = build.WardCapacity;
        Speed = hero.Model.Speed;
        PowerRunes = build.StrikeRunes;
        ShieldRunes = build.ShieldRunes;
        Bonus = hero.NextBonus;
    }

    internal void Apply(Player hero)
    {
        if (Path != HeroPath.None)
        {
            hero.ChoosePath(Path);
        }
        hero.Build.Restore(this);
        if (hero.Build.HealthUpgrades > 0)
        {
            hero.PlusMaxXP(hero.Build.HealthUpgrades);
        }
        if (Speed > 0)
        {
            hero.AddSpeed(Math.Min(Speed, SpeedManager.MaxRank));
        }
        hero.NextBonus = Bonus;
        hero.NextStage(Campaign.IsBoss(Floor));
        hero.FullHeal();
    }
}

public static class Campaign
{
    public const int Last = 100;
    private static CampaignRecord Record => BootStrap.GameInfoManager.Pack.Journey;
    public static bool Unlocked => BootStrap.GameInfoManager != null && Record.Hub;
    public static int NextFloor => Record.Passage?.Floor ?? 1;
    public static int CurrentFloor { get; internal set; } = 1;
    public static bool IsBoss(int floor) => floor is 20 or 50 or Last;
    public static int Target(int floor) => floor <= 20 ? 20 : floor <= 50 ? 50 : Last;
    public static int BonusHealth => CurrentFloor <= 20 ? 0 :
        DataBook.Int("wave." + CurrentFloor + ".hp", 1 + (CurrentFloor - 21) / 10);
    public static int BonusDamage => CurrentFloor <= 20 ? 0 :
        DataBook.Int("wave." + CurrentFloor + ".damage", CurrentFloor < 45 ? 0 : CurrentFloor < 75 ? 1 : 2);
    public static bool HasGate(int floor) => floor > 20 && floor % 5 == 0 && !IsBoss(floor);

    public static void Unlock()
    {
        if (!Unlocked)
        {
            Record.Hub = true;
            Expedition.Save();
        }
    }

    internal static void PrepareHero()
    {
        if (Record.Passage != null)
        {
            BootStrap.GameInfoManager.PlayerClassNow = Record.Passage.Archer ? PlayerClasses.archer : PlayerClasses.viking;
        }
    }

    internal static void Begin()
    {
        PrepareHero();
        CurrentFloor = NextFloor;
        if (CurrentFloor == 1)
        {
            Record.ClearRun();
        }
    }

    internal static void RestoreHero(Player hero)
    {
        if (CurrentFloor > 1)
        {
            Record.Passage?.Apply(hero);
        }
    }

    internal static void Return(Player hero, int floor)
    {
        if (IsBoss(floor))
        {
            Record.Hub = true;
            Record.LastBoss = floor;
            if (floor == 50 && !Fellowship.Recruited(2) &&
                UnityEngine.Random.Range(0, 100) < DataBook.Int("roger.boneChance", 50))
            {
                Record.Bone = true;
            }
        }
        if (floor == Last)
        {
            Record.ClearRun();
        }
        else
        {
            Record.Passage = new Descent(hero, floor + 1);
        }
        Expedition.Finish(true);
    }

    internal static void End()
    {
        Record.ClearRun();
        Expedition.Save();
    }
}
