using System.Collections.Generic;
using System.Linq;

// One reverse search for a whole enemy turn. Only actual reservations allow a step.
internal sealed class EnemyRoutes
{
    private readonly MapPresenter _presenter;
    private readonly MapCell _hero;
    private readonly Dictionary<MapCell, int> _distance = new();
    private readonly HashSet<MapCell> _origins = new();
    private readonly HashSet<Warrior> _flankers = new();

    internal EnemyRoutes(Map map, BaseEntity[] actors)
    {
        _presenter = map.Presenter;
        _hero = map.GetPlayerCell();
        int index = 0;
        foreach (var actor in actors)
        {
            _origins.Add(actor.ThisMapSell);
            if (actor is Warrior warrior && index++ % 2 == 1)
            {
                _flankers.Add(warrior);
            }
        }

        var frontier = new Queue<MapCell>();
        frontier.Enqueue(_hero);
        _distance.Add(_hero, 0);
        while (frontier.Count > 0)
        {
            var cell = frontier.Dequeue();
            int steps = _distance[cell] + 1;
            foreach (var next in _presenter.GetNeighbors(cell))
            {
                if (next.IsEnemyTerrain && _distance.TryAdd(next, steps))
                {
                    frontier.Enqueue(next);
                }
            }
        }
    }

    // Ranged and scripted enemies keep their own decisions. Melee fighters advance front to back.
    internal IEnumerable<BaseEntity> InOrder(BaseEntity[] actors) =>
        actors.OrderBy(actor => actor is Warrior ? Distance(actor.ThisMapSell) : -1);

    internal MapCell FirstStep(Warrior warrior)
    {
        var from = warrior.ThisMapSell;
        if (_flankers.Contains(warrior))
        {
            // Preserve the open route around the line when there is one.
            var flank = _presenter.FindOpenStep(from, _hero, _origins);
            if (flank)
            {
                return flank;
            }
        }

        int steps = Distance(from);
        MapCell best = null;
        foreach (var next in _presenter.GetNeighbors(from))
        {
            if (!next.CanEnemyEnter || Distance(next) >= steps)
            {
                continue;
            }
            if (_origins.Contains(next))
            {
                return next;
            }
            best ??= next;
        }
        return best ?? _presenter.NextStepToward(from, _hero);
    }

    private int Distance(MapCell cell) => _distance.TryGetValue(cell, out int steps) ? steps : int.MaxValue;
}
