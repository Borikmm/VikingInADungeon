#if UNITY_EDITOR || VIKING_PLAYTEST
using System;
using System.Collections.Generic;
using System.Linq;

// Один узел объединяет ранги одной способности. Карточку каждого ранга строит сама игра.
internal sealed class DeveloperTalent
{
    internal static readonly DeveloperTalent[] All = Build().ToArray();
    internal readonly HeroPath Path;
    internal readonly PathTalent? Slot;
    internal readonly Feat? Skill;
    internal readonly int Max;
    internal readonly int Group;
    internal bool Legacy => Skill.HasValue && Feats.Unbounded(Skill.Value);

    private DeveloperTalent(HeroPath path = HeroPath.None, PathTalent? slot = null, Feat? skill = null)
    {
        Path = path;
        Slot = slot;
        Skill = skill;
        Group = skill.HasValue ? Feats.Group(skill.Value) : 0;
        Max = skill.HasValue ? Feats.Max(skill.Value) :
            slot.HasValue ? RunBuild.MaxRank(path, slot.Value) : SpeedManager.MaxRank;
    }

    private static IEnumerable<DeveloperTalent> Build()
    {
        foreach (var path in TalentTree.Paths(false).Concat(TalentTree.Paths(true)))
        {
            yield return new DeveloperTalent(path, PathTalent.Attack);
            yield return new DeveloperTalent(path, PathTalent.Support);
        }
        foreach (var feat in Feats.All)
        {
            yield return new DeveloperTalent(Feats.Path(feat), skill: feat);
        }
        yield return new DeveloperTalent();
    }

    internal static IEnumerable<DeveloperTalent> For(HeroPath path) =>
        All.Where(t => t.Path == path || t.Path == HeroPath.None).OrderBy(t => t.Path == HeroPath.None);

    internal UpgradeInfo Card(int rank) => Skill.HasValue ? Feats.Info(Skill.Value, rank) :
        Slot.HasValue ? VikingRewardsManager.TalentInfo(Path, Slot.Value, rank) : VikingRewardsManager.SpeedInfo(rank);

    internal string Id => Skill.HasValue ? Skill.Value.ToString() : Card(1).Id[..^1];
    internal string Title => Skill.HasValue ? Feats.Name(Skill.Value) : Card(1).Name[..^2];
    internal int Icon => Skill.HasValue ? TalentArt.Index(Skill.Value) : TalentArt.Index(Id);

    internal bool Excluded(HeroPath path) => Skill.HasValue && Feats.ExcludedFor(Skill.Value, path);

    internal string Availability
    {
        get
        {
            if (Skill == Feat.Barrel) return "После открытия бочек";
            if (Skill == Feat.CheatDeath) return "С III уровня храма в наградах, с V начинаете с I рангом";
            if (Skill == Feat.Thor) return "С IV уровня храма в начале вылазки, в наградах нет";
            if (Legacy) return "С 101-го этажа. Каждый ранг усиливает эффект. Предельного ранга нет.";
            if (Group == 1) return "С награды за 9-й этаж · один из трёх";
            if (Group == 2) return "С награды за 17-й этаж · один из трёх";
            if (Group == 3 || Group == 4) return "После выбора пути · один из двух";
            if (Path != HeroPath.None) return "После выбора пути";
            if (!Skill.HasValue) return "С награды за 5-й этаж";
            return "В обычном выборе наград";
        }
    }

    internal Rarity Tier(int rank) => Skill.HasValue
        ? Feats.RarityOf(Skill.Value, rank) : VikingRewardsManager.Tier(Card(rank).Id).Value;

    internal int Weight(int rank) => Skill == Feat.Thor ? 0 : TalentOffers.Weight(Tier(rank), Card(rank).Id);

    internal string RarityName(int rank) => Tier(rank) switch
    {
        Rarity.Common => "Обычный",
        Rarity.Unusual => "Необычный",
        Rarity.Rare => "Редкий",
        Rarity.Epic => "Эпический",
        Rarity.Legendary => "Легендарный",
        _ => throw new ArgumentOutOfRangeException(nameof(rank))
    };
}

// Явные значения имеют приоритет над пресетом усилений. Нулевой ранг означает явное отключение.
internal sealed class DeveloperRanks
{
    private readonly Dictionary<DeveloperTalent, int> _ranks = new();

    internal int Rank(DeveloperTalent talent, bool strong) => _ranks.TryGetValue(talent, out int rank)
        ? rank : strong && !talent.Skill.HasValue ? talent.Max : 0;

    internal int Count(HeroPath path, bool strong) => DeveloperTalent.For(path).Count(t => Rank(t, strong) > 0);

    internal void Set(DeveloperTalent talent, int rank)
    {
        if (rank > 0 && talent.Group > 0)
        {
            foreach (var other in DeveloperTalent.All)
            {
                if (other.Group == talent.Group) _ranks.Remove(other);
            }
        }
        _ranks[talent] = Math.Clamp(rank, 0, talent.Legacy ? int.MaxValue : talent.Max);
    }

    internal void Clear(HeroPath path)
    {
        _ranks.Clear();
        foreach (var talent in DeveloperTalent.For(path))
        {
            if (!talent.Skill.HasValue) _ranks[talent] = 0;
        }
    }

    internal void ChangePath(HeroPath oldPath, HeroPath path)
    {
        if (oldPath == path) return;
        foreach (var talent in DeveloperTalent.All)
        {
            if (talent.Path != HeroPath.None) _ranks.Remove(talent);
        }
    }

    internal static void Apply(Descent run, bool strong, DeveloperRanks ranks)
    {
        foreach (var talent in DeveloperTalent.For(run.Path))
        {
            if (talent.Skill.HasValue)
            {
                // Сценарий «Поле боя» создаёт свой набор умений и не передаёт ручные настройки.
                if (ranks != null && (!talent.Legacy || run.Floor > Campaign.Last))
                    run.Skills.Ranks[(int)talent.Skill.Value] = ranks.Rank(talent, strong);
                continue;
            }

            int rank = ranks?.Rank(talent, strong) ?? (strong ? talent.Max : 0);
            if (talent.Slot == PathTalent.Attack) run.Attack = rank;
            else if (talent.Slot == PathTalent.Support) run.Support = rank;
            else run.Speed = rank;
        }
    }
}
#endif
