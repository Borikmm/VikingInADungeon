using System.Collections.Generic;
using UnityEngine;

public class VikingRewardsManager : BaseRewardsManager
{
    public List<BaseLineReward> BerserlRewards = new();

    private const string Axe = "Viking/BerserkFirst";
    private const string Shield = "Viking/Tank/BerserkTank1";
    private const string Step = "SpeedUpReward";
    private const string Heart = "HealReward";

    private readonly List<BaseReward> _options = new();
    private static readonly Color Red = new Color32(143, 49, 27, 255);
    private static readonly Color Green = new Color32(17, 81, 69, 255);
    private static readonly Color Blue = new Color32(33, 61, 74, 255);

    protected override void InitHandlers()
    {
    }

    private void Offer(string name, string text, string art, Color color, System.Action action)
    {
        _options.Add(RunReward.Create(name, text, art, color, action));
    }

    private void OfferPaths()
    {
        if (_player is PlayerArcher)
        {
            Heading.text = "Выбери свой путь. Лук получит +1 к урону";
            Offer("Снайпер", "Пропусти ход, чтобы усилить следующий выстрел на 4.", Axe, Blue,
                () => _player.ChoosePath(HeroPath.Sniper));
            Offer("Следопыт", "В бою за два шага\nполучи стрелу.", Step, Green,
                () => _player.ChoosePath(HeroPath.Scout));
            return;
        }

        Heading.text = "Выбери свой путь. Топор получит +1 к урону";
        Offer("Берсерк", "+3 сердца. Вблизи\nтопор бьёт двоих и\nлечит на 2 за победу.\nУрон по тебе удвоен.", Axe, Red,
            () => _player.ChoosePath(HeroPath.Berserker));
        Offer("Страж", "+2 сердца. Отбей удар\nи подбери щит снова.\nПри ранении\nотвечаешь ударом.", Shield, Blue,
            () => _player.ChoosePath(HeroPath.Guardian));
        Offer("Метатель", "Бросай на 3 клетки.\nНажми «Ждать», чтобы\nвернуть топор.", Step, Green,
            () => _player.ChoosePath(HeroPath.Thrower));
    }

    private void OfferTalents(RunBuild build)
    {
        Heading.text = $"{PathGuide.Title(_player)}. Таланты действуют до конца забега";
        if (build.CanUpgrade(PathTalent.Attack))
        {
            int rank = build.AttackRank + 1;
            var (name, detail) = build.Path switch
            {
                HeroPath.Berserker => ("Ярость", $"После ранения\nследующая атака\nтопором сильнее на {rank}."),
                HeroPath.Guardian => ("Отпор", $"Ответный удар\nнаносит {1 + rank} урона.\nПо боссу — {2 + rank}."),
                HeroPath.Thrower => ("Размах", $"Урон броска\nвырастет на {rank}."),
                HeroPath.Sniper => ("Засада", rank == 1 ? "Первый выстрел\nна каждом этаже\nсразу с прицелом." :
                    "Первые 2 выстрела\nна каждом этаже\nсразу с прицелом."),
                HeroPath.Scout => ("На бегу", $"Выстрел сразу\nпосле шага\nсильнее на {rank}."),
                _ => throw new System.InvalidOperationException()
            };
            Offer(name, $"Талант {rank}/2\n{detail}", Axe, Red, () => build.Upgrade(PathTalent.Attack));
        }
        if (build.CanUpgrade(PathTalent.Support))
        {
            int rank = build.SupportRank + 1;
            var (name, detail) = build.Path switch
            {
                HeroPath.Berserker => ("Стойкость", $"Первый удар по тебе\nна каждом этаже\nслабее на {rank}."),
                HeroPath.Guardian => ("Оплот", rank == 1 ? "Щит выдержит\nдва удара, прежде\nчем упадёт." :
                    "Щит выдержит\nдва удара и ослабит\nкаждый на 2."),
                HeroPath.Sniper => ("Колчан", $"«Ждать» вернёт\n{1 + rank} стрелы. В колчане\nдо {RunBuild.Capacity} стрел."),
                HeroPath.Thrower or HeroPath.Scout => (build.Path == HeroPath.Scout ? "Прыть" : "Ловкость",
                    rank == 1 ? "На каждом этаже\nпервый шаг\nне тратит ход." : "На каждом этаже\nпервые 2 шага\nне тратят ход."),
                _ => throw new System.InvalidOperationException()
            };
            Offer(name, $"Талант {rank}/2\n{detail}", Shield, Green, () => build.Upgrade(PathTalent.Support));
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
            string weapon = _player is PlayerArcher ? "лука" : "топора";
            Offer("Заточка", $"+1 к урону {weapon}\nдо конца забега.", Axe, Red, build.UpgradeDamage);
        }
        if (upgrade && build.HealthUpgrades < 2)
        {
            Offer("Закалка", "+1 к запасу сердец\nдо конца забега.", Heart, Green, () =>
            {
                build.UpgradeHealth();
                _player.PlusMaxXP(1);
            });
        }
        if (_player.XP < _player.MaxHealth)
        {
            int amount = upgrade ? 3 : 2;
            Offer("Лечение", $"Восстанови до {amount} сердец.", Heart, Red, () => _player.Heal(amount));
        }
        if (_options.Count < 3)
        {
            Offer("Оберег", "На следующем этаже первый удар по тебе слабее на 1.", Shield, Blue,
                () => _player.NextBonus = FloorBonus.Block);
        }
        if (_options.Count < 3)
        {
            Offer("Рывок", "На следующем этаже первый шаг не тратит ход.", Step, Green,
                () => _player.NextBonus = FloorBonus.FreeStep);
        }
        if (_options.Count < 3)
        {
            Offer("Натиск", "На новом этаже\n+3 к первой атаке\nи +1 сердце за\nпервую победу.", Axe, Red,
                () => _player.NextBonus = FloorBonus.Strike);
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
