using UnityEngine;

public enum RewardCategory
{
    Agility,
    Damage,
    Protection,
    Health,
    Range,
    Arrows,
    Ally,
    Talent,
    Treasure
}

public sealed class RunReward : BaseReward
{
    private System.Action _apply;

    public string Id { get; private set; }
    public RewardCategory Category { get; private set; }
    public string Effect { get; private set; }
    public string Duration { get; private set; }
    public string Warning { get; private set; }
    public bool IsPath { get; private set; }
    public HeroPath? TalentOwner { get; internal set; }
    internal int LegacyRank { get; set; }

    public static RunReward Create(string title, RewardCategory category, Sprite icon, string effect,
        string detail, string duration, System.Action action, string warning = null, Rarity? rarity = null, string id = null)
    {
        var card = CreateInstance<RunReward>();
        card.Id = id;
        card._name = title;
        card.Category = category;
        card._sprite = icon;
        card.Effect = effect;
        card._description = detail;
        card.Duration = duration;
        card.Warning = warning;
        card.IsPath = !rarity.HasValue;
        card._rarity = rarity.GetValueOrDefault();
        card._apply = action;
        return card;
    }

    public override void Action()
    {
        _apply();
    }
}
