using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;

internal static class FrostFight
{
    internal static async UniTask Respond(DungeonBoss jarl)
    {
        var turn = jarl.Turn;
        if (turn.Step == BossStep.Ram)
        {
            await Resolve(jarl);
            return;
        }
        if (turn.Step == BossStep.Substitute)
        {
            turn.Clear();
            turn.Ordinary = DataBook.Int("frost.interval", 2);
            await jarl.Ordinary("shard");
            return;
        }
        if (turn.Ordinary > 0)
        {
            turn.Ordinary--;
            await jarl.Ordinary("shard");
            return;
        }
        if (jarl.Phase == 1 && turn.SeriesPhase == 0 &&
            Allies.Distance(jarl.ThisMapSell, jarl.Map.GetPlayerCell()) > DataBook.Int("frost.firstRange", 3))
        {
            await jarl.StepCloser();
            return;
        }
        turn.SeriesPhase = jarl.Phase;
        if (!Prepare(jarl, 1))
        {
            turn.Ordinary = DataBook.Int("frost.interval", 2);
            await jarl.Ordinary("shard");
        }
    }

    private static bool Prepare(DungeonBoss jarl, int strike)
    {
        var lane = Path(jarl.Map, jarl.ThisMapSell, jarl.Map.GetPlayerCell());
        if (lane.Count == 0) return false;
        int phase = jarl.Phase;
        var turn = jarl.Turn;
        turn.Strike = strike;
        turn.Mark(BossStep.Ram, lane, DataBook.Int("frost.ram" + phase, phase + 2), lane.Last());
        turn.Present(jarl);
        return true;
    }

    // Distances from the target break ties by board index rather than random state.
    // The final direction matters: its continuation can point into an ice block.
    internal static List<MapCell> Path(Map map, MapCell origin, MapCell target)
    {
        var distance = new Dictionary<MapCell, int> { [target] = 0 };
        var queue = new Queue<MapCell>();
        queue.Enqueue(target);
        var lane = new List<MapCell>();
        while (queue.Count > 0 && !distance.ContainsKey(origin))
        {
            var next = queue.Dequeue();
            foreach (var cell in map.Presenter.GetNeighbors(next))
            {
                if (cell.IsBlocked || distance.ContainsKey(cell)) continue;
                distance.Add(cell, distance[next] + 1);
                queue.Enqueue(cell);
            }
        }
        if (origin == target || !distance.ContainsKey(origin)) return lane;

        var exits = BossBoard.Exits(map);
        var current = origin;
        var previous = origin;
        while (current != target)
        {
            previous = current;
            current = map.Presenter.GetNeighbors(previous)
                .Where(cell => distance.TryGetValue(cell, out int steps) && steps == distance[previous] - 1)
                .OrderBy(cell => cell != target && exits.Count == 1 && exits[0] == cell)
                .ThenBy(BossBoard.Index).First();
            lane.Add(current);
        }
        if (exits.All(lane.Contains)) return new List<MapCell>();
        for (int d = 0; d < 6; d++)
        {
            if (BossBoard.Step(map, previous, d) != target) continue;
            var extra = BossBoard.Step(map, target, d);
            if (extra && exits.Any(cell => cell != extra && !lane.Contains(cell))) lane.Add(extra);
            break;
        }
        return lane;
    }

    private static async UniTask Resolve(DungeonBoss jarl)
    {
        var turn = jarl.Turn;
        var hero = jarl.Map.GetPlayerCell();
        var end = jarl.ThisMapSell;
        MapCell rock = null;
        bool hit = false;
        foreach (int number in turn.Zone)
        {
            var cell = jarl.Map.GetCellWithNumber(number);
            if (cell == hero)
            {
                hit = true;
                break;
            }
            if (cell.GlacierIndex != 0) rock = cell;
            if (!cell.CanEnemyEnter) break;
            end = cell;
        }

        if (jarl.Rooted)
        {
            await jarl.Strike("wave", jarl.Map.GetCellWithNumber(turn.Target),
                turn.Zone.Contains(hero.Number) ? turn.Damage : 0);
        }
        else
        {
            await jarl.Travel("ram", end, () =>
            {
                if (rock) Glaciers.Shatter(jarl.Map, rock);
            }, hit ? turn.Damage : 0);
            if (!jarl.Active) return;
            if (rock)
            {
                await jarl.Motion.Play("rock", rock);
                if (!jarl.Active) return;
                if (jarl.Armor > 0) jarl.RemoveArmor(DataBook.Int("frost.crashArmor", 3));
                else await jarl.GetDamage(DataBook.Int("frost.crashDamage", 20));
            }
        }
        if (!jarl.Active) return;
        jarl.Motion.ClearWarning();
        turn.Clear();
        if (turn.SeriesPhase != jarl.Phase || !jarl.Map.Model.Player.IsAlife) return;
        int count = DataBook.Int("frost.count" + jarl.Phase, jarl.Phase == 3 ? 2 : 1);
        if (turn.Strike < count)
        {
            if (!Prepare(jarl, turn.Strike + 1)) turn.Step = BossStep.Substitute;
        }
        else turn.Ordinary = DataBook.Int("frost.interval", 2);
    }
}
