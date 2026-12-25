using System;
using System.Collections.Generic;

internal enum HexDirection
{
    Up,
    Down,
    LeftUp,
    RightUp,
    LeftDown,
    RightDown
}

// Flat-topped hexagons. Odd columns are half a cell higher than even ones.
internal sealed class FlatHexGrid
{
    private readonly int _width;
    private readonly int _height;
    private readonly Random _random;
    private readonly Random _landscapeRandom;
    private readonly int[] _parents;
    private readonly int[] _queue;

    public FlatHexGrid(int width, int height, int seed)
    {
        _width = width;
        _height = height;
        _random = new Random(seed);
        // Unlocking scenery must not reroll the next encounter.
        _landscapeRandom = new Random(seed ^ 0x2165);
        _parents = new int[width * height];
        _queue = new int[_parents.Length];
    }

    public static int Distance((int x, int y) from, (int x, int y) to)
    {
        int dx = to.x - from.x;
        int dz = (to.y - to.x / 2) - (from.y - from.x / 2);
        return (Math.Abs(dx) + Math.Abs(dz) + Math.Abs(dx + dz)) / 2;
    }

    public bool Contains((int x, int y) cell)
    {
        return cell.x >= 0 && cell.y >= 0 && cell.x < _width && cell.y < _height;
    }

    public static (int x, int y) Step((int x, int y) cell, HexDirection direction)
    {
        int up = cell.y + (cell.x & 1);
        return direction switch
        {
            HexDirection.Up => (cell.x, cell.y + 1),
            HexDirection.Down => (cell.x, cell.y - 1),
            HexDirection.LeftUp => (cell.x - 1, up),
            HexDirection.RightUp => (cell.x + 1, up),
            HexDirection.LeftDown => (cell.x - 1, up - 1),
            HexDirection.RightDown => (cell.x + 1, up - 1),
            _ => throw new ArgumentOutOfRangeException(nameof(direction))
        };
    }

    public HashSet<(int x, int y)> GenerateAbysses((int x, int y) player, (int x, int y) stair,
        int clusters, int minSize, int maxSize)
    {
        var pits = new HashSet<(int x, int y)>();
        if (clusters <= 0 || maxSize <= 0)
        {
            return pits;
        }

        int limit = clusters >= 4 ? _queue.Length * 28 / 100 : _queue.Length / 5;
        int budget = 0;
        minSize = Math.Max(1, minSize);
        maxSize = Math.Max(minSize, maxSize);
        for (int i = 0; i < clusters && budget < limit; i++)
        {
            budget += Math.Min(limit - budget, _random.Next(minSize, maxSize));
        }

        var candidates = new List<(int x, int y)>();
        for (int i = 0; i < _queue.Length; i++)
        {
            var cell = Position(i);
            if (cell != stair && Distance(cell, player) > 1)
            {
                candidates.Add(cell);
            }
        }

        bool IsDry((int x, int y) cell) => !pits.Contains(cell);
        bool TryDig((int x, int y) cell)
        {
            if (pits.Count >= budget || !candidates.Remove(cell))
            {
                return false;
            }

            // Never isolate even an empty tile. Loot and enemies spawn after the terrain.
            pits.Add(cell);
            if (Explore(player, IsDry) == _queue.Length - pits.Count)
            {
                return true;
            }

            pits.Remove(cell);
            return false;
        }

        // Deeper floors split the board with a chasm. Keep both approaches to every bridge open.
        if (clusters >= 3 && _width >= 9 && _height >= 7 && budget >= _width - 2)
        {
            int row = _random.Next(3, _height - 2);
            int left = _random.Next(1, _width / 2 - 1);
            int right = _random.Next(_width / 2 + 2, _width - 1);
            for (int x = 0; x < _width; x++)
            {
                if (x == left || x == right || (clusters == 3 && x == _width / 2))
                {
                    for (int y = row - 1; y <= row + 1; y++)
                    {
                        candidates.Remove((x, y));
                    }
                }
                else
                {
                    TryDig((x, row));
                }
            }
        }

        var frontier = new List<(int x, int y)>();
        while (candidates.Count > 0 && pits.Count < budget)
        {
            frontier.Add(candidates[_random.Next(candidates.Count)]);
            int remaining = _random.Next(minSize, maxSize);
            while (frontier.Count > 0 && remaining > 0 && pits.Count < budget)
            {
                int index = _random.Next(frontier.Count);
                var cell = frontier[index];
                frontier.RemoveAt(index);
                if (!TryDig(cell))
                {
                    continue;
                }

                remaining--;
                for (var direction = HexDirection.Up; direction <= HexDirection.RightDown; direction++)
                {
                    var next = Step(cell, direction);
                    if (candidates.Contains(next) && !frontier.Contains(next))
                    {
                        frontier.Add(next);
                    }
                }
            }
            frontier.Clear();
        }
        return pits;
    }

    public Dictionary<(int x, int y), FloorObject> PlanLandscape(List<(int x, int y)> free,
        HashSet<(int x, int y)> pits, (int x, int y) player, (int x, int y) stair, int floor,
        bool hasCrates, bool hasLoot, bool hasRocks)
    {
        var plan = new Dictionary<(int x, int y), FloorObject>();
        if (floor < 2 || !hasCrates)
        {
            return plan;
        }

        // Preserve the bridge and both approaches, even when the other bridge remains open.
        bool NearBridge((int x, int y) cell)
        {
            for (int y = cell.y - 1; y <= cell.y + 1; y++)
            {
                if (!pits.Contains((cell.x, y)) && pits.Contains((cell.x - 1, y)) && pits.Contains((cell.x + 1, y)))
                {
                    return true;
                }
            }
            return false;
        }

        var available = free.FindAll(c => c != player && c != stair && !pits.Contains(c) && !NearBridge(c));
        bool Open((int x, int y) cell) => !pits.Contains(cell) && !plan.ContainsKey(cell);
        bool Place(FloorObject kind, int min, int max)
        {
            var choices = available.FindAll(c => Distance(c, player) >= min && Distance(c, player) <= max &&
                (kind == FloorObject.Rock || c.y > player.y));
            while (choices.Count > 0)
            {
                int index = _landscapeRandom.Next(choices.Count);
                var cell = choices[index];
                choices.RemoveAt(index);
                plan.Add(cell, kind);
                // Enemies must reach the hero without first breaking or collecting anything.
                if (Explore(player, Open) == _queue.Length - pits.Count - plan.Count)
                {
                    available.RemoveAll(c => Distance(c, cell) < 2);
                    return true;
                }
                plan.Remove(cell);
            }
            return false;
        }

        if (!Place(FloorObject.Crate, floor == 2 ? 1 : 2, floor == 2 ? 1 : 4))
        {
            Place(FloorObject.Crate, 1, _queue.Length);
        }
        if (hasLoot && floor % 2 == 1)
        {
            Place(_landscapeRandom.Next(2) == 0 ? FloorObject.Power : FloorObject.Shield, 2, 6);
        }
        if (hasRocks && floor >= 4)
        {
            int count = floor < 10 ? 3 : floor < 15 ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                if (!Place(FloorObject.Rock, 2, _queue.Length))
                {
                    break;
                }
            }
        }
        return plan;
    }

    public (int x, int y)? ChooseSpawn(List<(int x, int y)> free, (int x, int y) player,
        (int x, int y) stair, bool isRanged, bool isFirst)
    {
        // The opening warrior should meet a player who advances after one turn.
        var candidates = new List<(int x, int y)>();
        var closest = new List<(int x, int y)>();
        int nearest = int.MaxValue;
        foreach (var cell in free)
        {
            int distance = Distance(cell, player);
            if (cell == stair || distance < (isRanged ? 4 : 3))
            {
                continue;
            }

            if (distance < nearest)
            {
                nearest = distance;
                closest.Clear();
            }
            if (distance == nearest)
            {
                closest.Add(cell);
            }
            if (distance >= 4)
            {
                candidates.Add(cell);
            }
        }

        var options = isFirst && !isRanged || candidates.Count == 0 ? closest : candidates;
        if (options.Count == 0)
        {
            return null;
        }
        return options[_random.Next(options.Count)];
    }

    public (int x, int y)? ChooseStair(List<(int x, int y)> free, (int x, int y) preferred)
    {
        if (free.Contains(preferred))
        {
            return preferred;
        }

        // A unit or its remains can occupy the intended exit during the fight.
        (int x, int y)? best = null;
        foreach (var cell in free)
        {
            if (!best.HasValue || cell.y > best.Value.y ||
                (cell.y == best.Value.y && Math.Abs(cell.x - preferred.x) < Math.Abs(best.Value.x - preferred.x)))
            {
                best = cell;
            }
        }
        return best;
    }

    internal (int x, int y)? Nearest((int x, int y) from, Func<(int x, int y), bool> canEnter,
        Func<(int x, int y), bool> isTarget)
    {
        if (!Contains(from))
        {
            return null;
        }
        // Explore fills the queue in increasing walking distance, including detours.
        int count = Explore(from, canEnter);
        for (int i = 0; i < count; i++)
        {
            var cell = Position(_queue[i]);
            if (isTarget(cell))
            {
                return cell;
            }
        }
        return null;
    }

    public (int x, int y)? FirstStep((int x, int y) from, (int x, int y) to, Func<(int x, int y), bool> canEnter)
    {
        if (from == to || !Contains(from) || !Contains(to))
        {
            return null;
        }

        int target = Index(to);
        Explore(from, canEnter, target);
        if (_parents[target] < 0)
        {
            return null;
        }

        int start = Index(from);
        while (_parents[target] != start)
        {
            target = _parents[target];
        }
        return Position(target);
    }

    private int Index((int x, int y) cell) => cell.y * _width + cell.x;
    private (int x, int y) Position(int index) => (index % _width, index / _width);

    // Reuse the same buffers for the connectivity check and tactical pathfinding.
    private int Explore((int x, int y) from, Func<(int x, int y), bool> canEnter, int target = -1)
    {
        Array.Fill(_parents, -1);
        int start = Index(from);
        _parents[start] = start;
        _queue[0] = start;
        int count = 1;
        for (int head = 0; head < count; head++)
        {
            int current = _queue[head];
            var cell = Position(current);
            for (var direction = HexDirection.Up; direction <= HexDirection.RightDown; direction++)
            {
                var next = Step(cell, direction);
                if (!Contains(next))
                {
                    continue;
                }
                int index = Index(next);
                if (_parents[index] >= 0 || !canEnter(next))
                {
                    continue;
                }

                _parents[index] = current;
                _queue[count++] = index;
                if (index == target)
                {
                    return count;
                }
            }
        }
        return count;
    }
}
