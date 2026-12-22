using Cysharp.Threading.Tasks;

public class TutorWarrior : Warrior
{
    private bool _hasPrompted;

    protected override void InitEntity()
    {
        _enemyType = EnemyType.warriorTutor;
        _xp = 5;
        _damage = 1;
    }

    public override async UniTask Action()
    {
        if (_isDeadOnNextIter)
        {
            return;
        }

        var player = Map.GetPlayerCell();
        if (!IsAdjacentTo(player))
        {
            await MoveEnemyTowardsPlayer(player);
        }

        if (this && player && !_hasPrompted && IsAdjacentTo(player))
        {
            _hasPrompted = true;
            BootStrap.EventBus.Raise(new TutorEnemyClosest());
        }
    }

    private bool IsAdjacentTo(MapCell cell)
    {
        return FlatHexGrid.Distance((ThisMapSell.X, ThisMapSell.Y), (cell.X, cell.Y)) == 1;
    }
}
