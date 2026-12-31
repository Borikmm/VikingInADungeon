using System;
using System.Collections.Generic;
using UnityEngine;

// A node has no reward callback. Reading it cannot grant an ability or mark it learned.
public sealed class TalentNode
{
    private readonly UpgradeInfo _card;

    public string Id { get; }
    public string ParentId { get; }
    public HeroPath Path { get; }
    public int Rank { get; }
    internal int MaxRank { get; }
    internal bool Legacy => MaxRank == int.MaxValue;
    internal Rarity? LegacyTier { get; }
    internal string LegacyLabel => Feats.LegacyRank(Rank) + " " + (LegacyTier switch
    {
        Rarity.Legendary => "<color=#FF886E>◆</color>",
        Rarity.Epic => "<color=#D3A0FF>◆</color>",
        _ => "<color=#81D9FF>◆</color>"
    });
    public bool Known { get; }
    public bool Active => Count > 0;
    public int Count { get; }
    public string Name => _card.Name;
    public Sprite Icon => _card.Icon?.Invoke();
    public string Effect => _card.Effect;
    public string Description => _card.Description;
    public string Warning => _card.Warning;
    public string Duration => _card.Duration;

    internal TalentNode(UpgradeInfo card, string parentId, HeroPath path, int rank, int count, CampaignRecord history,
        int maxRank = 0, Rarity? legacyTier = null)
    {
        Id = card.Id;
        ParentId = parentId;
        Path = path;
        Rank = rank;
        MaxRank = maxRank;
        LegacyTier = legacyTier;
        Count = Math.Max(0, count);
        Known = Active || history.Talents.Contains(Id);
        _card = Known ? card : default;
    }
}

public static class TalentTree
{
    internal static IReadOnlyList<HeroPath> Paths(bool archer) => archer ? ArcherPaths : VikingPaths;
    private static readonly HeroPath[] VikingPaths = { HeroPath.Berserker, HeroPath.Guardian, HeroPath.Thrower };
    private static readonly HeroPath[] ArcherPaths = { HeroPath.Sniper, HeroPath.Scout };

    public static IReadOnlyList<TalentNode> For(Player player)
    {
        var current = new Descent(player, Campaign.CurrentFloor);
        return Build(current, BootStrap.GameInfoManager.Pack.Journey);
    }

    internal static IReadOnlyList<TalentNode> Build(Descent run, CampaignRecord history)
    {
        var nodes = new List<TalentNode>();
        bool archer = run.Archer;
        var root = new UpgradeInfo(archer ? "archer" : "viking", PathGuide.PathName(HeroPath.None, archer),
            default, () => HubArt.Portrait(HeroPath.None, archer, 0),
            DataBook.Text("TalentTree.01", "Выбери путь перед 5-м этажом"),
            DataBook.Text("TalentTree.02", "Бери таланты после боя. Их описания останутся здесь даже после поражения."));
        nodes.Add(new TalentNode(root, null, HeroPath.None, 0, 1, history));

        foreach (var path in Paths(archer))
        {
            bool selected = run.Path == path;
            var branch = VikingRewardsManager.PathInfo(path);
            nodes.Add(new TalentNode(branch, root.Id, path, 0, selected ? 1 : 0, history));
            AppendRanks(PathTalent.Attack, run.Attack);
            AppendRanks(PathTalent.Support, run.Support);
            AppendSkills(branch.Id, path);

            void AppendRanks(PathTalent talent, int level)
            {
                string parent = branch.Id;
                for (int rank = 1; rank <= RunBuild.MaxRank(path, talent); rank++)
                {
                    var card = VikingRewardsManager.TalentInfo(path, talent, rank);
                    nodes.Add(new TalentNode(card, parent, path, rank, selected && level >= rank ? 1 : 0, history));
                    parent = card.Id;
                }
            }
        }

        void AppendSkills(string parent, HeroPath path)
        {
            foreach (var feat in Feats.All)
            {
                if (Feats.Path(feat) != path)
                {
                    continue;
                }
                int rank = path == HeroPath.None || path == run.Path ? run.Skills?.Rank(feat) ?? 0 : 0;
                nodes.Add(new TalentNode(Feats.Info(feat, rank), parent, path, Math.Max(1, rank), rank, history,
                    Feats.Limit(feat), Feats.Unbounded(feat) ? Feats.RarityOf(feat, rank) : null));
            }
        }

        void Append(UpgradeInfo card, int count, int rank = 0, string parent = null)
        {
            nodes.Add(new TalentNode(card, parent ?? root.Id, HeroPath.None, rank, count, history));
        }

        Append(VikingRewardsManager.EdgeInfo(archer), run.Damage);
        Append(VikingRewardsManager.HealthInfo(), run.Health);
        Append(VikingRewardsManager.ArmorInfo(), run.Armor);
        var first = VikingRewardsManager.SpeedInfo(1);
        Append(first, run.Speed >= 1 ? 1 : 0, 1);
        Append(VikingRewardsManager.SpeedInfo(2), run.Speed >= 2 ? 1 : 0, 2, first.Id);
        Append(VikingRewardsManager.RogerInfo(preview: false), history.RogerUpgrades);
        AppendSkills(root.Id, HeroPath.None);
        return nodes;
    }

#if UNITY_EDITOR || VIKING_PLAYTEST
    // Для демонстрации в тестовом профиле. Уровни, боевые параметры и герой не меняются.
    internal static void RevealAll()
    {
        var history = BootStrap.GameInfoManager.Pack.Journey;
        bool changed = Reveal(history, new Descent());
        if (HeroRoster.Archer) changed |= Reveal(history, new Descent { Archer = true });
        Expedition.Save(changed);
    }
#endif

    // Older saves can prove only the upgrades present at the last visit to the hall.
    internal static void Recover(CampaignRecord history)
    {
        Reveal(history, history.Passage, true);
    }

    private static bool Reveal(CampaignRecord history, Descent run, bool onlyActive = false)
    {
        bool changed = false;
        foreach (var node in Build(run, history))
        {
            if (node.ParentId != null && (!onlyActive || node.Active))
            {
                changed |= history.Remember(node.Id);
            }
        }
        return changed;
    }
}

// Shared by the actual reward offers and the read-only tree. Fetch art only for visible cards.
internal readonly struct UpgradeInfo
{
    internal readonly string Id;
    internal readonly string Name;
    internal readonly RewardCategory Category;
    internal readonly Func<Sprite> Icon;
    internal readonly string Effect;
    internal readonly string Description;
    internal readonly string Duration;
    internal readonly string Warning;

    internal UpgradeInfo(string id, string name, RewardCategory category, Func<Sprite> icon,
        string effect, string description, string duration = null, string warning = null)
    {
        Id = id;
        Name = name;
        Category = category;
        Icon = icon;
        Effect = effect;
        Description = description;
        Duration = duration;
        Warning = warning;
    }
}
