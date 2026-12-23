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

        int damage = _thisPlayer.Build.Attack(_thisPlayer.MeleePower, _thisPlayer.HasAxe);
        _map.Presenter.ClearPlayerMove();
        // Apply both hits on contact. Recovery and any surviving target's flash overlap.
        var first = UniTask.FromResult(false);
        var second = UniTask.FromResult(false);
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
        bool killedFirst = await first;
        bool killedSecond = await second;
        if (targets.Length > 1)
        {
            if (killedFirst && killedSecond && _thisPlayer.Build.Path == HeroPath.Berserker &&
                _thisPlayer.HasAxe && _thisPlayer.XP > 0)
            {
                _thisPlayer.Heal(DataBook.Int("berserker.heal", 2)); // Лечение за двойное убийство
            }
            AchievementsManager.Instance.AddProgress("DoubleStrike", 1);
        }
    }

    private static UniTask<bool> DamageAsync(BaseEntity enemy, int damage)
    {
        return enemy && enemy.IsAlife ? enemy.GetDamage(damage) : UniTask.FromResult(false);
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
