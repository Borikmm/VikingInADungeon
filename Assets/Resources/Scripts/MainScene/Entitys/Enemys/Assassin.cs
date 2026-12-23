public sealed class Assassin : Warrior
{
    protected override int StepsPerTurn => 2;

    protected override void InitEntity()
    {
        MoveAnimSpeed = 0.18f;
        InitRanked(EnemyType.killer);
    }
}
