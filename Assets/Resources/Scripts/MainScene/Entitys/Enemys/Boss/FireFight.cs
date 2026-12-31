using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;

// BossStep is the next pending action. Keep the final advertised cells, including
// the escape hole, even if a free hero action moves the target before the response.
internal static class FireFight
{
    internal static async UniTask Respond(DungeonBoss leader)
    {
        var axe = leader.Role == "crown" ? null : leader;
        var crown = leader.Role == "axe" ? leader.Partner : leader;
        var turn = leader.Turn;
        switch (turn.Step)
        {
            case BossStep.Strip:
                await StrikeStrip(axe);
                break;
            case BossStep.Ember:
                if (leader.Split) WarnRays(axe, crown, false);
                else Aim(leader, false);
                break;
            case BossStep.Jump:
                await Jump(leader);
                break;
            case BossStep.Crown:
                WarnRays(axe, crown, false);
                break;
            case BossStep.Rays:
            case BossStep.Rotate:
                await Wave(axe, crown);
                break;
            default:
                turn.SeriesPhase = leader.Phase;
                if (axe) MarkStrip(axe, 1);
                else WarnRays(null, crown, false);
                break;
        }
    }

    private static void MarkStrip(DungeonBoss axe, int strike)
    {
        var map = axe.Map;
        var hero = map.GetPlayerCell();
        var turn = axe.Turn;
        var exits = BossBoard.Exits(map);
        List<MapCell> Strip(int axis)
        {
            var strip = new List<MapCell> { hero };
            for (int d = axis; d < 6; d += 3)
            {
                var cell = BossBoard.Step(map, hero, d);
                if (cell && cell.EntityInside is not DungeonBoss) strip.Add(cell);
            }
            return strip;
        }
        var best = Enumerable.Range(0, 3).Where(axis => strike == 1 || axis != turn.Axis)
            .Select(axis => (axis, cells: Strip(axis)))
            .OrderBy(item => exits.All(item.cells.Contains))
            .ThenByDescending(item => item.cells.Count).ThenBy(item => item.axis).First();
        if (exits.All(best.cells.Contains)) best.cells.Remove(exits.FirstOrDefault() ?? hero);
        turn.Axis = best.axis;
        turn.Strike = strike;
        turn.Mark(BossStep.Strip, best.cells, axe.Damage, hero);
        turn.Present(axe);
    }

    private static async UniTask StrikeStrip(DungeonBoss axe)
    {
        var turn = axe.Turn;
        var hero = axe.Map.GetPlayerCell();
        await axe.Strike("strip", axe.Map.GetCellWithNumber(turn.Target),
            turn.Zone.Contains(hero.Number) ? turn.Damage : 0);
        if (!axe.Active || turn != axe.Turn) return;
        axe.Motion.ClearWarning();
        turn.Trail = turn.Trail.Union(turn.Zone).ToArray();
        turn.Clear(BossStep.Ember);
        if (turn.SeriesPhase == 3 && !axe.Split && turn.Strike == 1)
        {
            MarkStrip(axe, 2);
            return;
        }
        turn.Present(axe);
        if (!axe.Split && !turn.TrailShown)
        {
            turn.TrailShown = true;
            CombatFloat.BossHint(axe, DataBook.Text("FireFight.Trail", "Встань на след и замани Владыку"));
        }
    }

    private static void Aim(DungeonBoss lord, bool chase)
    {
        var turn = lord.Turn;
        var hero = lord.Map.GetPlayerCell();
        turn.Chase = chase;
        turn.Mark(BossStep.Jump, new[] { hero }, DataBook.Int("fire.jumpDamage", 3), hero);
        turn.Echo = turn.Trail.Except(turn.Zone).ToArray();
        turn.EchoDamage = DataBook.Int("fire.echoDamage", 2);
        Escape(lord.Map, turn);
        turn.Present(lord);
        if (!turn.JumpShown)
        {
            turn.JumpShown = true;
            CombatFloat.BossHint(lord, DataBook.Text("FireFight.Jump", "Теперь шагни в сторону!"));
        }
    }

    private static async UniTask Jump(DungeonBoss lord)
    {
        var turn = lord.Turn;
        var map = lord.Map;
        var target = map.GetCellWithNumber(turn.Target);
        var hero = map.GetPlayerCell();
        bool direct = turn.Zone.Contains(hero.Number);
        int hit = direct ? turn.Damage : turn.Echo.Contains(hero.Number) ? turn.EchoDamage : 0;
        var destination = lord.Rooted ? target : BossBoard.Landing(lord, target);
        bool trap = !lord.Rooted && destination == target && turn.Trail.Contains(turn.Target);
        if (lord.Rooted) await lord.Strike("wave", target, hit);
        else await lord.Travel(turn.Chase ? "chase" : "jump", destination, impact: hit);

        // Interception may already have defeated or divided the Lord.
        if (!lord.Active || lord.Turn != turn) return;
        lord.Motion.ClearWarning();
        turn.Trail = Array.Empty<int>();
        lord.Motion.Trail(Array.Empty<MapCell>());
        if (trap && lord.ThisMapSell == target) await lord.GetDamage(DataBook.Int("fire.trapDamage", 25));
        if (!lord.Active || lord.Turn != turn || !map.Model.Player.IsAlife) return;
        turn.Clear(turn.SeriesPhase == 1 ? BossStep.Start : BossStep.Crown);
        turn.Chase = false;
        if (direct) Aim(lord, true);
    }

    private static List<MapCell> Rays(DungeonBoss crown, int offset)
    {
        var result = new List<MapCell>();
        for (int d = offset; d < 6; d += 2)
        {
            var next = crown.ThisMapSell;
            while ((next = BossBoard.Step(crown.Map, next, d))) result.Add(next);
        }
        return result;
    }

    private static void WarnRays(DungeonBoss axe, DungeonBoss crown, bool rotate)
    {
        var leader = axe ? axe : crown;
        var turn = leader.Turn;
        var map = leader.Map;
        var cells = new List<MapCell>();
        turn.Echo = axe && !rotate ? turn.Trail : Array.Empty<int>();
        turn.EchoDamage = DataBook.Int("fire.echoDamage", 2);
        if (crown)
        {
            if (rotate)
            {
                turn.Axis ^= 1;
                cells = Rays(crown, turn.Axis);
            }
            else
            {
                var exits = BossBoard.Exits(map);
                var hero = map.GetPlayerCell();
                var best = Enumerable.Range(0, 2).Select(axis => (axis, cells: Rays(crown, axis)))
                    .OrderBy(item => exits.All(cell => item.cells.Contains(cell) || turn.Echo.Contains(cell.Number)))
                    .ThenByDescending(item => item.cells.Contains(hero)).ThenBy(item => item.axis).First();
                cells = best.cells;
                turn.Axis = best.axis;
            }
        }
        turn.Mark(rotate ? BossStep.Rotate : BossStep.Rays, cells, DataBook.Int("fire.rayDamage", 2));
        Escape(map, turn);
        leader.Turn.Present(leader);
        if (crown && crown != leader) turn.Present(crown);
    }

    private static void Escape(Map map, BossTurn turn)
    {
        var exits = BossBoard.Exits(map);
        if (exits.Any(cell => !turn.Zone.Contains(cell.Number) && !turn.Echo.Contains(cell.Number))) return;
        int skip = (exits.FirstOrDefault() ?? map.GetPlayerCell()).Number;
        turn.Zone = turn.Zone.Where(id => id != skip).ToArray();
        turn.Echo = turn.Echo.Where(id => id != skip).ToArray();
    }

    private static async UniTask Wave(DungeonBoss axe, DungeonBoss crown)
    {
        var leader = axe ? axe : crown;
        var turn = leader.Turn;
        int cell = leader.Map.GetPlayerCell().Number;
        bool rotate = turn.Step == BossStep.Rays;
        // The owner of a crossing is always the crown. Never ask the player to block twice.
        bool ray = crown && turn.Zone.Contains(cell);
        bool echo = axe && turn.Echo.Contains(cell);
        var rays = crown ? crown.Strike("rays", null, ray ? turn.Damage : 0) : UniTask.CompletedTask;
        var burst = axe && turn.Echo.Length != 0
            ? axe.Strike("echo", null, !ray && echo ? turn.EchoDamage : 0) : UniTask.CompletedTask;
        await UniTask.WhenAll(rays, burst);
        // A Guardian counter can split the Lord during this very hit. The old
        // crown reference now names the axe and must never advertise a rotation.
        if (leader && leader.Turn != turn) return;
        if (axe && axe.Active)
        {
            axe.Motion.ClearWarning();
            axe.Motion.Trail(Array.Empty<MapCell>());
        }
        if (crown && crown.Active && crown != axe) crown.Motion.ClearWarning();
        turn.Clear();
        turn.Trail = Array.Empty<int>();
        if (rotate && crown && crown.Active && crown.Map.Model.Player.IsAlife)
            WarnRays(axe && axe.Active ? axe : null, crown, true);
    }

    // One source may die between warning and contact. Keep the survivor's exact cells
    // and deadline. Never recompute the safe hole or advance to an unannounced hit.
    internal static void LosePart(DungeonBoss survivor)
    {
        var turn = survivor.Turn;
        if (survivor.Role == "crown")
        {
            turn.Echo = turn.Trail = Array.Empty<int>();
            if (turn.Step is not (BossStep.Rays or BossStep.Rotate)) turn.Clear();
        }
        else if (turn.Step == BossStep.Rays && turn.Echo.Length > 0)
        {
            turn.Zone = Array.Empty<int>();
        }
        else if (turn.Step is not (BossStep.Strip or BossStep.Ember))
        {
            turn.Clear();
        }
    }
}
