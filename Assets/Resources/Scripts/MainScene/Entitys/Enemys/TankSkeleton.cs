public sealed class TankSkeleton : Warrior
{
    protected override void InitEntity()
    {
        InitRanked(EnemyType.tank);
    }
}
