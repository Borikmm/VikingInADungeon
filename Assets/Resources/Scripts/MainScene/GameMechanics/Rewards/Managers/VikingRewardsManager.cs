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
        // All rewards now use the same row of cards.
    }

    internal static Rarity? Tier(string id)
    {
        // Every ID is one row in the workbook. Choosing a path has no rarity.
        int fallback = id switch
        {
            "heal2" or "ward" or "gold" or "dash" or "strike" => 1,
            "heal3" or "edge" or "heart" or "power" => 2,
            "heal4" or "fury1" or "guard1" or "riposte1" or
                "bastion1" or "swing1" or "agility1" or "ambush1" or "quiver1" or "movingShot1" or "haste1" => 3,
            "armor" or "speed1" or "speed2" or "roger" => 4,
            "fury2" or "fury3" or "fury4" or "guard2" or "guard3" or "guard4" or "riposte2" or "bastion2" or "bastion3" or "swing2" or
                "agility2" or "agility3" or "agility4" or "ambush2" or "quiver2" or "movingShot2" or "haste2" => 5,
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

    private void Offer(UpgradeInfo info, System.Action action, HeroPath? owner = null)
    {
        Offer(info.Id, info.Name, info.Category, info.Icon(), info.Effect, info.Description, info.Duration, () =>
        {
            action();
            var history = BootStrap.GameInfoManager.Pack.Journey;
            Expedition.Save(history.Remember(info.Id));
        }, info.Warning);
        ((RunReward)_options[_options.Count - 1]).TalentOwner = owner;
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
            SetHeading(DataBook.Text("VikingRewardsManager.11", "Выбери свой путь"), string.Empty);
        }
        foreach (var path in TalentTree.Paths(archer))
        {
            Offer(PathInfo(path), () =>
            {
                _player.ChoosePath(path);
                BootStrap.GameInfoManager.Pack.Stats.Choose(path);
            });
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
            HeroPath.Berserker => new UpgradeInfo("berserker", DataBook.Text("VikingRewardsManager.13", "Берсерк"), RewardCategory.Damage, () => HubArt.Portrait(HeroPath.Berserker, false, Expedition.Skin?.Tier ?? 0),
                DataBook.Format("VikingRewardsManager.14", $"+{RunBuild.BerserkerHealth} сердца · +{RunBuild.PathDamage} к урону"),
                DataBook.Text("VikingRewardsManager.15", "Может бить в ближнем бою сразу двух врагов. И при убийстве сразу двоих лечит два сердца."),
                warning: DataBook.Text("VikingRewardsManager.16", "Урон по игроку УДВОЕН.")),
            HeroPath.Guardian => new UpgradeInfo("guardian", DataBook.Text("VikingRewardsManager.17", "Страж"), RewardCategory.Protection, () => HubArt.Portrait(HeroPath.Guardian, false, Expedition.Skin?.Tier ?? 0), DataBook.Format("VikingRewardsManager.18", $"+{RunBuild.GuardianHealth} сердца"),
                DataBook.Text("VikingRewardsManager.19", "Может отбить один удар ценой щита.\nПри ранении\nотвечает ударом.")),
            HeroPath.Thrower => new UpgradeInfo("thrower", DataBook.Text("VikingRewardsManager.20", "Метатель"), RewardCategory.Range, () => HubArt.Portrait(HeroPath.Thrower, false, Expedition.Skin?.Tier ?? 0),
                DataBook.Format("VikingRewardsManager.21", $"+{RunBuild.PathDamage} к урону броска"),
                DataBook.Text("VikingRewardsManager.22", "Топор летит на три клетки и возвращается в руку при ожидании.")),
            _ => throw new System.ArgumentOutOfRangeException(nameof(path))
        };
    }

    internal static UpgradeInfo TalentInfo(HeroPath path, PathTalent talent, int rank)
    {
        if (talent == PathTalent.Attack)
        {
            UpgradeInfo Attack(string id, string name, string effect, string detail) =>
                new(id + rank, Ranked(name, rank), RewardCategory.Damage, () => TalentArt.Get(id),
                    TalentText.Emphasize(effect), TalentText.Emphasize(detail),
                    path == HeroPath.Berserker
                        ? DataBook.Format("VikingRewardsManager.71", $"Уровень {rank}/{RunBuild.MaxRank(path, talent)} · {FullRun}")
                        : DataBook.Format("VikingRewardsManager.40", $"Уровень {rank}/2"));

            return path switch
            {
                HeroPath.Berserker => Attack("fury", DataBook.Text("VikingRewardsManager.24", "Боевой клич"),
                    DataBook.Text("VikingRewardsManager.25", "Раз за этаж"),
                    DataBook.Format("card.fury" + rank + ".info",
                        $"Без траты хода притяни врагов на соседние клетки. Целей до {RunBuild.CryTargets(rank)}, дальность — {RunBuild.CryRange(rank)} кл.")),
                HeroPath.Guardian => Attack("riposte", DataBook.Text("VikingRewardsManager.27", "Отпор"), DataBook.Format("VikingRewardsManager.28", $"В ответ — {RunBuild.Counter + rank * RunBuild.ReturnBonus} урона"),
                    DataBook.Format("card.riposte" + rank + ".info", $"Если враг отнимет красное сердце, ты ударишь в ответ. Босс получит {RunBuild.CounterBoss + rank * RunBuild.ReturnBonus} урона.")),
                HeroPath.Thrower => Attack("swing", DataBook.Text("VikingRewardsManager.30", "Размах"), DataBook.Format("VikingRewardsManager.31", $"+{rank * RunBuild.ThrowBonus} к урону"), DataBook.Text("card.swing" + rank + ".info", "Каждый бросок топора нанесёт больше урона.")),
                HeroPath.Sniper => Attack("ambush", DataBook.Text("VikingRewardsManager.33", "Засада"), DataBook.Text("VikingRewardsManager.34", "Сразу с прицелом"), rank == 1
                    ? DataBook.Format("card.ambush" + rank + ".info", $"На каждом этаже ты начинаешь бой с прицелом. Усиленных выстрелов — {RunBuild.AimCharges}.") : DataBook.Format("card.ambush" + rank + ".info", $"На каждом этаже ты начинаешь бой с прицелом. Усиленных выстрелов — {RunBuild.AimCharges * rank}.")),
                HeroPath.Scout => Attack("movingShot", DataBook.Text("VikingRewardsManager.37", "На бегу"), DataBook.Format("VikingRewardsManager.38", $"+{rank * RunBuild.ScoutBonus} к урону"), DataBook.Text("card.movingShot" + rank + ".info", "Выстрел сразу после шага нанесёт больше урона.")),
                _ => throw new System.InvalidOperationException()
            };
        }
        else
        {
            UpgradeInfo Support(string id, string name, RewardCategory category, string effect, string detail) =>
                new(id + rank, Ranked(name, rank), category, () => TalentArt.Get(id),
                    TalentText.Emphasize(effect), TalentText.Emphasize(detail),
                    path is HeroPath.Thrower or HeroPath.Guardian or HeroPath.Berserker
                        ? DataBook.Format("VikingRewardsManager.71", $"Уровень {rank}/{RunBuild.MaxRank(path, talent)} · {FullRun}")
                        : DataBook.Format("VikingRewardsManager.56", $"Уровень {rank}/2"));

            return path switch
            {
                HeroPath.Berserker => Support("guard", DataBook.Text("VikingRewardsManager.41", "Стойкость"), RewardCategory.Protection,
                    DataBook.Text("VikingRewardsManager.42", "Защита в начале боя"),
                    DataBook.Format("card.guard" + rank + ".info",
                        $"В начале этажа снижай урон от ударов врагов на {RunBuild.GuardReduction(rank)}. Защищено ударов — {RunBuild.GuardHits(rank)}.")),
                HeroPath.Guardian => Support("bastion", DataBook.Text("VikingRewardsManager.44", "Оплот"), RewardCategory.Protection,
                    DataBook.Format("VikingRewardsManager.45", $"Блоков щитом — {RunBuild.ShieldUses}"), rank switch
                    {
                        1 => DataBook.Text("card.bastion1.info", "Щит поглотит 1 ед. урона от каждого удара. Упавший щит можно поднять снова."),
                        2 => DataBook.Format("card.bastion2.info", $"Щит поглотит до {RunBuild.ShieldBlock} урона от каждого удара. Упавший щит можно поднять снова."),
                        _ => DataBook.Text("card.bastion3.info", "Каждый блок полностью поглощает урон от одного удара.")
                    }),
                HeroPath.Sniper => Support("quiver", DataBook.Text("VikingRewardsManager.48", "Колчан"), RewardCategory.Arrows,
                    DataBook.Format("VikingRewardsManager.49", $"Стрел за «Ждать» — {RunBuild.WaitArrows + rank}"), DataBook.Format("card.quiver" + rank + ".info", $"При ожидании ты пополняешь колчан. В нём помещается до {RunBuild.Capacity} стрел.")),
                HeroPath.Thrower => Support("agility", DataBook.Text("VikingRewardsManager.52", "Ловкость"),
                    RewardCategory.Agility,
                    DataBook.Format("VikingRewardsManager.69", $"Каждый {SpeedManager.AgilityInterval(rank)}-й ход"),
                    DataBook.Text("card.agility" + rank + ".info", "Ты можешь действовать дважды подряд до хода врагов.")),
                HeroPath.Scout => Support("haste", DataBook.Text("VikingRewardsManager.51", "Прыть"),
                    RewardCategory.Agility, rank == 1 ? DataBook.Text("VikingRewardsManager.53", "1 шаг без ответа") : DataBook.Text("VikingRewardsManager.54", "2 шага без ответа"),
                    DataBook.Text("card.haste" + rank + ".info", "После каждого такого шага враги пропустят ход. Шаги вернутся на следующем этаже.")),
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

        int count = TalentOffers.Count(Campaign.BossReward, Temple.Level);
        var deck = new TalentOffers { GuaranteeEpic = Temple.Level == Temple.MaxLevel, Rejected = Rejected };
        AddUpgrades(deck, _player.Build);
        AddTalents(deck, _player.Build);
        int randomSlots = count - _options.Count;
        deck.Skills = _player.Build.Skills;
        deck.Deal(Floor, randomSlots);
        HasAlternatives = deck.HasRemaining;
        if (_options.Count < count)
        {
            // At maximum health, armour and talent ranks, only temporary buffs may remain.
            Offer("gold", DataBook.Text("Temple.Coins", "Сокровища"), RewardCategory.Treasure, HubArt.Coin,
                DataBook.Format("Temple.Prize", $"+{BootStrap.GameInfoManager.Pack.PreviewLoot(Floor)} золота"),
                DataBook.Text("Temple.CoinsHint", "Потрать золото в хабе после поражения."),
                DataBook.Text("VikingRewardsManager.67", "Сразу"), () => Expedition.Collect(Floor));
        }
        if (_options.Count < count)
        {
            // A fully trained hero with full health may be down to three temporary cards and gold.
            var potion = Expedition.Item("power");
            Offer(potion.Id, potion.Name, RewardCategory.Damage, HubArt.Icon(potion),
                DataBook.Format("HubShop.17", $"+{potion.Bonus} к урону"), potion.Description,
                DataBook.Text("VikingRewardsManager.67", "Сразу"),
                () => _player.Build.Empower(DataBook.Int("potion.power", 3), potion.Bonus));
        }
        if (Fellowship.RogerActive)
        {
            Offer(RogerInfo(), Fellowship.TrainRoger);
        }
        return _options;
    }

    private void AddUpgrades(TalentOffers deck, RunBuild build)
    {
        void Regular(string id, System.Action offer) => deck.Add(id, Tier(id).Value, false, offer);

        void Edge() => Offer(EdgeInfo(_player is PlayerArcher), build.UpgradeDamage);
        if (Floor > Campaign.Last)
        {
            // Reserve both choices even on a reroll. A streak of bad rolls must not block scaling.
            Edge();
            OfferHealth(build);
        }
        else
        {
            if (build.DamageUpgrades < RunBuild.MaxDamageUpgrades)
            {
                Regular("edge", Edge);
            }
            if (build.HealthUpgrades < RunBuild.MaxHealthUpgrades)
            {
                Regular("heart", () => OfferHealth(build));
            }
        }
        if (build.WardCapacity < build.WardLimit && build.WardCapacity < RunBuild.WardUpgrades)
        {
            Regular("armor", () => Offer(ArmorInfo(), build.UpgradeArmor));
        }
        if (WoundedAtRoll)
        {
            if (Floor > 20)
            {
                Regular("heal4", () => OfferHealing("heal4", DataBook.Text("VikingRewardsManager.85", "Сильное лечение"),
                    DataBook.Int("reward.healDeep", 4)));
            }
            else if (RunFloors.IsUpgrade(Floor))
            {
                Regular("heal3", () => OfferHealing("heal3", DataBook.Text("VikingRewardsManager.84", "Большое лечение"),
                    DataBook.Int("reward.healLarge", 3)));
            }
            else
            {
                Regular("heal2", () => OfferHealing("heal2", DataBook.Text("VikingRewardsManager.64", "Лечение"),
                    DataBook.Int("reward.heal", 2)));
            }
        }
        if (build.WardCapacity < build.WardLimit)
        {
            Regular("ward", () => Offer("ward", DataBook.Text("VikingRewardsManager.75", "Оберег"), RewardCategory.Protection,
                TalentArt.Get("ward"), TalentText.Emphasize(DataBook.Format("VikingRewardsManager.76", $"+{RunBuild.FloorWard} к броне")),
                DataBook.Text("VikingRewardsManager.77", "Синих сердец не может быть больше, чем красных."), NextFloor,
                () => _player.NextBonus = FloorBonus.Block));
        }
        Regular("dash", () => Offer("dash", DataBook.Text("VikingRewardsManager.78", "Рывок"), RewardCategory.Agility,
            TalentArt.Get("dash"), DataBook.Text("VikingRewardsManager.79", "Два шага подряд"),
            DataBook.Text("VikingRewardsManager.80", "Нажми «Рывок» слева, когда захочешь пройти дважды."), NextFloor,
            () => _player.NextBonus = FloorBonus.FreeStep));
        Regular("strike", () => Offer("strike", DataBook.Text("VikingRewardsManager.81", "Натиск"), RewardCategory.Damage,
            TalentArt.Get("strike"), TalentText.Emphasize(DataBook.Format("VikingRewardsManager.82", $"+{RunBuild.StrikeDamage} к первой атаке")),
            TalentText.Emphasize(DataBook.Format("VikingRewardsManager.83", $"Первое убийство врага восстановит тебе {RunBuild.StrikeHeal} ед. здоровья.")), NextFloor,
            () => _player.NextBonus = FloorBonus.Strike));
    }

    private static string Ranked(string name, int rank) => name + (rank switch
    {
        1 => " I",
        2 => " II",
        3 => " III",
        4 => " IV",
        _ => throw new System.ArgumentOutOfRangeException(nameof(rank))
    });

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
            RewardCategory.Agility, () => TalentArt.Get("speed"), TalentText.Emphasize(DataBook.Format("VikingRewardsManager.69", $"Каждый {period}-й ход")),
            DataBook.Text("card.speed" + rank + ".info", "Ты можешь действовать дважды подряд до хода врагов."), DataBook.Format("VikingRewardsManager.71", $"Уровень {rank}/{SpeedManager.MaxRank} · {FullRun}"));
    }

    internal static UpgradeInfo RogerInfo(bool preview = true)
    {
        int health = DataBook.Int("reward.rogerHealth", 1);
        int power = DataBook.Int("reward.rogerPower", 1);
        string effect;
        if (preview)
        {
            int hp = Fellowship.Health(2);
            int attack = Fellowship.Power(2);
            effect = DataBook.Format("VikingRewardsManager.87", $"Здоровье {hp} → {hp + health} (+{health})\nАтака {attack} → {attack + power} (+{power})");
        }
        else
        {
            effect = DataBook.Format("VikingRewardsManager.RogerGain", $"+{health} к здоровью и +{power} к атаке");
        }
        return new UpgradeInfo("roger", DataBook.Text("VikingRewardsManager.86", "Сила Роджера"), RewardCategory.Ally, () => Fellowship.Portrait(2),
            effect, DataBook.Text("VikingRewardsManager.88", "Роджера можно звать на каждом этаже."), FullRun);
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
        if (!gameObject.activeInHierarchy || !_options.Contains(choice.Reward))
        {
            return;
        }
        BootStrap.MusicManager.PlaySound("RewardChosen");
        choice.Reward.Action();
        DeepRules.Advance(_player.Build.Skills, Floor);
        ClearOptions();
        gameObject.SetActive(false);
        BootStrap.GameInfoManager.Pack.Stats.Rewards++;
        BootStrap.EventBus.Raise(new NextLevel());
    }

    private void ClearOptions()
    {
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
