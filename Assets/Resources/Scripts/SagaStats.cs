using System;

// Part of the same pack as the saved turn. A reload never replays the events of a completed turn.
[Serializable]
public sealed class SagaStats
{
    public long Vikings, Archers, Defeats, Restarts, Revivals;
    public long Floors, EndlessFloors, Victories, Bosses, Enemies, Rare, Hounds;
    public long Gold, Gems, Runes, Purchases, Supplies, Rewards, Rerolls;
    public long[] Paths = new long[6];
    public long[] Kills = new long[8];
    public bool LastArcher;
    public HeroPath LastPath;
    internal HeroPath FavoritePath
    {
        get
        {
            int best = (int)LastPath;
            if (best <= 0 || best >= Paths.Length || Paths[best] == 0 || !HeroRoster.Allows(LastPath)) best = 0;
            for (int i = 1; i < Paths.Length; i++)
            {
                if (!HeroRoster.Allows((HeroPath)i)) continue;
                if (Paths[i] > (best == 0 ? 0 : Paths[best])) best = i;
            }
            return (HeroPath)best;
        }
    }

    internal bool FavoriteArcher => HeroRoster.Archer && (Archers > Vikings || Archers == Vikings && LastArcher);

    internal void Restore()
    {
        Array.Resize(ref Paths, 6);
        Array.Resize(ref Kills, 8);
    }

    internal void Begin(bool archer)
    {
        LastArcher = archer;
        if (archer) Archers++;
        else Vikings++;
    }

    internal void Choose(HeroPath path)
    {
        if (path == HeroPath.None) return;
        LastPath = path;
        Paths[(int)path]++;
    }

    internal void Kill(Enemy enemy)
    {
        Enemies++;
        if (enemy.IsRare) Rare++;
        if (enemy is ChainHound) Hounds++;
        else if (enemy is DungeonBoss) Bosses++;
        else Kills[(int)enemy.Type]++;
    }

    internal void Cleared(int floor)
    {
        Floors++;
        if (floor == Campaign.Last) Victories++;
        if (floor > Campaign.Last) EndlessFloors++;
    }
}
