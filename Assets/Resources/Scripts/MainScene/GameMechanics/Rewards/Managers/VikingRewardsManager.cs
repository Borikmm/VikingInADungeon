using System.Collections.Generic;
using UnityEngine;

public class VikingRewardsManager : BaseRewardsManager
{
    public List<BaseLineReward> BerserlRewards = new();

    private static string NextFloor => DataBook.Text("VikingRewardsManager.01", "Следующий этаж");
    private static string FullRun => DataBook.Text("VikingRewardsManager.02", "До конца забега");

    private static Rarity Tier(int value) => (Rarity)(Mathf.Clamp(value, 1, 5) - 1);
    private readonly List<BaseReward> _options = new();

    protected override void InitHandlers()
    {
    }

    private void Offer(string name, RewardCategory category, Sprite icon, string effect, string text,
        string duration, System.Action action, string warning = null, Rarity? rarity = null)
    {
        _options.Add(RunReward.Create(name, category, icon, effect, text, duration, action, warning, rarity));
    }

    private void OfferPaths()
    {
        if (_player is PlayerArcher)
        {
            SetHeading(DataBook.Text("VikingRewardsManager.03", "Выбери свой путь"), DataBook.Format("VikingRewardsManager.04", $"Лук получит +{RunBuild.PathDamage} к урону"));
            Offer(DataBook.Text("VikingRewardsManager.05", "Снайпер"), RewardCategory.Damage, SagaArt.Symbol(7), DataBook.Format("VikingRewardsManager.06", $"+{RunBuild.AimDamage} к выстрелу"),
                DataBook.Text("VikingRewardsManager.07", "Нажми «Ждать», чтобы прицелиться. Следующий выстрел станет сильнее."),
                null, () => _player.ChoosePath(HeroPath.Sniper));
            Offer(DataBook.Text("VikingRewardsManager.08", "Следопыт"), RewardCategory.Arrows, HubArt.Portrait(HeroPath.Scout, true, Expedition.Skin?.Tier ?? 0), DataBook.Text("VikingRewardsManager.09", "+1 стрела"),
                 DataBook.Format("VikingRewardsManager.10", $"В бою получает стрелу за каждые {RunBuild.ScoutSteps} шага."),
                null, () => _player.ChoosePath(HeroPath.Scout));
            return;
        }

        SetHeading(DataBook.Text("VikingRewardsManager.11", "Выбери свой путь"), DataBook.Format("VikingRewardsManager.12", $"Топор получит +{RunBuild.PathDamage} к урону"));
        Offer(DataBook.Text("VikingRewardsManager.13", "Берсерк"), RewardCategory.Damage, HubArt.Portrait(HeroPath.Berserker, false, Expedition.Skin?.Tier ?? 0), DataBook.Format("VikingRewardsManager.14", $"+{RunBuild.BerserkerHealth} сердца"),
            DataBook.Text("VikingRewardsManager.15", "Может бить в ближнем бою сразу двух врагов. И при убийстве сразу двоих лечит два сердца."),
            null, () => _player.ChoosePath(HeroPath.Berserker), DataBook.Text("VikingRewardsManager.16", "Урон по игроку УДВОЕН."));
        Offer(DataBook.Text("VikingRewardsManager.17", "Страж"), RewardCategory.Protection, HubArt.Portrait(HeroPath.Guardian, false, Expedition.Skin?.Tier ?? 0), DataBook.Format("VikingRewardsManager.18", $"+{RunBuild.GuardianHealth} сердца"),
            DataBook.Text("VikingRewardsManager.19", "Может отбить один удар ценой щита.\nПри ранении\nотвечает ударом."),
            null, () => _player.ChoosePath(HeroPath.Guardian));
        Offer(DataBook.Text("VikingRewardsManager.20", "Метатель"), RewardCategory.Range, HubArt.Portrait(HeroPath.Thrower, false, Expedition.Skin?.Tier ?? 0),
            DataBook.Text("VikingRewardsManager.21", "Может бросать на\nтри клетки вдаль."), DataBook.Text("VikingRewardsManager.22", "При ожидании возвращает топор обратно."),
            null, () => _player.ChoosePath(HeroPath.Thrower));
    }

    private void OfferTalents(RunBuild build)
    {
        SetHeading(PathGuide.Title(_player), DataBook.Text("VikingRewardsManager.23", "Таланты действуют до конца забега"));
        int first = DataBook.Int("rarity.talent", 3); // Редкость первого ранга таланта от 1 до 5
        int second = DataBook.Int("rarity.mastery", 5); // Редкость второго ранга таланта от 1 до 5
        if (build.CanUpgrade(PathTalent.Attack))
        {
            int rank = build.AttackRank + 1;
            var (name, icon, effect, detail) = build.Path switch
            {
                HeroPath.Berserker => (DataBook.Text("VikingRewardsManager.24", "Ярость"), SagaArt.Symbol(1), DataBook.Format("VikingRewardsManager.25", $"+{rank * RunBuild.FuryBonus} к урону"),
                    DataBook.Text("VikingRewardsManager.26", "После ранения следующая атака топором сильнее.")),
                HeroPath.Guardian => (DataBook.Text("VikingRewardsManager.27", "Отпор"), HubArt.Portrait(HeroPath.Guardian, false, Expedition.Skin?.Tier ?? 0), DataBook.Format("VikingRewardsManager.28", $"Ответный удар — {RunBuild.Counter + rank * RunBuild.ReturnBonus}"),
                    DataBook.Format("VikingRewardsManager.29", $"По боссу — {RunBuild.CounterBoss + rank * RunBuild.ReturnBonus} урона.")),
                HeroPath.Thrower => (DataBook.Text("VikingRewardsManager.30", "Размах"), SagaArt.Symbol(2), DataBook.Format("VikingRewardsManager.31", $"+{rank * RunBuild.ThrowBonus} к урону"), DataBook.Text("VikingRewardsManager.32", "Только при броске топора.")),
                HeroPath.Sniper => (DataBook.Text("VikingRewardsManager.33", "Засада"), SagaArt.Symbol(7), DataBook.Text("VikingRewardsManager.34", "Сразу с прицелом"), rank == 1
                    ? DataBook.Format("VikingRewardsManager.35", $"Выстрелов с прицелом на этаже — {RunBuild.AimCharges}.") : DataBook.Format("VikingRewardsManager.36", $"Выстрелов с прицелом на этаже — {RunBuild.AimCharges * rank}.")),
                HeroPath.Scout => (DataBook.Text("VikingRewardsManager.37", "На бегу"), SagaArt.Symbol(7), DataBook.Format("VikingRewardsManager.38", $"+{rank * RunBuild.ScoutBonus} к выстрелу"), DataBook.Text("VikingRewardsManager.39", "Стреляй сразу после шага.")),
                _ => throw new System.InvalidOperationException()
            };
            Offer(name, RewardCategory.Damage, icon, effect, detail, DataBook.Format("VikingRewardsManager.40", $"Талант {rank}/2"),
                () => build.Upgrade(PathTalent.Attack), rarity: Tier(rank == 1 ? first : second));
        }

        if (build.CanUpgrade(PathTalent.Support))
        {
            int rank = build.SupportRank + 1;
            var (name, category, icon, effect, detail) = build.Path switch
            {
                HeroPath.Berserker => (DataBook.Text("VikingRewardsManager.41", "Стойкость"), RewardCategory.Protection, SagaArt.Symbol(5),
                    DataBook.Format("VikingRewardsManager.42", $"−{rank * RunBuild.GuardBonus} к урону по тебе"), DataBook.Text("VikingRewardsManager.43", "Первый удар на каждом этаже.")),
                HeroPath.Guardian => (DataBook.Text("VikingRewardsManager.44", "Оплот"), RewardCategory.Protection, GuardianShield.Icon,
                    DataBook.Format("VikingRewardsManager.45", $"Блоков щитом — {RunBuild.ShieldUses}"), rank == 1 ? DataBook.Text("VikingRewardsManager.46", "После последнего удара щит упадёт.") : DataBook.Format("VikingRewardsManager.47", $"Каждый удар слабее на {RunBuild.ShieldBlock}.")),
                HeroPath.Sniper => (DataBook.Text("VikingRewardsManager.48", "Колчан"), RewardCategory.Arrows, SagaArt.Item(6),
                    DataBook.Format("VikingRewardsManager.49", $"+{RunBuild.WaitArrows + rank} стрелы"), DataBook.Format("VikingRewardsManager.50", $"Нажми «Ждать». В колчане до {RunBuild.Capacity} стрел.")),
                HeroPath.Thrower or HeroPath.Scout => (build.Path == HeroPath.Scout ? DataBook.Text("VikingRewardsManager.51", "Прыть") : DataBook.Text("VikingRewardsManager.52", "Ловкость"),
                    RewardCategory.Agility, SagaArt.Symbol(0), rank == 1 ? DataBook.Text("VikingRewardsManager.53", "1 шаг без ответа") : DataBook.Text("VikingRewardsManager.54", "2 шага без ответа"),
                    DataBook.Text("VikingRewardsManager.55", "В начале каждого этажа.")),
                _ => throw new System.InvalidOperationException()
            };
            Offer(name, category, icon, effect, detail, DataBook.Format("VikingRewardsManager.56", $"Талант {rank}/2"),
                () => build.Upgrade(PathTalent.Support), rarity: Tier(rank == 1 ? first : second));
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
        if (build.Path != HeroPath.None && Floor is 5 or 8 or 12 or 16)
        {
            OfferTalents(build);
        }
        if (upgrade && build.DamageUpgrades < RunBuild.MaxDamageUpgrades)
        {
            bool bow = _player is PlayerArcher;
            Offer(DataBook.Text("VikingRewardsManager.57", "Заточка"), RewardCategory.Damage, SagaArt.Symbol(bow ? 7 : 1), DataBook.Text("VikingRewardsManager.58", "+1 к урону"),
                bow ? DataBook.Text("VikingRewardsManager.59", "Для лука.") : DataBook.Text("VikingRewardsManager.60", "Для топора."), FullRun, build.UpgradeDamage,
                rarity: Tier(DataBook.Int("rarity.edge", 4))); // Редкость Заточки от 1 до 5
        }
        if (upgrade && build.HealthUpgrades < RunBuild.MaxHealthUpgrades)
        {
            Offer(DataBook.Text("VikingRewardsManager.61", "Закалка"), RewardCategory.Health, SagaArt.Item(8), DataBook.Text("VikingRewardsManager.62", "+1 сердце"),
                DataBook.Text("VikingRewardsManager.63", "Запас здоровья станет больше."), FullRun, () =>
                {
                    build.UpgradeHealth();
                    _player.PlusMaxXP(1);
                }, rarity: Tier(DataBook.Int("rarity.heart", 4))); // Редкость Закалки от 1 до 5
        }
        if (_player.XP < _player.MaxHealth)
        {
            int amount = upgrade
                ? DataBook.Int("reward.healLarge", 3) // Лечение на этажах с улучшением
                : DataBook.Int("reward.heal", 2); // Обычное лечение
            Offer(DataBook.Text("VikingRewardsManager.64", "Лечение"), RewardCategory.Health, SagaArt.Item(8), DataBook.Format("VikingRewardsManager.65", $"До {amount} сердец"),
                DataBook.Text("VikingRewardsManager.66", "Верни потерянное здоровье."), DataBook.Text("VikingRewardsManager.67", "Сразу"), () => _player.Heal(amount),
                rarity: Tier(DataBook.Int("rarity.heal", 1))); // Редкость Лечения от 1 до 5
        }
        if (Floor is 7 or 9 or 13 or 17 && _player.Model.Speed < SpeedManager.MaxRank)
        {
            int rank = _player.Model.Speed + 1;
            int period = SpeedManager.Interval(rank);
            Offer(DataBook.Text("VikingRewardsManager.68", "Двойной ход"), RewardCategory.Agility, SagaArt.Symbol(0), DataBook.Format("VikingRewardsManager.69", $"Каждый {period}-й ход"),
                DataBook.Text("VikingRewardsManager.70", "Действуй дважды до ответа врагов."), DataBook.Format("VikingRewardsManager.71", $"Уровень {rank}/{SpeedManager.MaxRank} · {FullRun}"),
                () => _player.AddSpeed(1), rarity: Tier(DataBook.Int("rarity.speed", 4))); // Редкость Двойного хода от 1 до 5
        }
        if (_options.Count < 3)
        {
            if (Floor % 4 == 3 && build.WardCapacity < Mathf.Min(build.WardLimit, RunBuild.WardUpgrades))
            {
                Offer(DataBook.Text("VikingRewardsManager.72", "Доспех"), RewardCategory.Protection, RewardArt.Armor, DataBook.Text("VikingRewardsManager.73", "+1 к броне"),
                    DataBook.Text("VikingRewardsManager.74", "Синее сердце вернётся в начале каждого этажа."), FullRun, build.UpgradeArmor,
                    rarity: Tier(DataBook.Int("rarity.armor", 4))); // Редкость Доспеха от 1 до 5
            }
            else
            {
                int amount = Mathf.Min(build.WardLimit - build.WardCapacity, RunBuild.FloorWard);
                if (amount > 0)
                {
                    Offer(DataBook.Text("VikingRewardsManager.75", "Оберег"), RewardCategory.Protection, SagaArt.Symbol(5), DataBook.Format("VikingRewardsManager.76", $"+{amount} к броне"),
                        DataBook.Text("VikingRewardsManager.77", "Сначала урон снимает синие сердца."), NextFloor, () => _player.NextBonus = FloorBonus.Block,
                        rarity: Tier(DataBook.Int("rarity.ward", 1))); // Редкость Оберега от 1 до 5
                }
            }
        }
        if (_options.Count < 3)
        {
            Offer(DataBook.Text("VikingRewardsManager.78", "Рывок"), RewardCategory.Agility, SagaArt.Symbol(0), DataBook.Text("VikingRewardsManager.79", "Два шага подряд"),
                DataBook.Text("VikingRewardsManager.80", "Нажми «Рывок» слева, когда захочешь пройти дважды."), NextFloor, () => _player.NextBonus = FloorBonus.FreeStep,
                rarity: Tier(DataBook.Int("rarity.dash", 2))); // Редкость Рывка от 1 до 5
        }
        if (_options.Count < 3)
        {
            Offer(DataBook.Text("VikingRewardsManager.81", "Натиск"), RewardCategory.Damage, SagaArt.Symbol(4), DataBook.Format("VikingRewardsManager.82", $"+{RunBuild.StrikeDamage} к первой атаке"),
                DataBook.Format("VikingRewardsManager.83", $"+{RunBuild.StrikeHeal} сердце за первую победу."), NextFloor, () => _player.NextBonus = FloorBonus.Strike,
                rarity: Tier(DataBook.Int("rarity.strike", 3))); // Редкость Натиска от 1 до 5
        }
        return _options;
    }

    protected override void ProcessingPlayerRewardChouse(PlayerChouseReward choice)
    {
        if (!_options.Contains(choice.Reward) || !gameObject.activeInHierarchy)
        {
            return;
        }
        BootStrap.MusicManager.PlaySound("Button");
        choice.Reward.Action();
        ClearOptions();
        gameObject.SetActive(false);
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
