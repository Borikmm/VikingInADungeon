using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;

public class KillerStage : StageBoss
{
    internal static int AttackAngle((int x, int y) boss, (int x, int y) player)
    {
        double dx = (player.x - boss.x) * System.Math.Sqrt(3);
        int dy = 2 * (player.y - boss.y) + (player.x & 1) - (boss.x & 1);
        int sector = (int)System.Math.Round(System.Math.Atan2(dy, dx) * 6 / System.Math.PI);
        return (sector + 12) % 12 * 30;
    }

    private List<MapCell> Swing(MapCell hero)
    {
        var from = Boss.ThisMapSell;
        int angle = AttackAngle((from.X, from.Y), (hero.X, hero.Y));
        int[] directions = angle switch
        {
            90 or 270 => new[] { 1, 2, 4, 5 },
            60 or 240 => new[] { 5, 2 },
            120 or 300 => new[] { 4, 1 },
            210 => new[] { 0, 2 },
            150 => new[] { 1, 3 },
            30 => new[] { 5, 3 },
            330 => new[] { 0, 4 },
            _ => new[] { 0, 3 }
        };
        var area = new List<MapCell> { hero };
        foreach (int d in directions)
        {
            var next = BossBoard.Step(Boss.Map, hero, d);
            if (next && next != from) area.Add(next);
        }
        var exits = BossBoard.Exits(Boss.Map);
        if (exits.All(area.Contains)) area.Remove(exits.FirstOrDefault() ?? hero);
        return area;
    }

    public override async UniTask Action()
    {
        var turn = Boss.Turn;
        var hero = Boss.Map.GetPlayerCell();
        if (turn.Step == BossStep.Fury)
        {
            int amount = turn.Zone.Contains(hero.Number) ? turn.Damage : 0;
            await Boss.Strike("fury", Boss.Map.GetCellWithNumber(turn.Target), amount);
            if (!Boss.Active) return;
            Boss.Motion.ClearWarning();
            turn.Clear();
            turn.Ordinary = DataBook.Int("boss.interval", 2);
            return;
        }
        if (turn.Ordinary > 0)
        {
            turn.Ordinary--;
            await Boss.Ordinary("throw", DataBook.Int("boss.throw", 2));
            return;
        }
        turn.Mark(BossStep.Fury, Swing(hero), DataBook.Int("boss.slamDamage", 2), hero);
        turn.Present(Boss);
    }
}
