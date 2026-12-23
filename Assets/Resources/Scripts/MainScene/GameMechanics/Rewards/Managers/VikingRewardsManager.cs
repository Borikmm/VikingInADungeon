using System.Collections.Generic;
using UnityEngine;

public class VikingRewardsManager : BaseRewardsManager
{
    public List<BaseLineReward> BerserlRewards = new();

    private const string NextFloor = "Следующий этаж";
    private const string FullRun = "До конца забега";
    private readonly List<BaseReward> _options = new();

    protected override void InitHandlers()
    {
    }

    private void Offer(string name, RewardCategory category, Sprite icon, string effect, string text,
        string duration, System.Action action, string warning = null)
    {
        _options.Add(RunReward.Create(name, category, icon, effect, text, duration, action, warning));
    }

    private void OfferPaths()
    {
        if (_player is PlayerArcher)
        {
            SetHeading("Выбери свой путь", "Лук получит +1 к урону");
            Offer("Снайпер", RewardCategory.Damage, SagaArt.Symbol(7), "+4 к выстрелу",
                "Нажми «Ждать», чтобы прицелиться. Следующий выстрел станет сильнее.",
                null, () => _player.ChoosePath(HeroPath.Sniper));
            Offer("Следопыт", RewardCategory.Arrows, SagaArt.Actor(1), "+1 стрела",
                "В бою получает стрелу за каждые два шага.",
                null, () => _player.ChoosePath(HeroPath.Scout));
            return;
        }

        SetHeading("Выбери свой путь", "Топор получит +1 к урону");
        Offer("Берсерк", RewardCategory.Damage, SagaArt.VikingPortrait(HeroPath.Berserker), "+3 сердца",
            "Может бить в ближнем бою сразу двух врагов. И при убийстве сразу двоих лечит два сердца.",
            null, () => _player.ChoosePath(HeroPath.Berserker), "Урон по игроку УДВОЕН.");
        Offer("Страж", RewardCategory.Protection, SagaArt.VikingPortrait(HeroPath.Guardian), "+2 сердца",
            "Может отбить один удар ценой щита.\nПри ранении\nотвечает ударом.",
            null, () => _player.ChoosePath(HeroPath.Guardian));
        Offer("Метатель", RewardCategory.Range, SagaArt.VikingPortrait(HeroPath.Thrower),
            "Может бросать на\nтри клетки вдаль.", "При ожидании возвращает топор обратно.",
            null, () => _player.ChoosePath(HeroPath.Thrower));
    }

    private void OfferTalents(RunBuild build)
    {
        SetHeading(PathGuide.Title(_player), "Таланты действуют до конца забега");
        if (build.CanUpgrade(PathTalent.Attack))
        {
            int rank = build.AttackRank + 1;
            var (name, icon, effect, detail) = build.Path switch
            {
                HeroPath.Berserker => ("Ярость", SagaArt.Symbol(1), $"+{rank} к урону",
                    "После ранения следующая атака топором сильнее."),
                HeroPath.Guardian => ("Отпор", SagaArt.VikingPortrait(HeroPath.Guardian), $"Ответный удар — {1 + rank}",
                    $"По боссу — {2 + rank} урона."),
                HeroPath.Thrower => ("Размах", SagaArt.Symbol(2), $"+{rank} к урону", "Только при броске топора."),
                HeroPath.Sniper => ("Засада", SagaArt.Symbol(7), "Сразу с прицелом", rank == 1
                    ? "Первый выстрел на каждом этаже." : "Первые два выстрела на каждом этаже."),
                HeroPath.Scout => ("На бегу", SagaArt.Symbol(7), $"+{rank} к выстрелу", "Стреляй сразу после шага."),
                _ => throw new System.InvalidOperationException()
            };
            Offer(name, RewardCategory.Damage, icon, effect, detail, $"Талант {rank}/2",
                () => build.Upgrade(PathTalent.Attack));
        }

        if (build.CanUpgrade(PathTalent.Support))
        {
            int rank = build.SupportRank + 1;
            var (name, category, icon, effect, detail) = build.Path switch
            {
                HeroPath.Berserker => ("Стойкость", RewardCategory.Protection, SagaArt.Symbol(5),
                    $"−{rank} к урону по тебе", "Первый удар на каждом этаже."),
                HeroPath.Guardian => ("Оплот", RewardCategory.Protection, GuardianShield.Icon,
                    "Щит на два удара", rank == 1 ? "После второго удара щит упадёт." : "Каждый удар слабее на 2."),
                HeroPath.Sniper => ("Колчан", RewardCategory.Arrows, SagaArt.Item(6),
                    $"+{1 + rank} стрелы", $"Нажми «Ждать». В колчане до {RunBuild.Capacity} стрел."),
                HeroPath.Thrower or HeroPath.Scout => (build.Path == HeroPath.Scout ? "Прыть" : "Ловкость",
                    RewardCategory.Agility, SagaArt.Symbol(0), rank == 1 ? "1 шаг без ответа" : "2 шага без ответа",
                    "В начале каждого этажа."),
                _ => throw new System.InvalidOperationException()
            };
            Offer(name, category, icon, effect, detail, $"Талант {rank}/2", () => build.Upgrade(PathTalent.Support));
        }
    }

    protected override List<BaseReward> GetRewardsForSet()
    {
        ClearOptions();
        if (Floor == 3)
        {
            OfferPaths();
            return _options;
        }

        bool upgrade = RunFloors.IsUpgrade(Floor);
        var build = _player.Build;
        if (build.Path != HeroPath.None && Floor is 4 or 8 or 12 or 16)
        {
            OfferTalents(build);
        }
        if (upgrade && build.DamageUpgrades < 2)
        {
            bool bow = _player is PlayerArcher;
            Offer("Заточка", RewardCategory.Damage, SagaArt.Symbol(bow ? 7 : 1), "+1 к урону",
                bow ? "Для лука." : "Для топора.", FullRun, build.UpgradeDamage);
        }
        if (upgrade && build.HealthUpgrades < 2)
        {
            Offer("Закалка", RewardCategory.Health, SagaArt.Item(8), "+1 сердце",
                "Запас здоровья станет больше.", FullRun, () =>
                {
                    build.UpgradeHealth();
                    _player.PlusMaxXP(1);
                });
        }
        if (_player.XP < _player.MaxHealth)
        {
            int amount = upgrade ? 3 : 2;
            Offer("Лечение", RewardCategory.Health, SagaArt.Item(8), $"До {amount} сердец",
                "Верни потерянное здоровье.", "Сразу", () => _player.Heal(amount));
        }
        if (Floor is 5 or 9 or 13 or 17 && _player.Model.Speed < SpeedManager.MaxRank)
        {
            int rank = _player.Model.Speed + 1;
            int period = SpeedManager.Interval(rank);
            Offer("Двойной ход", RewardCategory.Agility, SagaArt.Symbol(0), $"Каждый {period}-й ход",
                "Действуй дважды до ответа врагов.", $"Уровень {rank}/{SpeedManager.MaxRank} · {FullRun}",
                () => _player.AddSpeed(1));
        }
        if (_options.Count < 3)
        {
            Offer("Оберег", RewardCategory.Protection, SagaArt.Symbol(5), "−1 к урону по тебе",
                "Только первый удар.", NextFloor, () => _player.NextBonus = FloorBonus.Block);
        }
        if (_options.Count < 3)
        {
            Offer("Рывок", RewardCategory.Agility, SagaArt.Symbol(0), "1 шаг без ответа",
                "После твоего первого шага враги не ходят.", NextFloor, () => _player.NextBonus = FloorBonus.FreeStep);
        }
        if (_options.Count < 3)
        {
            Offer("Натиск", RewardCategory.Damage, SagaArt.Symbol(4), "+3 к первой атаке",
                "+1 сердце за первую победу.", NextFloor, () => _player.NextBonus = FloorBonus.Strike);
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
