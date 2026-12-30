using Cysharp.Threading.Tasks;

public class StagesManager
{
    public StageBoss CurrentStage;
    private readonly DungeonBoss _boss;
    private readonly TankStage _tank;
    internal int Armor => _tank.Armor;
    internal int Phase => CurrentStage is StandartStage ? 1 : CurrentStage is TankStage ? 2 : 3;

    internal StagesManager(DungeonBoss boss)
    {
        _boss = boss;
        _tank = boss.GetComponent<TankStage>();
        foreach (var stage in boss.GetComponents<StageBoss>()) stage.Init(boss);
        UpdatePhase();
    }

    internal void UpdatePhase()
    {
        StageBoss next = DungeonBoss.PhaseAt(_boss.XP) switch
        {
            StagesBoss.Standart => _boss.GetComponent<StandartStage>(),
            StagesBoss.Tank => _tank,
            _ => _boss.GetComponent<KillerStage>()
        };
        if (CurrentStage == next) return;
        if (CurrentStage && Campaign.CurrentFloor != 100)
        {
            var turn = _boss.Turn;
            turn.Ordinary = 0;
            // Keep an announced ram and its power, even across two phase boundaries.
            if (turn.Step != BossStep.Ram)
            {
                _boss.Motion.ClearWarning();
                turn.Clear();
            }
        }
        CurrentStage = next;
        _boss.ChangeDamage(next switch
        {
            TankStage => DungeonBoss.Setting("tankDamage", 1, 2, 2),
            KillerStage => DungeonBoss.Setting("killerDamage", 1, 2, 2),
            _ => DungeonBoss.Setting("damage", 1, 2, 2)
        });
        int plates = next == _tank && Campaign.CurrentFloor != 100
            ? DungeonBoss.Setting("armor", 2, 4, 0) : 0;
        if (_boss.SavedState is { Phase: StagesBoss.Tank } saved)
            plates = System.Math.Min(plates, saved.Armor);
        _tank.SetArmor(plates);
    }

    internal int Absorb(int damage)
    {
        if (Armor == 0) return damage;
        RemoveArmor(1);
        return Campaign.CurrentFloor == 50 ? System.Math.Max(0, damage - DataBook.Int("frost.absorb", 10)) : 0;
    }

    internal void RemoveArmor(int count)
    {
        _tank.SetArmor(System.Math.Max(0, Armor - count));
        _boss.ShowPose();
    }

    public UniTask Action() => Campaign.CurrentFloor switch
    {
        50 => FrostFight.Respond(_boss),
        100 => FireFight.Respond(_boss),
        _ => CurrentStage.Action()
    };
}
