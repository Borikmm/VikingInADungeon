using UnityEngine;

public enum RewardCategory
{
    Agility,
    Damage,
    Protection,
    Health,
    Range,
    Arrows
}

public sealed class RunReward : BaseReward
{
    private System.Action _apply;

    public RewardCategory Category { get; private set; }
    public string Effect { get; private set; }
    public string Duration { get; private set; }
    public string Warning { get; private set; }

    public static RunReward Create(string title, RewardCategory category, Sprite icon, string effect,
        string detail, string duration, System.Action action, string warning = null)
    {
        var card = CreateInstance<RunReward>();
        card._name = title;
        card.Category = category;
        card._sprite = icon;
        card.Effect = effect;
        card._description = detail;
        card.Duration = duration;
        card.Warning = warning;
        card._apply = action;
        return card;
    }

    public override void Action()
    {
        _apply();
    }
}
