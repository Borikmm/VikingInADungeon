internal static class Temple
{
    internal const int MaxLevel = 5;
    internal static int Level => BootStrap.GameInfoManager?.Pack?.Journey?.TempleLevel ?? 0;

    internal static int Rerolls(int level) => level < 2 ? 0 : level == MaxLevel
        ? DataBook.Int("temple.rerolls5", 2) : DataBook.Int("temple.rerolls2", 1);

    internal static int Thunder(int level) => level == MaxLevel
        ? DataBook.Int("temple.thor5", 5) : DataBook.Int("temple.thor4", 3);

    internal static int Cooldown(int rank) => DataBook.Int("feat.CheatDeath.cooldown" + rank, rank == 1 ? 5 : 3);

    internal static void Bless(RunSkills skills, CampaignRecord journey)
    {
        if (journey.TempleLevel >= 4)
        {
            skills.Learn(Feat.Thor);
            skills.ThorLeft = Thunder(journey.TempleLevel);
            journey.Remember(Feats.Id(Feat.Thor));
        }
        if (journey.TempleLevel == MaxLevel && skills.Rank(Feat.CheatDeath) == 0)
        {
            skills.Learn(Feat.CheatDeath);
            journey.Remember(Feats.Id(Feat.CheatDeath));
        }
    }

    internal static int Gold(int level) => DataBook.Int("temple.gold" + level, level switch
    {
        1 => 500, 2 => 900, 3 => 1500, 4 => 2400, 5 => 4000, _ => 0
    });

    internal static int Gems(int level) => level < 2 ? 0 : DataBook.Int("temple.gems" + level, level switch
    {
        2 => 2, 3 => 4, 4 => 7, 5 => 12, _ => 0
    });

    internal static bool TryRaise(ExpeditionPack pack, int level)
    {
        if (!pack.Journey.Hub || !HubConstruction.Built(pack, HubGround.Shrine)
            || level < 1 || level > MaxLevel || pack.Journey.TempleLevel != level - 1)
        {
            return false;
        }
        int gold = Gold(level);
        int gems = Gems(level);
        if (pack.Gold < gold || pack.Journey.Gems < gems)
        {
            return false;
        }
        pack.Gold -= gold;
        pack.Journey.Gems -= gems;
        pack.Journey.TempleLevel = level;
        return true;
    }
}
