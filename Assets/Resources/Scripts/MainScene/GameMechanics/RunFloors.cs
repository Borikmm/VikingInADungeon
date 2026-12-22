public static class RunFloors
{
    // Warriors II and III are counts. The last three columns are ranks, with 0 for an absent type.
    // The second archer or tank always has rank I. Floors 9, 14 and 19 ease the previous peak.
    private static readonly (int Count, int WarriorsII, int WarriorsIII, int Tank, int Archer, int Mage)[] Waves =
    {
        (1, 0, 0, 0, 0, 0),
        (2, 0, 0, 0, 0, 0),
        (3, 0, 0, 0, 0, 0),
        (4, 0, 0, 1, 0, 0),

        (4, 0, 0, 0, 1, 0),
        (5, 0, 0, 1, 1, 0),
        (5, 1, 0, 1, 1, 0),
        (6, 2, 0, 1, 1, 0),
        (5, 1, 0, 0, 2, 0),

        (6, 1, 0, 1, 1, 1),
        (7, 1, 0, 2, 1, 1),
        (7, 1, 1, 1, 2, 1),
        (8, 1, 1, 2, 1, 1),
        (7, 1, 0, 0, 1, 2),

        (8, 2, 0, 1, 3, 1),
        (9, 2, 0, 3, 2, 1),
        (9, 1, 1, 1, 2, 3),
        (10, 2, 1, 3, 2, 1),
        (8, 1, 1, 1, 1, 1)
    };

    public static int EnemyCount(int floor)
    {
        return floor > Waves.Length ? 1 : Waves[System.Math.Max(floor, 1) - 1].Count;
    }

    public static int Archers(int floor)
    {
        if (floor < 1 || floor > Waves.Length || Waves[floor - 1].Archer == 0)
        {
            return 0;
        }
        // A rank III tank replaces the second firing line on floors 16 and 18.
        return floor >= 15 && Waves[floor - 1].Tank != 3 ? 2 : 1;
    }

    public static int Mages(int floor)
    {
        return floor >= 1 && floor <= Waves.Length && Waves[floor - 1].Mage > 0 ? 1 : 0;
    }

    public static int Tanks(int floor)
    {
        if (floor < 1 || floor > Waves.Length || Waves[floor - 1].Tank == 0)
        {
            return 0;
        }
        return floor is 13 or 18 ? 2 : 1;
    }

    public static int Rank(int floor, EnemyType type, int index)
    {
        var wave = Waves[floor - 1];
        if (type == EnemyType.warrior)
        {
            // Only the first warrior can spawn in the closest ring. Keep it weak.
            int warriors = wave.Count - Archers(floor) - Mages(floor) - Tanks(floor);
            int fromEnd = warriors - index;
            if (fromEnd <= wave.WarriorsIII)
            {
                return 3;
            }
            return fromEnd <= wave.WarriorsIII + wave.WarriorsII ? 2 : 1;
        }

        return type switch
        {
            EnemyType.tank => index == 0 ? wave.Tank : 1,
            EnemyType.archer => index == 0 ? wave.Archer : 1,
            EnemyType.mag => wave.Mage,
            _ => throw new System.ArgumentOutOfRangeException(nameof(type))
        };
    }

    public static bool IsUpgrade(int floor)
    {
        return floor == 6 || floor == 10 || floor == 14 || floor == 18;
    }
}
