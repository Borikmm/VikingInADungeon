using Cysharp.Threading.Tasks;
using System.Linq;

public class TankStage : StageBoss
{
    private int _armorRemain;
    internal int Armor => _armorRemain;
    internal void SetArmor(int value) => _armorRemain = value;

    public override async UniTask Action()
    {
        var turn = Boss.Turn;
        var hero = Boss.Map.GetPlayerCell();
        if (turn.Step == BossStep.Start)
        {
            turn.Mark(BossStep.Shield, new[] { hero }, DataBook.Int("boss.shieldDamage", 2), hero);
            turn.Present(Boss);
            return;
        }
        if (turn.Step == BossStep.Shield)
        {
            bool hit = turn.Zone.Contains(hero.Number);
            await Boss.Strike("shield", Boss.Map.GetCellWithNumber(turn.Target), hit ? turn.Damage : 0);
            if (!Boss.Active || Boss.Phase != 2) return;
            Boss.Motion.ClearWarning();
            turn.Clear(BossStep.Pursue);
            if (!hit)
            {
                Boss.RemoveArmor(1);
                await Boss.StepCloser();
            }
            return;
        }
        await Boss.Ordinary();
    }
}
