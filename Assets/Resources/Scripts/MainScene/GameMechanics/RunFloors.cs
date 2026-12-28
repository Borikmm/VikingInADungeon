public static class RunFloors
{
    public static int ThrowFloor => DataBook.Int("throw.floor", 4);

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
        floor = Endless.Wave(System.Math.Max(floor, 1));
        if (Campaign.IsBoss(floor))
        {
            return 1;
        }
        int count = floor <= Waves.Length ? Waves[floor - 1].Count : 7 + (floor - 21) / 25 + floor % 3;
        return At(floor, "count", count);
    }

    private static int At(int floor, string key, int fallback)
    {
        return DataBook.Int("wave." + floor + "." + key, fallback);
    }

    private static int Count(int floor, EnemyType type)
    {
        if (floor < 1 || Campaign.IsBoss(floor) || Rank(floor, type, 0) == 0)
        {
            return 0;
        }
        bool canPair = type is EnemyType.archer or EnemyType.tank;
        return canPair && Rank(floor, type, 1) != 0 ? 2 : 1;
    }

    public static int Archers(int floor) => Count(floor, EnemyType.archer);
    public static int Mages(int floor) => Count(floor, EnemyType.mag);
    public static int Tanks(int floor) => Count(floor, EnemyType.tank);
    public static int Assassins(int floor) => Count(floor, EnemyType.killer);
    public static int Brutes(int floor) => Count(floor, EnemyType.brute);

    public static int Rank(int floor, EnemyType type, int index)
    {
        // A second archer and a mage can focus fire before a melee build reaches either.
        // On endless floors the second archer becomes a warrior of the same rank.
        bool endless = floor > Campaign.Last;
        if (endless && type == EnemyType.archer && index > 0)
        {
            return 0;
        }
        floor = Endless.Wave(floor);
        var wave = Waves[System.Math.Min(floor, Waves.Length) - 1];
        if (type == EnemyType.warrior)
        {
            int warriors = EnemyCount(floor) - Archers(floor) - Mages(floor) - Tanks(floor) - Assassins(floor) - Brutes(floor);
            if (endless && index == warriors)
            {
                return Rank(floor, EnemyType.archer, 1);
            }
            int fromEnd = warriors - index;
            int highest = At(floor, "iii", wave.WarriorsIII);
            if (fromEnd <= highest)
            {
                return 3;
            }
            return fromEnd <= highest + At(floor, "ii", wave.WarriorsII) ? 2 : 1;
        }

        return type switch
        {
            EnemyType.tank when index != 0 => At(floor, "tank2", floor is 13 or 18 ? 2 : 0),
            EnemyType.archer when index != 0 => At(floor, "archer2", floor >= 15 && wave.Tank != 3 ? 2 : 0),
            EnemyType.tank => At(floor, "tank", wave.Tank),
            EnemyType.archer => At(floor, "archer", wave.Archer),
            EnemyType.mag => At(floor, "mag", wave.Mage),
            EnemyType.killer => At(floor, "killer", wave.Assassin),
            EnemyType.brute => At(floor, "brute", wave.Brute),
            _ => throw new System.ArgumentOutOfRangeException(nameof(type))
        };
    }

    public static bool IsUpgrade(int floor)
    {
        return floor == 6 || floor == 10 || floor == 14 || floor == 18 || floor > 20 && floor % 3 == 0;
    }
}
