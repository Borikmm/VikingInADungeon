using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A fixture or a pickup must never close the last route through the dungeon.
internal sealed class FieldLayout
{
    private readonly Map _map;
    private readonly List<MapCell> _pool;
    private readonly MapCell _hero;

    internal FieldLayout(Map map)
    {
        _map = map;
        _hero = map.GetPlayerCell();
        _pool = map.Model.NumberDictMapCells.Values.Where(cell => cell.CanEnemyEnter &&
            cell.Hollow && !map.IsExit(cell) && map.Model.WisdomCells.Contains((cell.X, cell.Y))).ToList();
    }

    private bool Safe(MapCell cell)
    {
        var neighbors = _map.Presenter.GetNeighbors(cell).Where(c => c.IsEnemyTerrain).ToList();
        if (neighbors.Count == 0)
        {
            return false;
        }
        // Only the neighbours of the removed vertex need a connectivity test.
        var seen = new HashSet<MapCell> { cell, neighbors[0] };
        var queue = new Queue<MapCell>();
        queue.Enqueue(neighbors[0]);
        while (queue.Count > 0)
        {
            foreach (var next in _map.Presenter.GetNeighbors(queue.Dequeue()))
            {
                if (next.IsEnemyTerrain && seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }
        return neighbors.All(seen.Contains);
    }

    internal static bool IsInterior(int x, int y, int width, int height) =>
        x > 0 && x < width - 1 && y > 0 && y < height - 3;

    internal MapCell Take(bool blocking, bool fixture = false, MapCell away = null, bool interior = false)
    {
        // Prefer visible objects within a few steps, without displacing combatants or stairs.
        var choices = _pool.Where(cell => cell.ColorNow == cell.DefaultColor &&
            (!interior || IsInterior(cell.X, cell.Y, _map.Model.X, _map.Model.Y)))
            .OrderBy(cell => away && Allies.Distance(cell, away) < 2)
            .ThenBy(cell => away && Allies.Distance(cell, _hero) == Allies.Distance(away, _hero))
            .ThenBy(cell => Mathf.Abs(Allies.Distance(cell, _hero) - 3))
            .ThenBy(_ => Random.value);
        var selected = choices.FirstOrDefault(cell => !blocking || Safe(cell));
        if (selected)
        {
            _pool.Remove(selected);
            if (fixture)
            {
                selected.Fixture = true;
                _map.Model.WisdomCells.Remove((selected.X, selected.Y));
            }
        }
        return selected;
    }

    private FloorPickup Rune(MapCell cell, FloorObject kind)
    {
        var pickup = new GameObject("Rune plate").AddComponent<FloorPickup>();
        _map.Presenter.SetEntityOnCell(cell.X, cell.Y, pickup.gameObject);
        pickup.Init(cell, _map.Model.Player, kind);
        return pickup;
    }

    internal void Pair()
    {
        // Keep the landscape's original rune intact when there is no safe second tile.
        var first = _map.Model.NumberDictMapCells.Values.FirstOrDefault(c => c.Pickup && c.Pickup.IsRune);
        if (!first)
        {
            first = Take(true);
            if (!first)
            {
                return;
            }
            Rune(first, FloorObject.Power);
        }
        var second = Take(true, away: first);
        if (second)
        {
            first.Pickup.Link(Rune(second, FloorObject.Shield));
        }
    }

    internal List<MapCell> Danger(MapCell chain, int size)
    {
        // Grow a single connected patch from a neighbour of the chain.
        bool Allowed(MapCell c) => !c.IsBlocked && !c.AvoidIce && !c.Pickup && !c.HasAlly && !_map.IsExit(c) &&
            c.ColorNow == c.DefaultColor;
        var patch = new List<MapCell>();
        // Only one neighbour seeds the fall. Other sides of the chain can be disconnected.
        var next = _map.Presenter.GetNeighbors(chain).Where(Allowed)
            .OrderByDescending(c => c.EntityInside is Enemy).ThenBy(_ => Random.value).Take(1).ToList();
        while (patch.Count < Mathf.Clamp(size, 1, 6) && next.Count > 0)
        {
            var cell = next[Random.Range(0, next.Count)];
            next.Remove(cell);
            patch.Add(cell);
            foreach (var neighbor in _map.Presenter.GetNeighbors(cell))
            {
                if (Allowed(neighbor) && !patch.Contains(neighbor) && !next.Contains(neighbor))
                {
                    next.Add(neighbor);
                }
            }
        }
        return patch;
    }
}
