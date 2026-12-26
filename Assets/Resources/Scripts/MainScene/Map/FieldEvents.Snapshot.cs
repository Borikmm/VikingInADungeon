using System;
using System.Collections.Generic;
using System.Linq;

// Cell numbers start at one. Zero represents a missing or spent object.
[Serializable]
internal sealed class FieldSnapshot
{
    public int Ice;
    public bool IceTriggered;
    public int Horn;
    public int HornResponses;
    public int Forge;
    public bool Exchanged;
    public int Chain;
    public int[] Danger;
    public int[] Barrels;
    public bool SteppedOnPickup;
}

internal sealed partial class FieldEvents
{
    internal FieldSnapshot Capture() => new()
    {
        Ice = _ice ? _ice.Number : 0,
        IceTriggered = _ice && !_ice.AvoidIce,
        Horn = _horn ? _horn.Number : 0,
        HornResponses = _hornResponses,
        Forge = _forge ? _forge.Number : 0,
        Exchanged = _exchanged,
        Chain = _chain ? _chain.Number : 0,
        Danger = _chain ? _danger.Select(cell => cell.Number).ToArray() : Array.Empty<int>(),
        Barrels = _barrels.Keys.Select(cell => cell.Number).ToArray(),
        SteppedOnPickup = _steppedOnPickup
    };

    internal static void RestoreFloor(Map map, FieldSnapshot saved)
    {
        var field = map.Events = new FieldEvents(map);
        if (saved == null)
        {
            return;
        }

        MapCell Cell(int number) => number > 0 ? map.GetCellWithNumber(number) : null;
        MapCell Fixture(int number)
        {
            var cell = Cell(number);
            if (cell)
            {
                cell.Fixture = true;
                map.Model.WisdomCells.Remove((cell.X, cell.Y));
            }
            return cell;
        }

        field._steppedOnPickup = saved.SteppedOnPickup;
        field._exchanged = saved.Exchanged;
        field._hornResponses = saved.HornResponses;
        field.PlaceHorn(Cell(saved.Horn));
        field.PlaceForge(Fixture(saved.Forge));
        foreach (int number in saved.Barrels ?? Array.Empty<int>())
        {
            field.PlaceBarrel(Cell(number));
        }

        var ice = Cell(saved.Ice);
        if (ice)
        {
            field.PlaceIce(ice);
            if (saved.IceTriggered)
            {
                field.Leaving(ice);
            }
            else if (ice.EntityInside && ice.EntityInside.IsAlife)
            {
                field.Entered(ice);
            }
        }

        if (saved.Chain > 0 && saved.Danger != null)
        {
            field._danger = new List<MapCell>(saved.Danger.Length);
            foreach (int number in saved.Danger)
            {
                var cell = Cell(number);
                if (cell)
                {
                    field._danger.Add(cell);
                }
            }
            if (field._danger.Count > 0)
            {
                field._chain = Fixture(saved.Chain);
                if (field._chain)
                {
                    field.ShowLamp();
                }
            }
        }
    }
}
