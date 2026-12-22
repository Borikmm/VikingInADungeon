public static class RunFloors
{
    private static readonly int[] Counts = { 1, 2, 2, 3, 3, 3, 4, 4, 3, 4, 4, 5, 5, 4, 5, 5, 6, 6, 5 };

    public static int EnemyCount(int floor)
    {
        return Counts[System.Math.Clamp(floor - 1, 0, Counts.Length - 1)];
    }

    public static int Archers(int floor)
    {
        return floor < 5 ? 0 : floor < 15 ? 1 : 2;
    }

    public static int Mages(int floor)
    {
        return floor < 10 ? 0 : 1;
    }

    public static bool IsUpgrade(int floor)
    {
        return floor == 6 || floor == 10 || floor == 14 || floor == 18;
    }
}
