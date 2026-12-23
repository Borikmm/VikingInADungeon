public sealed class Assassin : Warrior
{
    protected override int StepsPerTurn => DataBook.Int("killer.steps", 2) + (IsRare ? DataBook.Int("rare.extraStep", 1) : 0);

    protected override void InitEntity()
    {
        MoveAnimSpeed = 0.18f;
        InitRanked(EnemyType.killer);
    }
}
