internal static class Temple
{
    internal const int MaxLevel = 5;
    internal static int Level => BootStrap.GameInfoManager?.Pack?.Journey?.TempleLevel ?? 0;

    internal static bool KeepsTwinRune => Level >= 3;

    internal static bool HasKeeper(int floor) =>
        Level >= 4 && floor >= 5 && floor % 5 == 0 && !Campaign.IsBoss(floor);

    internal static bool TrySaveHero(CampaignRecord journey)
    {
        if (journey.TempleLevel < 5 || journey.ValhallaUsed)
        {
            return false;
        }
        journey.ValhallaUsed = true;
        return true;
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
