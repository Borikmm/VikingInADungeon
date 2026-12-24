using System.Collections.Generic;
using UnityEngine;

public partial class VikingRewardsManager : BaseRewardsManager
{
    public List<BaseLineReward> BerserlRewards = new();

    private static string NextFloor => DataBook.Text("VikingRewardsManager.01", "Следующий этаж");
    private static string FullRun => DataBook.Text("VikingRewardsManager.02", "До конца забега");

    private readonly List<BaseReward> _options = new();

    protected override void InitHandlers()
    {
        CreateTalentButtons();
    }

    private static Rarity? Tier(string id)
    {
        // Every ID is one row in the workbook. Choosing a path has no rarity.
        int fallback = id switch
        {
            "heal2" or "ward" => 1,
            "heal3" or "dash" => 2,
            "heal4" or "strike" or "fury1" or "guard1" or "riposte1" or
                "bastion1" or "swing1" or "agility1" or "ambush1" or "quiver1" or "movingShot1" or "haste1" => 3,
            "armor" or "edge" or "heart" or "speed1" or "speed2" or "roger" => 4,
            "fury2" or "guard2" or "riposte2" or "bastion2" or "swing2" or
                "agility2" or "ambush2" or "quiver2" or "movingShot2" or "haste2" => 5,
            "berserker" or "guardian" or "thrower" or "sniper" or "scout" => 0,
            _ => throw new System.ArgumentOutOfRangeException(nameof(id), id, null)
        };
        if (fallback == 0)
        {
            return null;
        }
        int value = DataBook.Int("card." + id + ".rarity", fallback);
        return (Rarity)(Mathf.Clamp(value, 1, 5) - 1);
    }

    private void Offer(string id, string name, RewardCategory category, Sprite icon, string effect, string text,
        string duration, System.Action action, string warning = null)
    {
        _options.Add(RunReward.Create(name, category, icon, effect, text, duration, action, warning, Tier(id), id));
    }

    private void Offer(UpgradeInfo info, System.Action action)
    {
        Offer(info.Id, info.Name, info.Category, info.Icon(), info.Effect, info.Description, info.Duration, () =>
        {
            action();
            var history = BootStrap.GameInfoManager.Pack.Journey;
            Expedition.Save(history.Remember(info.Id));
        }, info.Warning);
    }

    private void OfferPaths()
    {
        bool archer = _player is PlayerArcher;
        if (archer)
        {
            SetHeading(DataBook.Text("VikingRewardsManager.03", "Выбери свой путь"), DataBook.Format("VikingRewardsManager.04", $"Лук получит +{RunBuild.PathDamage} к урону"));
        }
        else
        {
            SetHeading(DataBook.Text("VikingRewardsManager.11", "Выбери свой путь"), DataBook.Format("VikingRewardsManager.12", $"Топор получит +{RunBuild.PathDamage} к урону"));
        }
        foreach (var path in TalentTree.Paths(archer))
        {
            Offer(PathInfo(path), () => _player.ChoosePath(path));
        }
    }

    internal static UpgradeInfo PathInfo(HeroPath path)
    {
        return path switch
        {
            HeroPath.Sniper => new UpgradeInfo("sniper", DataBook.Text("VikingRewardsManager.05", "Снайпер"), RewardCategory.Damage, () => SagaArt.Symbol(7), DataBook.Format("VikingRewardsManager.06", $"+{RunBuild.AimDamage} к выстрелу"),
                DataBook.Text("VikingRewardsManager.07", "Нажми «Ждать», чтобы прицелиться. Следующий выстрел станет сильнее.")),
            HeroPath.Scout => new UpgradeInfo("scout", DataBook.Text("VikingRewardsManager.08", "Следопыт"), RewardCategory.Arrows, () => HubArt.Portrait(HeroPath.Scout, true, Expedition.Skin?.Tier ?? 0), DataBook.Text("VikingRewardsManager.09", "+1 стрела"),
                DataBook.Format("VikingRewardsManager.10", $"В бою получает стрелу за каждые {RunBuild.ScoutSteps} шага.")),
            HeroPath.Berserker => new UpgradeInfo("berserker", DataBook.Text("VikingRewardsManager.13", "Берсерк"), RewardCategory.Damage, () => HubArt.Portrait(HeroPath.Berserker, false, Expedition.Skin?.Tier ?? 0), DataBook.Format("VikingRewardsManager.14", $"+{RunBuild.BerserkerHealth} сердца"),
                DataBook.Text("VikingRewardsManager.15", "Может бить в ближнем бою сразу двух врагов. И при убийстве сразу двоих лечит два сердца."),
                warning: DataBook.Text("VikingRewardsManager.16", "Урон по игроку УДВОЕН.")),
            HeroPath.Guardian => new UpgradeInfo("guardian", DataBook.Text("VikingRewardsManager.17", "Страж"), RewardCategory.Protection, () => HubArt.Portrait(HeroPath.Guardian, false, Expedition.Skin?.Tier ?? 0), DataBook.Format("VikingRewardsManager.18", $"+{RunBuild.GuardianHealth} сердца"),
                DataBook.Text("VikingRewardsManager.19", "Может отбить один удар ценой щита.\nПри ранении\nотвечает ударом.")),
            HeroPath.Thrower => new UpgradeInfo("thrower", DataBook.Text("VikingRewardsManager.20", "Метатель"), RewardCategory.Range, () => HubArt.Portrait(HeroPath.Thrower, false, Expedition.Skin?.Tier ?? 0),
                DataBook.Text("VikingRewardsManager.21", "Может бросать на\nтри клетки вдаль."), DataBook.Text("VikingRewardsManager.22", "При ожидании возвращает топор обратно.")),
            _ => throw new System.ArgumentOutOfRangeException(nameof(path))
        };
    }

    private void OfferTalents(RunBuild build)
    {
        SetHeading(PathGuide.Title(_player), DataBook.Text("VikingRewardsManager.23", "Таланты действуют до конца забега"));
        if (build.CanUpgrade(PathTalent.Attack))
        {
            Offer(TalentInfo(build.Path, PathTalent.Attack, build.AttackRank + 1), () => build.Upgrade(PathTalent.Attack));
        }
        if (build.CanUpgrade(PathTalent.Support))
        {
            Offer(TalentInfo(build.Path, PathTalent.Support, build.SupportRank + 1), () => build.Upgrade(PathTalent.Support));
        }
    }

    internal static UpgradeInfo TalentInfo(HeroPath path, PathTalent talent, int rank)
    {
        if (talent == PathTalent.Attack)
        {
            UpgradeInfo Attack(string id, string name, System.Func<Sprite> icon, string effect, string detail) =>
                new(id + rank, Ranked(name, rank), RewardCategory.Damage, icon, effect, detail,
                    DataBook.Format("VikingRewardsManager.40", $"Талант {rank}/2"));

            return path switch
            {
                HeroPath.Berserker => Attack("fury", DataBook.Text("VikingRewardsManager.24", "Ярость"), () => SagaArt.Symbol(1), DataBook.Format("VikingRewardsManager.25", $"+{rank * RunBuild.FuryBonus} к урону"),
                    DataBook.Text("VikingRewardsManager.26", "После ранения следующая атака топором сильнее.")),
                HeroPath.Guardian => Attack("riposte", DataBook.Text("VikingRewardsManager.27", "Отпор"), () => HubArt.Portrait(HeroPath.Guardian, false, Expedition.Skin?.Tier ?? 0), DataBook.Format("VikingRewardsManager.28", $"Ответный удар — {RunBuild.Counter + rank * RunBuild.ReturnBonus}"),
                    DataBook.Format("VikingRewardsManager.29", $"По боссу — {RunBuild.CounterBoss + rank * RunBuild.ReturnBonus} урона.")),
                HeroPath.Thrower => Attack("swing", DataBook.Text("VikingRewardsManager.30", "Размах"), () => SagaArt.Symbol(2), DataBook.Format("VikingRewardsManager.31", $"+{rank * RunBuild.ThrowBonus} к урону"), DataBook.Text("VikingRewardsManager.32", "Только при броске топора.")),
                HeroPath.Sniper => Attack("ambush", DataBook.Text("VikingRewardsManager.33", "Засада"), () => SagaArt.Symbol(7), DataBook.Text("VikingRewardsManager.34", "Сразу с прицелом"), rank == 1
                    ? DataBook.Format("VikingRewardsManager.35", $"Выстрелов с прицелом на этаже — {RunBuild.AimCharges}.") : DataBook.Format("VikingRewardsManager.36", $"Выстрелов с прицелом на этаже — {RunBuild.AimCharges * rank}.")),
                HeroPath.Scout => Attack("movingShot", DataBook.Text("VikingRewardsManager.37", "На бегу"), () => SagaArt.Symbol(7), DataBook.Format("VikingRewardsManager.38", $"+{rank * RunBuild.ScoutBonus} к выстрелу"), DataBook.Text("VikingRewardsManager.39", "Стреляй сразу после шага.")),
                _ => throw new System.InvalidOperationException()
            };
        }
        else
        {
            UpgradeInfo Support(string id, string name, RewardCategory category, System.Func<Sprite> icon, string effect, string detail) =>
                new(id + rank, Ranked(name, rank), category, icon, effect, detail,
                    DataBook.Format("VikingRewardsManager.56", $"Талант {rank}/2"));

            return path switch
            {
                HeroPath.Berserker => Support("guard", DataBook.Text("VikingRewardsManager.41", "Стойкость"), RewardCategory.Protection, () => SagaArt.Symbol(5),
                    DataBook.Format("VikingRewardsManager.42", $"−{rank * RunBuild.GuardBonus} к урону по тебе"), DataBook.Text("VikingRewardsManager.43", "Первый удар на каждом этаже.")),
                HeroPath.Guardian => Support("bastion", DataBook.Text("VikingRewardsManager.44", "Оплот"), RewardCategory.Protection, () => GuardianShield.Icon,
                    DataBook.Format("VikingRewardsManager.45", $"Блоков щитом — {RunBuild.ShieldUses}"), rank == 1 ? DataBook.Text("VikingRewardsManager.46", "После последнего удара щит упадёт.") : DataBook.Format("VikingRewardsManager.47", $"Каждый удар слабее на {RunBuild.ShieldBlock}.")),
                HeroPath.Sniper => Support("quiver", DataBook.Text("VikingRewardsManager.48", "Колчан"), RewardCategory.Arrows, () => SagaArt.Item(6),
                    DataBook.Format("VikingRewardsManager.49", $"+{RunBuild.WaitArrows + rank} стрелы"), DataBook.Format("VikingRewardsManager.50", $"Нажми «Ждать». В колчане до {RunBuild.Capacity} стрел.")),
                HeroPath.Thrower or HeroPath.Scout => Support(path == HeroPath.Scout ? "haste" : "agility",
                    path == HeroPath.Scout ? DataBook.Text("VikingRewardsManager.51", "Прыть") : DataBook.Text("VikingRewardsManager.52", "Ловкость"),
                    RewardCategory.Agility, () => SagaArt.Symbol(0), rank == 1 ? DataBook.Text("VikingRewardsManager.53", "1 шаг без ответа") : DataBook.Text("VikingRewardsManager.54", "2 шага без ответа"),
                    DataBook.Text("VikingRewardsManager.55", "В начале каждого этажа.")),
                _ => throw new System.InvalidOperationException()
            };
        }
    }

    protected override List<BaseReward> GetRewardsForSet()
    {
        ClearOptions();
        if (Floor == 4)
        {
            OfferPaths();
            return _options;
        }

        bool upgrade = RunFloors.IsUpgrade(Floor);
        var build = _player.Build;
        bool talentFloor = Floor is 5 or 8 or 12 or 16 || Floor >= 22 && (Floor - 22) % 9 == 0;
        if (talentFloor && (build.CanUpgrade(PathTalent.Attack) || build.CanUpgrade(PathTalent.Support)))
        {
            OfferTalents(build);
        }
        if (upgrade && build.DamageUpgrades < RunBuild.MaxDamageUpgrades)
        {
            Offer(EdgeInfo(_player is PlayerArcher), build.UpgradeDamage);
        }
        bool canExpand = build.HealthUpgrades < RunBuild.MaxHealthUpgrades;
        if (upgrade && canExpand)
        {
            OfferHealth(build);
        }
        if (_player.XP < _player.MaxHealth)
        {
            if (Floor > 20)
            {
                OfferHealing("heal4", DataBook.Text("VikingRewardsManager.85", "Сильное лечение"),
                    DataBook.Int("reward.healDeep", 4)); // Сильное лечение
            }
            else if (upgrade)
            {
                OfferHealing("heal3", DataBook.Text("VikingRewardsManager.84", "Большое лечение"),
                    DataBook.Int("reward.healLarge", 3)); // Большое лечение
            }
            else
            {
                OfferHealing("heal2", DataBook.Text("VikingRewardsManager.64", "Лечение"),
                    DataBook.Int("reward.heal", 2)); // Лечение
            }
        }

        bool speedFloor = Floor is 7 or 9 or 13 or 17 || Floor >= 26 && (Floor - 26) % 9 == 0;
        if (speedFloor && _player.Model.Speed < SpeedManager.MaxRank)
        {
            int rank = _player.Model.Speed + 1;
            Offer(SpeedInfo(rank), () => _player.AddSpeed(1));
        }
        if (_options.Count < 3)
        {
            bool armorFloor = Floor < 20 ? Floor % 4 == 3 : Floor % 3 == 2;
            if (armorFloor && build.WardCapacity < Mathf.Min(build.WardLimit, RunBuild.WardUpgrades))
            {
                Offer(ArmorInfo(), build.UpgradeArmor);
            }
            else if (build.WardCapacity < build.WardLimit)
            {
                Offer("ward", DataBook.Text("VikingRewardsManager.75", "Оберег"), RewardCategory.Protection, SagaArt.Symbol(5), DataBook.Format("VikingRewardsManager.76", $"+{RunBuild.FloorWard} к броне"),
                    DataBook.Text("VikingRewardsManager.77", "Синих сердец не может быть больше, чем красных."), NextFloor, () => _player.NextBonus = FloorBonus.Block);
            }
            else if (_options.Count == 0 && canExpand)
            {
                OfferHealth(build);
            }
        }
        if (_options.Count < 3)
        {
            Offer("dash", DataBook.Text("VikingRewardsManager.78", "Рывок"), RewardCategory.Agility, SagaArt.Symbol(0), DataBook.Text("VikingRewardsManager.79", "Два шага подряд"),
                DataBook.Text("VikingRewardsManager.80", "Нажми «Рывок» слева, когда захочешь пройти дважды."), NextFloor, () => _player.NextBonus = FloorBonus.FreeStep);
        }
        if (_options.Count < 3)
        {
            Offer("strike", DataBook.Text("VikingRewardsManager.81", "Натиск"), RewardCategory.Damage, SagaArt.Symbol(4), DataBook.Format("VikingRewardsManager.82", $"+{RunBuild.StrikeDamage} к первой атаке"),
                DataBook.Format("VikingRewardsManager.83", $"+{RunBuild.StrikeHeal} сердце за первую победу."), NextFloor, () => _player.NextBonus = FloorBonus.Strike);
        }

        PrepareTalentPages(build);
        if (Fellowship.RogerActive)
        {
            Offer(RogerInfo(), Fellowship.TrainRoger);
        }
        return _options;
    }

    private static string Ranked(string name, int rank) => name + (rank == 1 ? " I" : " II");

    internal static UpgradeInfo EdgeInfo(bool bow)
    {
        return new UpgradeInfo("edge", DataBook.Text("VikingRewardsManager.57", "Заточка"), RewardCategory.Damage, () => SagaArt.Symbol(bow ? 7 : 1), DataBook.Text("VikingRewardsManager.58", "+1 к урону"),
            bow ? DataBook.Text("VikingRewardsManager.59", "Для лука.") : DataBook.Text("VikingRewardsManager.60", "Для топора."), FullRun);
    }

    internal static UpgradeInfo HealthInfo()
    {
        return new UpgradeInfo("heart", DataBook.Text("VikingRewardsManager.61", "Закалка"), RewardCategory.Health, () => SagaArt.Item(8), DataBook.Text("VikingRewardsManager.62", "+1 сердце"),
            DataBook.Text("VikingRewardsManager.63", "Запас здоровья станет больше."), FullRun);
    }

    internal static UpgradeInfo ArmorInfo()
    {
        return new UpgradeInfo("armor", DataBook.Text("VikingRewardsManager.72", "Доспех"), RewardCategory.Protection, () => RewardArt.Armor, DataBook.Text("VikingRewardsManager.73", "+1 к броне"),
            DataBook.Text("VikingRewardsManager.74", "Синее сердце вернётся в начале каждого этажа."), FullRun);
    }

    internal static UpgradeInfo SpeedInfo(int rank)
    {
        int period = SpeedManager.Interval(rank);
        return new UpgradeInfo("speed" + rank, Ranked(DataBook.Text("VikingRewardsManager.68", "Двойной ход"), rank),
            RewardCategory.Agility, () => SagaArt.Symbol(0), DataBook.Format("VikingRewardsManager.69", $"Каждый {period}-й ход"),
            DataBook.Text("VikingRewardsManager.70", "Действуй дважды до ответа врагов."), DataBook.Format("VikingRewardsManager.71", $"Уровень {rank}/{SpeedManager.MaxRank} · {FullRun}"));
    }

    internal static UpgradeInfo RogerInfo()
    {
        int health = DataBook.Int("reward.rogerHealth", 1);
        int power = DataBook.Int("reward.rogerPower", 1);
        return new UpgradeInfo("roger", DataBook.Text("VikingRewardsManager.86", "Сила Роджера"), RewardCategory.Ally, () => Fellowship.Portrait(2),
            DataBook.Format("VikingRewardsManager.87", $"Здоровье +{health}, урон +{power}"),
            DataBook.Text("VikingRewardsManager.88", "Призывай его на каждом этаже."), FullRun);
    }

    private void OfferHealth(RunBuild build)
    {
        Offer(HealthInfo(), () =>
            {
                build.UpgradeHealth();
                _player.PlusMaxXP(1);
            });
    }

    private void OfferHealing(string id, string name, int amount)
    {
        Offer(id, name, RewardCategory.Health, SagaArt.Item(8), DataBook.Format("VikingRewardsManager.65", $"До {amount} сердец"),
            DataBook.Text("VikingRewardsManager.66", "Верни потерянное здоровье."), DataBook.Text("VikingRewardsManager.67", "Сразу"), () => _player.Heal(amount));
    }

    protected override void ProcessingPlayerRewardChouse(PlayerChouseReward choice)
    {
        var current = _pageCards.Count > 0 ? _pageCards : _options;
        if (!gameObject.activeInHierarchy || !current.Contains(choice.Reward))
        {
            return;
        }
        BootStrap.MusicManager.PlaySound("Button");
        choice.Reward.Action();
        if (choice.Reward == _trioCard)
        {
            return;
        }
        ClearOptions();
        gameObject.SetActive(false);
        BootStrap.EventBus.Raise(new NextLevel());
    }

    private void ClearOptions()
    {
        ClearTalentPages();
        foreach (var reward in _options)
        {
            Destroy(reward);
        }
        _options.Clear();
    }

    private void OnDestroy()
    {
        ClearOptions();
    }
}
