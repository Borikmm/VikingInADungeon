internal static class Glaciers
{
    private static readonly (int x, int y)[] Spots = { (2, 1), (3, 3), (7, 5), (8, 2) };

    internal static void Place(Map map, int mask = 0, PlayerSnapshot hero = null)
    {
        for (int i = 0; i < Spots.Length; i++)
        {
            if (mask != 0 && (mask & 1 << i) == 0) continue;
            var (x, y) = Spots[i];
            var cell = map.GetCellWithXY(x, y);
            // Old saves had traversable decorative ice, including beneath equipment.
            if (!cell.Hollow || cell.IsBlocked || cell.HasAlly || cell.EntityInside ||
                cell.Number == hero?.Axe || cell.Number == hero?.Shield ||
                hero?.DroppedShields?.Contains(cell.Number) == true) continue;

            cell.GlacierIndex = i + 1;
            cell.Fixture = true;
            cell.Hollow = false;
            map.Model.WisdomCells.Remove((x, y));
            BossMotion.Rock(cell, i, true);
        }
    }

    internal static int Capture(Map map)
    {
        int mask = 1 << Spots.Length;
        foreach (var (x, y) in Spots)
        {
            int index = map.GetCellWithXY(x, y).GlacierIndex;
            if (index > 0) mask |= 1 << (index - 1);
        }
        return mask;
    }

    internal static void Shatter(Map map, MapCell cell)
    {
        if (cell.GlacierIndex == 0) return;
        BossMotion.Rock(cell, cell.GlacierIndex - 1, false);
        cell.GlacierIndex = 0;
        cell.Fixture = false;
        cell.Hollow = true;
        map.Model.WisdomCells.Add((cell.X, cell.Y));
    }
}
