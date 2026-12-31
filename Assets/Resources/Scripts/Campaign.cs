using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class CampaignRecord
{
    public bool Hub;
    public bool HubIntroduction;

    public bool SeparateHubAccess;
    public int TempleLevel;
    public int RunesGathered;
    public int LastRuneCount;
    public int LastRuneGold;
    public int StartingGold = -1; // A legacy balance can be zero. -1 means there is no snapshot.
    public RunIncome Income;
    public bool Revived;
    public bool QuestsCollapsed;
    public int RerollsSpent;
    // JsonUtility reads the original key from saves written before the second reroll.
    [SerializeField] private bool RerollUsed;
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
    public int VictoryPage;
    public int HighestBoss;
    public int BestFloor;
    public string Checkpoint;

    internal bool InProgress => !string.IsNullOrEmpty(Checkpoint);

    public int[] Meetings = new int[4];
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
        Array.Resize(ref Meetings, 4);
        for (int i = 0; i < Meetings.Length; i++)
        {
            Meetings[i] = Mathf.Clamp(Meetings[i], 0, Campaign.Last);
        }
        for (int i = 0; i < Levels.Length; i++)
        {
            Levels[i] = Mathf.Clamp(Levels[i], 0, Fellowship.MaxLevel);
            Ready[i] = Math.Max(0, Ready[i]);
        }
        if (Selected < 0 || Selected > 2 || Levels[Selected] == 0)
        {
            Selected = -1;
        }
        Gems = Mathf.Max(0, Gems);
        if (!Campaign.IsBoss(LastBoss))
        {
            LastBoss = 0;
        }
        TempleLevel = Mathf.Clamp(TempleLevel, 0, Temple.MaxLevel);
        RerollsSpent = Mathf.Max(RerollUsed ? 1 : 0, RerollsSpent);
        RerollUsed = false;
        RunesGathered = Mathf.Max(0, RunesGathered);
        // Before the gold threshold was introduced an open tavern proved a boss victory.
        // Never infer that victory again after migrating a profile.
        if (!Campaign.IsBoss(HighestBoss))
        {
            HighestBoss = !SeparateHubAccess && Hub
                ? (Bone || Levels[2] > 0 || Passage?.Floor is >= 51 and <= Campaign.Last ? 50 : 20)
                : 0;
        }
        HighestBoss = Mathf.Max(HighestBoss, LastBoss);
        Hub |= HighestBoss == Campaign.Last || TempleLevel > 0 || !SeparateHubAccess && HighestBoss >= 20;
        SeparateHubAccess = true;
        BestFloor = Math.Max(0, BestFloor);
        DiscardClosedHero();
        if (Passage == null || Passage.Floor < (InProgress ? 1 : 20) || Passage.Floor > Campaign.Last && HighestBoss < Campaign.Last ||
            !Enum.IsDefined(typeof(HeroPath), Passage.Path))
        {
            if (LastBoss != Campaign.Last)
            {
                LastBoss = 0;
            }
            ClearRun();
            return;
        }
        Passage.Skills ??= new RunSkills();
        if (RogerUpgrades <= 0 && (Roger > 0 || RogerPower > 0))
        {
            // До появления древа в записи были только суммарные бонусы Роджера.
            int health = Mathf.Max(1, DataBook.Int("reward.rogerHealth", 1));
            int power = Mathf.Max(1, DataBook.Int("reward.rogerPower", 1));
            RogerUpgrades = Mathf.Max(1, Mathf.Max(Roger / health, RogerPower / power));
        }
        TalentTree.Recover(this);
    }

    internal void DiscardClosedHero()
    {
        if (Passage == null || Passage.Available) return;
        // A saved turn belongs to its original hero. Keep the profile, never convert the run.
        LastBoss = 0;
        ClearRun();
    }

    internal bool Start(int floor)
    {
        if (floor != 1)
        {
            return false;
        }
        ClearRun();
        LastBoss = 0;
        return true;
    }

    internal int Cleared(int floor)
    {
        if (floor <= BestFloor || floor < 1)
        {
            return 0;
        }
        BestFloor = floor;
        return floor <= 5 ? 1 << (floor - 1) : (int)Math.Min(int.MaxValue, 2L * floor);
    }

    internal void ClearRun()
    {
        VictoryPage = 0;
        Passage = null;
        Checkpoint = null;
        StartingGold = -1;
        Income = default;
        Revived = false;
        QuestsCollapsed = false;
        RerollsSpent = 0;
        RerollUsed = false;
        RunesGathered = 0;
        Roger = RogerPower = RogerUpgrades = 0;
        Array.Clear(Ready, 0, Ready.Length);
        Array.Clear(Meetings, 0, Meetings.Length);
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
    public int BeerWard;
    public int Speed;
    public int PowerRunes;
    public int ShieldRunes;
    public FloorBonus Bonus;
    public RunSkills Skills = new();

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
        BeerWard = build.BeerWard;
        Speed = hero.Model.Speed;
        PowerRunes = build.StrikeRunes;
        ShieldRunes = build.ShieldRunes;
        Bonus = hero.NextBonus;
        Skills = build.Skills.Copy();
    }

    internal bool Available => (!Archer || HeroRoster.Archer) && HeroRoster.Allows(Path);

    internal void Apply(Player hero, bool continuingTurn = false)
    {
        if (!Available) return;
        if (Path != HeroPath.None)
        {
            hero.ChoosePath(Path);
        }
        hero.Build.Restore(this);
        int extraHealth = hero.Build.HealthUpgrades + hero.Build.Skills.GiantHealth;
        if (extraHealth > 0)
        {
            hero.PlusMaxXP(extraHealth);
        }
        if (Speed > 0)
        {
            hero.AddSpeed(Math.Min(Speed, SpeedManager.MaxRank));
        }
        hero.NextBonus = Bonus;
        if (!continuingTurn)
        {
            hero.NextStage(Campaign.IsBoss(Floor));
            hero.FullHeal();
        }
    }
}

public static class Campaign
{
    public const int Last = 100;
    private static CampaignRecord Record => BootStrap.GameInfoManager.Pack.Journey;
    internal static bool InProgress => Record.InProgress;
    internal static bool LegendsOpen => Record.HighestBoss == Last;
    public static bool BossReward => BootStrap.GameInfoManager != null && Record.HighestBoss >= 20;
    public static bool Unlocked => BootStrap.GameInfoManager != null && Record.Hub;
    public static int NextFloor => Record.Passage?.Floor ?? 1;
    public static int CurrentFloor { get; internal set; } = 1;
    public static bool IsBoss(int floor) => floor is 20 or 50 or Last;
    public static int Target(int floor) => floor <= 20 ? 20 : floor <= 50 ? 50 : Last;
    public static int BonusHealth => HealthBonusAt(CurrentFloor);
    internal static int HealthBonusAt(int floor) => floor > Last ? Endless.HealthBonus(floor) : floor <= 20 ? 0 :
        DataBook.Int("wave." + floor + ".hp", 1 + (floor - 21) / 10);
    public static int BonusDamage => CurrentFloor > Last ? Endless.DamageBonus(CurrentFloor) : CurrentFloor <= 20 ? 0 :
        DataBook.Int("wave." + CurrentFloor + ".damage", CurrentFloor < 45 ? 0 : CurrentFloor < 75 ? 1 : 2);

    public static void Unlock()
    {
        if (!Unlocked)
        {
            Record.SeparateHubAccess = true;
            Record.Hub = true;
            Expedition.Save();
        }
    }

    internal static void LegacyVictory()
    {
        Record.HighestBoss = Mathf.Max(Record.HighestBoss, 20);
        Record.Restore();
        Expedition.Save();
    }

    internal static void PrepareHero()
    {
        Record.DiscardClosedHero();
        if (!HeroRoster.Archer)
        {
            BootStrap.GameInfoManager.PlayerClassNow = PlayerClasses.viking;
        }
        else if (Record.Passage != null)
        {
            BootStrap.GameInfoManager.PlayerClassNow = Record.Passage.Archer ? PlayerClasses.archer : PlayerClasses.viking;
        }
    }

    internal static void Begin()
    {
        PrepareHero();
        CurrentFloor = NextFloor;
        if (CurrentFloor == 1 && !InProgress)
        {
            Record.ClearRun();
            BootStrap.GameInfoManager.Pack.Stats.Begin(BootStrap.GameInfoManager.PlayerClassNow == PlayerClasses.archer);
        }
    }

    internal static void RestoreHero(Player hero)
    {
        if (InProgress)
        {
            hero.Map.GetComponent<RunCheckpoint>().RestoreHero(hero, Record.Passage);
            return;
        }
        if (CurrentFloor > 1)
        {
            Record.Passage?.Apply(hero);
        }
        else if (!hero.IsTutor)
        {
            Temple.Bless(hero.Build.Skills, Record);
        }
        DeepBattle.Enter(hero.Map, CurrentFloor);
        var pack = BootStrap.GameInfoManager.Pack;
        if (pack.Beer)
        {
            pack.Beer = false;
            hero.Build.Drink();
            Expedition.Save();
        }
    }

    internal static void ClearFloor(int floor)
    {
        BootStrap.GameInfoManager.Pack.Stats.Cleared(floor);
        int bonus = Record.Cleared(floor);
        if (bonus > 0)
        {
            Record.Income.Record += BootStrap.GameInfoManager.Pack.CreditLoot(bonus);
        }
        Expedition.Save();
    }

    internal static RunIncome Return(Player hero, int floor)
    {
        if (!IsBoss(floor) || Record.LastBoss != 0)
        {
            return default;
        }
        Record.Checkpoint = null;
        Record.SeparateHubAccess = true;
        Record.LastBoss = floor;
        Record.VictoryPage = 0;
        Record.HighestBoss = Mathf.Max(Record.HighestBoss, floor);
        if (floor == 50 && !Fellowship.Recruited(2) &&
            UnityEngine.Random.Range(0, 100) < DataBook.Int("roger.boneChance", 50))
        {
            Record.Bone = true;
        }
        // Золото, точка старта и результат боя попадают в одну запись.
        var pack = BootStrap.GameInfoManager.Pack;
        int gold = DungeonBoss.Setting("gold", 65, 165, 350);
        Record.Income.Enemies += pack.CreditLoot(gold);
        // Preserve the same expedition until the player accepts the final result or continues.
        Record.Passage = new Descent(hero, floor + 1);
        if (floor == Last)
        {
            Record.Hub = true;
        }
        Expedition.Save();
        if (floor == Last) YandexGameBridge.PublishRecord();
        return Record.Income;
    }

    internal static void FinishVictory()
    {
        if (Record.LastBoss != Last || Record.Passage?.Floor != Last + 1) return;
        End(defeated: false);
    }

    internal static string RuneSummary => DataBook.Format("Temple.Runes",
        $"Собрано рун — {Record.LastRuneCount}. За них ты получаешь ещё {Record.LastRuneGold} золота.");

    // A grant can be interrupted between the first tally and the trip to the hub.
    // Keep this separate from Hub so a restart or a reload mid-run cannot skip the result.
    internal static void CheckHubGoal()
    {
        if (!Unlocked && Expedition.Gold >= Expedition.HubThreshold) Record.HubIntroduction = true;
    }

    internal static RunIncome End(bool defeated, bool restart = false)
    {
        var pack = BootStrap.GameInfoManager.Pack;
        pack.SettleRunes(Record.RunesGathered);
        if (defeated)
        {
            CheckHubGoal();
            if (restart) pack.Stats.Restarts++;
            else pack.Stats.Defeats++;
        }
        var income = Record.Income;
        Record.LastBoss = 0;
        Record.ClearRun();
        // One write settles runes, gear and provisions and consumes the checkpoint together.
        pack.Finish(!defeated);
        Expedition.Save();
        YandexGameBridge.PublishRecord();
        return income;
    }
}
