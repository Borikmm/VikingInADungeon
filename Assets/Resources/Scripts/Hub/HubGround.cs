using System.Collections.Generic;
using UnityEngine;
using Hex = System.ValueTuple<int, int>;

// Coordinates are shared by the rendered village, its collision map and the guide.
internal sealed class HubGround
{
    internal const int Width = 13;
    internal const int Height = 6;
    internal const int Armor = 0;
    internal const int Forge = 1;
    internal const int Supplies = 2;
    internal const int Gate = 3;
    internal const int Shrine = 4;
    internal const int Seats = 5;
    internal static readonly Hex Start = (6, 3);

    private static readonly Hex ShrineRoof = (6, 2);
    private readonly Dictionary<Hex, int> _blocked = new();
    private readonly FlatHexGrid _grid = new(Width, Height, 0);

    private static readonly Hex[] Locations =
    {
        (11, 3), (1, 3), (2, 0), (10, 0), (6, 0), (4, 5), (6, 5), (8, 5)
    };

    internal static readonly string[] Names =
    {
        "Shop-Skin", "Shop-Axe", "Shop-Potions", "HubDepart", "VikingTemple", "Friend-0", "Friend-1", "Friend-2"
    };

    internal HubGround(System.Func<int, bool> recruited)
    {
        _blocked.Add(ShrineRoof, Shrine);
        for (int id = 0; id < Locations.Length; id++)
        {
            if (id >= Seats && !recruited(id - Seats))
            {
                continue;
            }

            Hex cell = Locations[id];
            _blocked.Add(cell, id);
            if (id >= Seats)
            {
                continue;
            }

            for (var dir = HexDirection.Up; dir <= HexDirection.RightDown; dir++)
            {
                // The temple roof covers the tile above the entrance.
                if (id < Supplies || dir == HexDirection.LeftUp || dir == HexDirection.RightUp ||
                    id == Shrine && dir == HexDirection.Up)
                {
                    _blocked.Add(FlatHexGrid.Step(cell, dir), id);
                }
            }
        }
    }

    internal static Vector2 Point(Hex cell) =>
        new(960 + (cell.Item1 - 6) * 119, 760 - cell.Item2 * 91 - (cell.Item1 & 1) * 45.5f);

    internal static Vector2 Center(int id) => Point(Locations[id]);

    internal static string Title(int id) => id switch
    {
        Armor => DataBook.Text("HubView.06", "Доспехи"),
        Forge => DataBook.Text("HubView.05", "Кузница"),
        Supplies => DataBook.Text("HubView.07", "Припасы"),
        Gate => DataBook.Text("Voyage16.Gate", "В поход"),
        Shrine => DataBook.Text("Temple.Name", "Храм викингов"),
        _ => Fellowship.Name(id - Seats)
    };

    internal bool Exists(int id) => _blocked.ContainsKey(Locations[id]);
    internal bool CanEnter(Hex cell) => !_blocked.ContainsKey(cell);
    internal int Occupant(Hex cell) => _blocked.TryGetValue(cell, out int id) ? id : -1;
    internal Hex? Step(Hex start, Hex target) => _grid.FirstStep(start, target, CanEnter);

    internal bool Near(Hex cell, int id)
    {
        for (var dir = HexDirection.Up; dir <= HexDirection.RightDown; dir++)
        {
            // The player can enter from either side. The top of the roof is not a doorway.
            var neighbour = FlatHexGrid.Step(cell, dir);
            if (neighbour == ShrineRoof && dir == HexDirection.Down)
            {
                continue;
            }
            if (Occupant(neighbour) == id)
            {
                return true;
            }
        }
        return false;
    }

    internal Hex? Door(Hex traveler, int id) =>
        _grid.Nearest(traveler, CanEnter, cell => Near(cell, id));
}
