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

        int damage = _thisPlayer.Build.Attack(_model.HandDamage, _model.IsHaveWeapon);
        _map.Presenter.ClearPlayerMove();
        if (targets.Length > 1 && _thisPlayer is PlayerViking viking)
        {
            await viking.RadiusAttackAnimation((targets[0].transform.position + targets[1].transform.position) / 2f);
        }
        else
        {
            await _thisPlayer.AttackAnimation(target.transform);
        }
        foreach (var enemy in targets)
        {
            if (enemy && enemy.IsAlife)
            {
                await enemy.GetDamage(damage);
            }
        }
        if (targets.Length > 1)
        {
            AchievementsManager.Instance.AddProgress("DoubleStrike", 1);
        }
    }

    public override void ModeSeeCells()
    {
        foreach (var cell in _map.Presenter.GetNeighbors(_thisPlayer.ThisMapSell))
        {
            if (cell.EntityInside is Enemy enemy && enemy.IsAlife)
            {
                _map.Presenter.RecolorToGreenCell(cell);
            }
        }
    }
}
