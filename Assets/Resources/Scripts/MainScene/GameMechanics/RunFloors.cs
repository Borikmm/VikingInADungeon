public static class RunFloors
{
    // The warrior columns are counts. A specialist column gives its rank or zero if absent.
    // The first four waves teach movement, upgraded enemies and the new weapon one at a time.
    private static readonly (int Count, int WarriorsII, int WarriorsIII, int Tank, int Archer, int Mage, int Assassin, int Brute)[] Waves =
    {
        (1, 0, 0, 0, 0, 0, 0, 0),
        (2, 0, 0, 0, 0, 0, 0, 0),
        (3, 1, 0, 0, 0, 0, 0, 0),
        (4, 2, 0, 1, 0, 0, 0, 0),

        (4, 2, 0, 0, 1, 0, 0, 0),
        (5, 1, 1, 2, 1, 0, 0, 0),
        (5, 1, 0, 1, 2, 0, 1, 0),
        (6, 1, 1, 2, 2, 0, 1, 1),
        (5, 2, 1, 0, 2, 0, 1, 0),

        (6, 1, 0, 3, 2, 1, 1, 0),
        (7, 1, 1, 2, 2, 1, 2, 1),
        (7, 2, 1, 2, 3, 2, 2, 0),
        (8, 2, 1, 3, 2, 2, 2, 0),
        (7, 2, 1, 0, 3, 2, 2, 2),

        (8, 2, 1, 2, 3, 2, 2, 0),
        (9, 3, 1, 3, 3, 3, 2, 2),
        (9, 2, 1, 2, 3, 3, 3, 3),
        (10, 4, 1, 3, 3, 3, 3, 0),
        (8, 2, 0, 2, 3, 3, 3, 3)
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
        // The heavier tanks take the place of a second archer on floors 16 and 18.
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

    public static int Assassins(int floor)
    {
        return floor >= 1 && floor <= Waves.Length && Waves[floor - 1].Assassin > 0 ? 1 : 0;
    }

    public static int Brutes(int floor)
    {
        return floor >= 1 && floor <= Waves.Length && Waves[floor - 1].Brute > 0 ? 1 : 0;
    }

    public static int Rank(int floor, EnemyType type, int index)
    {
        var wave = Waves[floor - 1];
        if (type == EnemyType.warrior)
        {
            // Place the toughest warriors last, away from the initial approach on early floors.
            int warriors = wave.Count - Archers(floor) - Mages(floor) - Tanks(floor) - Assassins(floor) - Brutes(floor);
            int fromEnd = warriors - index;
            if (fromEnd <= wave.WarriorsIII)
            {
                return 3;
            }
            return fromEnd <= wave.WarriorsIII + wave.WarriorsII ? 2 : 1;
        }

        return type switch
        {
            EnemyType.tank => index == 0 ? wave.Tank : 2,
            EnemyType.archer => index == 0 ? wave.Archer : 2,
            EnemyType.mag => wave.Mage,
            EnemyType.killer => wave.Assassin,
            EnemyType.brute => wave.Brute,
            _ => throw new System.ArgumentOutOfRangeException(nameof(type))
        };
    }

    public static bool IsUpgrade(int floor)
    {
        return floor == 6 || floor == 10 || floor == 14 || floor == 18;
    }
}
