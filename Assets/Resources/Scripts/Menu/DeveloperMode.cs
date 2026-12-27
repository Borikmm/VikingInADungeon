using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

internal static class DeveloperMode
{
    internal static bool Available
    {
        get
        {
#if UNITY_EDITOR
            return true;
#elif UNITY_WEBGL
            // Публичный архив можно проверять без специальной сборки на локальном сервере.
            return Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out var url) &&
                url.Host is "localhost" or "127.0.0.1" or "[::1]";
#else
            return Debug.isDebugBuild;
#endif
        }
    }

    internal static bool Enabled { get; private set; }
    internal static IReadOnlyList<AchievementData> Achievements => AchievementsManager.Instance.Catalog;
    private static CampaignRecord Journey => BootStrap.GameInfoManager.Pack.Journey;
    private static int _encounter = -1;
    private static bool _win;
    private static bool _direct;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    internal static void EndSession()
    {
        Enabled = false;
        EndVisit();
    }

    internal static void EndVisit()
    {
        _encounter = -1;
        _direct = _win = false;
    }

    internal static void Switch(bool enabled)
    {
        if (!Available || Enabled == enabled)
        {
            return;
        }
        EndVisit();
        var achievements = AchievementsManager.Instance;
        achievements.ClearNotifications();
        Enabled = enabled;
        BootStrap.GameInfoManager = new GameInfoManager();
        BootStrap.GameInfoManager.Init();
        achievements.BindProfile();
        RefreshMenu();
    }

    private static void RefreshMenu()
    {
        UnityEngine.Object.FindAnyObjectByType<MenuManager>().BindProfile();
    }

    internal static void Grant(string id = null)
    {
        if (!Enabled)
        {
            return;
        }
        AchievementsManager.Instance.CompleteForTest(code => id == null || code == id);
        if (id == null || id == "Finall")
        {
            Journey.HighestBoss = Mathf.Max(Journey.HighestBoss, 20);
            Expedition.Save();
        }
        if (id == null || id == "HubGold")
        {
            Campaign.Unlock();
        }
        if (id == null || id == "ArcherPlayerClass")
        {
            Fellowship.Recruit(1);
        }
        RefreshMenu();
    }

    internal static void Hub()
    {
        if (Enabled)
        {
            Campaign.Unlock();
            MenuManager.ReturnToHub = true;
            BootStrap.LoadScene(0);
        }
    }

    internal static void Supplies()
    {
        if (Enabled)
        {
            // This is a wallet refill in the menu, even if an expedition can be resumed.
            BootStrap.GameInfoManager.Pack.Deposit(10000);
            Fellowship.AddStones(30);
        }
    }

    internal static void RecruitAll()
    {
        if (!Enabled)
        {
            return;
        }
        Campaign.Unlock();
        Fellowship.Recruit(0);
        Fellowship.Recruit(1);
        if (!Fellowship.Recruited(2))
        {
            Journey.Bone = true;
            Fellowship.Recruit(2);
        }
        RefreshMenu();
    }

    internal static void RevealTree()
    {
        if (Enabled)
        {
            TalentTree.RevealAll();
        }
    }

    internal static void Encounter(int id, bool bone = false)
    {
        if (!Enabled || id is < 0 or > 5)
        {
            return;
        }
        _encounter = id;
        if (id == 2)
        {
            Journey.Bone = bone;
        }
        if (Fellowship.Selected == id)
        {
            Fellowship.Select(-1);
        }
        StartFloor(id switch { 2 => 51, 3 => 21, 4 => 26, 5 => 27, _ => 25 }, HeroPath.Guardian, true);
    }

    internal static void StartFloor(int floor, HeroPath path, bool strong, bool winBoss = false, bool archer = false,
        RunSkills skills = null)
    {
        if (!Enabled)
        {
            return;
        }
        floor = Mathf.Clamp(floor, 1, 1000000);
        if (winBoss)
        {
            floor = Campaign.Target(floor);
        }
        _win = winBoss;
        _direct = floor > 1;
        archer = path is HeroPath.Sniper or HeroPath.Scout || archer && path == HeroPath.None;
        var profile = BootStrap.GameInfoManager;
        Journey.ClearRun();
        Journey.LastBoss = 0;
        if (floor > 20 || archer)
        {
            Campaign.Unlock();
        }
        if (archer)
        {
            Fellowship.Recruit(1);
        }
        // Прямой вход за арену подразумевает, что прошлый босс уже встречался.
        if (floor > 20)
        {
            Journey.HighestBoss = Mathf.Max(Journey.HighestBoss, floor > Campaign.Last ? Campaign.Last : floor > 50 ? 50 : 20);
            profile.RecordEncounter(EnemyType.Boss);
        }
        if (floor > 50)
        {
            profile.RecordSpecial("frost");
        }
        profile.ChangeProperty("newGame", false);
        profile.PlayerClassNow = archer ? PlayerClasses.archer : PlayerClasses.viking;
        AchievementsManager.Instance.CompleteForTest(id => Reached(id, floor));
        if (floor > 1)
        {
            var run = new Descent { Floor = floor, Archer = archer, Path = floor >= 5 ? path : HeroPath.None };
            if (_encounter == 4)
            {
                run.PowerRunes = 2;
            }
            if (_encounter == 5)
            {
                run.Skills.Learn(Feat.Push);
                run.Skills.Learn(Feat.Barrel);
                run.Skills.Learn(Feat.Gather);
            }
            else if (skills != null)
            {
                run.Skills = skills.Copy();
            }
            if (strong)
            {
                run.Health = RunBuild.MaxHealthUpgrades;
                run.Damage = RunBuild.MaxDamageUpgrades;
                run.Armor = RunBuild.WardUpgrades;
                run.Speed = SpeedManager.MaxRank;
                if (run.Path != HeroPath.None)
                {
                    run.Attack = RunBuild.MaxRank(run.Path, PathTalent.Attack);
                    run.Support = RunBuild.MaxRank(run.Path, PathTalent.Support);
                }
            }
            profile.Pack.Stats.Begin(archer);
            if (run.Path != HeroPath.None) profile.Pack.Stats.Choose(run.Path);
            Journey.Passage = run;
            TalentTree.Recover(Journey);
        }
        Expedition.Save();
        BootStrap.LoadScene(1);
    }

    private static bool Reached(string id, int floor) => id switch
    {
        "Training" => true,
        "FirstBlood" => floor > 1,
        "Stage4" => floor >= 4,
        "RewardScroll" or "Stage5" => floor >= 5,
        "FieldBarrel" => floor >= DataBook.Int("ach.FieldBarrel.floor", 7),
        "FieldIce" => floor >= DataBook.Int("ach.FieldIce.floor", 12),
        "FieldChandelier" => floor >= DataBook.Int("ach.FieldChandelier.floor", 18),
        "Stage10" => floor >= 10,
        "Stage15" => floor >= 15,
        "Stage20" => floor >= 20,
        "Finall" => floor > 20,
        _ => false
    };

    internal static int TakeEncounter()
    {
        int id = _encounter;
        _encounter = -1;
        return id;
    }

    internal static bool TakeDirectStart()
    {
        bool direct = _direct;
        _direct = false;
        return direct;
    }

    internal static void TryWin(Map map, Player player)
    {
        if (_win && player && player.CanAction && !player.IsBusy && !map.Presenter.ReadingStory)
        {
            _win = false;
            ClearFloor(map);
            AchievementsManager.Instance.ClearNotifications();
        }
    }

    internal static void ClearFloor(Map map)
    {
        if (!Enabled)
        {
            return;
        }
        // Смерть, добыча, появление лестницы и возвращение из зала босса остаются игровыми.
        foreach (var actor in map.entitiesOnMap.ToArray())
        {
            if (actor is Enemy enemy && enemy && enemy.IsAlife)
            {
                enemy.GetDamage(100000).Forget();
            }
        }
    }
}
