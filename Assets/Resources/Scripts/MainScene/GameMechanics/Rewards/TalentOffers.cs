using System.Collections.Generic;
using System.Linq;

// Keep the two milestone choices and the two return techniques out of the open catalogue.
internal static class TalentOffers
{
    internal static Feat[] Trio(int floor, RunSkills skills)
    {
        int group = floor switch
        {
            9 or 13 => 1,
            17 or 19 => 2,
            _ => 0
        };
        if (group == 0 || Feats.All.Any(f => Feats.Group(f) == group && skills.Rank(f) > 0))
        {
            return null;
        }
        return Feats.All.Where(f => Feats.Group(f) == group).ToArray();
    }

    internal static List<Feat[]> Pages(RunSkills skills, HeroPath path, bool barrel)
    {
        var choices = Feats.All.Where(f => Feats.Path(f) == path && skills.CanLearn(f)
            && (barrel || f != Feat.Barrel || skills.Rank(f) > 0)).ToArray();
        var pages = new List<Feat[]>();
        var special = choices.Where(f => Feats.Group(f) == 3).ToArray();
        if (special.Length > 0)
        {
            pages.Add(special);
        }
        var available = choices.Where(f => Feats.Group(f) == 0 || skills.Rank(f) > 0)
            .OrderByDescending(f => skills.Rank(f) > 0).ToArray();
        int start = 0;
        while (start < available.Length)
        {
            // Four choices read better as two pairs than a single orphan at the end.
            int size = available.Length - start == 4 ? 2 : 3;
            pages.Add(available.Skip(start).Take(size).ToArray());
            start += size;
        }
        return pages;
    }
}
