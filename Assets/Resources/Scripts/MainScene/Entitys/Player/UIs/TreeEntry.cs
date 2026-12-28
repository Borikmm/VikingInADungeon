using System.Collections.Generic;
using System.Linq;

// TalentTree stores each historic rank under a separate ID. Only merge ranks linked by ParentId.
// A feat has one key even when it can be levelled up several times.
internal sealed class TreeEntry
{
    internal readonly List<TalentNode> Levels = new();
    internal TalentNode Shown => Levels.LastOrDefault(node => node.Active)
        ?? Levels.FirstOrDefault(node => node.Known) ?? Levels[0];
    internal bool IsBranch => Shown.Path != HeroPath.None && Shown.Rank == 0;
    internal bool IsBoost => Shown.Path == HeroPath.None && Shown.MaxRank == 0 && Shown.ParentId != null;
    internal bool InRun => Shown.Active && Shown.ParentId != null && !IsBranch;
    internal int Limit => Levels.Count > 1 ? Levels.Count : Shown.MaxRank;
    internal int Rank => Shown.Active ? Shown.Rank : 0;

    internal static List<TreeEntry> Group(IReadOnlyList<TalentNode> nodes)
    {
        var items = new List<TreeEntry>();
        var byKey = new Dictionary<string, TreeEntry>();
        foreach (var node in nodes)
        {
            if (node.MaxRank > 0 || node.Rank <= 1 || !byKey.TryGetValue(node.ParentId, out var item))
            {
                item = new TreeEntry();
                items.Add(item);
            }
            item.Levels.Add(node);
            byKey.Add(node.Id, item);
        }
        return items;
    }
}
