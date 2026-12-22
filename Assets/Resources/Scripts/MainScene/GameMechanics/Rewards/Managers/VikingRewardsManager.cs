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
            Offer("Снайпер", "Пропусти ход, чтобы усилить следующий выстрел на 4.", Axe, Blue,
                () => _player.ChoosePath(HeroPath.Sniper));
            Offer("Следопыт", "Каждые два шага в бою возвращают стрелу.", Step, Green,
                () => _player.ChoosePath(HeroPath.Scout));
            return;
        }

        Offer("Берсерк", "+3 сердца. Взмах бьёт двоих. +2 сердца за победу вблизи. Получаешь двойной урон.", Axe, Red,
            () => _player.ChoosePath(HeroPath.Berserker));
        Offer("Страж", "+2 сердца. Отражаешь 2 урона. Пропуск смягчает следующий удар на 1.", Shield, Blue,
            () => _player.ChoosePath(HeroPath.Guardian));
        string thrower = AchievementsManager.Instance.CheckAchievement("Stage5")
            ? "Бросай на 3 клетки. Пропуск хода возвращает топор."
            : "Бросок дальше. Пропуск возвращает топор. Бросок откроется на 5-м этаже.";
        Offer("Метатель", thrower, Step, Green,
            () => _player.ChoosePath(HeroPath.Thrower));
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
        if (upgrade && build.DamageUpgrades < 2)
        {
            Offer("Заточка", "+1 к урону оружия до конца забега.", Axe, Red, build.UpgradeDamage);
        }
        if (upgrade && build.HealthUpgrades < 2)
        {
            Offer("Закалка", "+1 к запасу здоровья до конца забега.", Heart, Green, () =>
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
            Offer("Натиск", "+3 к первой атаке и +1 сердце при первом убийстве на следующем этаже.", Axe, Red,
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
