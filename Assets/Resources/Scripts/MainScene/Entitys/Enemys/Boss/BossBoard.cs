using System.Collections.Generic;
using System.Linq;

// Clockwise indices from vertical. Unlike sprite positions these are stable on a stretched phone board.
internal static class BossBoard
{
    private static readonly HexDirection[] Directions =
    {
        HexDirection.Up, HexDirection.RightUp, HexDirection.RightDown,
        HexDirection.Down, HexDirection.LeftDown, HexDirection.LeftUp
    };

    internal static int Index(MapCell cell) => cell.Y * 11 + cell.X;

    internal static MapCell Step(Map map, MapCell cell, int direction)
    {
        var next = FlatHexGrid.Step((cell.X, cell.Y), Directions[direction]);
        return map.Model.Grid.Contains(next) ? map.GetCellWithXY(next.x, next.y) : null;
    }

    internal static List<MapCell> Exits(Map map) => map.Presenter.GetNeighbors(map.GetPlayerCell())
        .Where(cell => cell.CanHeroEnter && !cell.HasAlly && !cell.HasCrate).OrderBy(Index).ToList();

    internal static MapCell CrownCell(DungeonBoss lord)
    {
        var map = lord.Map;
        var exits = Exits(map);
        var hero = map.GetPlayerCell();
        return map.Model.NumberDictMapCells.Values
            .Where(cell => cell.Hollow && cell.CanEnemyEnter && !cell.DroppedShield &&
                (exits.Count != 1 || exits[0] != cell))
            .OrderBy(cell => Allies.Distance(lord.ThisMapSell, cell))
            .ThenBy(cell => Allies.Distance(hero, cell)).ThenBy(Index).First();
    }

    internal static MapCell Landing(DungeonBoss lord, MapCell target)
    {
        if (target.CanEnemyEnter) return target;
        return lord.Map.Presenter.GetNeighbors(target).Where(cell => cell.CanEnemyEnter)
            .OrderBy(cell => Allies.Distance(lord.ThisMapSell, cell)).ThenBy(Index)
            .FirstOrDefault() ?? lord.ThisMapSell;
    }
}
