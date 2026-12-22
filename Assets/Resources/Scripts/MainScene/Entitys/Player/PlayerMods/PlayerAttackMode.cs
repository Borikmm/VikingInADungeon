using Cysharp.Threading.Tasks;
using System.Linq;

public class PlayerAttackMode : PlayerMode
{
    public PlayerAttackMode(Map map, Player player, PlayerModel model) : base(map, player, model)
    {
    }

    public override void InfinityAction()
    {
    }

    public override async UniTask ModeAction(MapCell cell)
    {
        if (cell.HasCrate)
        {
            _map.Presenter.ClearPlayerMove();
            await _thisPlayer.AttackAnimation(cell.transform, cell.Pickup.BreakCrate);
            return;
        }

        if (cell.EntityInside is not Enemy target || !target.IsAlife)
        {
            return;
        }

        // Pick the second target next to the selected enemy first, then the weakest one.
        var targets = _map.Presenter.GreenCells
            .Where(other => other.EntityInside is Enemy enemy && enemy.IsAlife && enemy != target)
            .OrderBy(other => FlatHexGrid.Distance((cell.X, cell.Y), (other.X, other.Y)))
            .ThenBy(other => other.EntityInside.XP)
            .Select(other => other.EntityInside)
            .Take(_model.IsHaveWeapon ? _model.RadiusAttack - 1 : 0)
            .Prepend(target).ToArray();

        bool axe = _thisPlayer is PlayerViking && _model.IsHaveWeapon;
        int power = _thisPlayer.IsTutor || target is DungeonBoss ? _model.HandDamage : 1;
        int damage = _thisPlayer.Build.Attack(power, axe);
        _map.Presenter.ClearPlayerMove();
        // Apply both hits on contact. Recovery and any surviving target's flash overlap.
        UniTask first = UniTask.CompletedTask;
        UniTask second = UniTask.CompletedTask;
        void Hit()
        {
            first = DamageAsync(targets[0], damage);
            if (targets.Length > 1)
            {
                second = DamageAsync(targets[1], damage);
            }
        }

        if (targets.Length > 1 && _thisPlayer is PlayerViking viking)
        {
            var centre = (targets[0].transform.position + targets[1].transform.position) / 2f;
            await viking.RadiusAttackAnimation(centre, Hit);
        }
        else
        {
            await _thisPlayer.AttackAnimation(target.transform, Hit);
        }
        await first;
        await second;
        if (targets.Length > 1)
        {
            AchievementsManager.Instance.AddProgress("DoubleStrike", 1);
        }
    }

    private static async UniTask DamageAsync(BaseEntity enemy, int damage)
    {
        if (enemy && enemy.IsAlife)
        {
            await enemy.GetDamage(damage);
        }
    }

    public override void ModeSeeCells()
    {
        foreach (var cell in _map.Presenter.GetNeighbors(_thisPlayer.ThisMapSell))
        {
            if (cell.HasCrate || (cell.EntityInside is Enemy enemy && enemy.IsAlife))
            {
                _map.Presenter.RecolorToGreenCell(cell);
            }
        }
    }
}
