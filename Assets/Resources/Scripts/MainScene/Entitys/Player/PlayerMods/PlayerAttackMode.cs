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
        if (cell == _map.Events?.Chain)
        {
            _map.Presenter.ClearPlayerMove();
            var cut = UniTask.CompletedTask;
            await _thisPlayer.AttackAnimation(cell.transform, () => cut = _map.Events.CutAsync());
            await cut;
            return;
        }
        if (_map.Events?.IsBarrel(cell) == true)
        {
            await _map.Events.StrikeBarrelAsync(cell);
            return;
        }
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

        bool grit = _thisPlayer.HasAxe && _thisPlayer.Build.Skills.Grit;
        int firstHealth = targets[0].XP;
        int secondHealth = targets.Length > 1 ? targets[1].XP : 0;
        int damage = _thisPlayer.Build.Attack(_thisPlayer.MeleePower, _thisPlayer.HasAxe);
        _map.Presenter.ClearPlayerMove();
        // Apply both hits on contact. Recovery and any surviving target's flash overlap.
        var first = UniTask.FromResult(false);
        var second = UniTask.FromResult(false);
        void Hit()
        {
            first = BattleSkills.Attack(_thisPlayer, (Enemy)targets[0], damage, melee: true, grit: grit);
            if (targets.Length > 1)
            {
                second = BattleSkills.Attack(_thisPlayer, (Enemy)targets[1], damage, melee: true, secondary: true, grit: grit);
            }
            if (_thisPlayer.HasAxe || _thisPlayer.Build.IsArcher)
            {
                _thisPlayer.Build.Skills.Charged = false;
            }
        }

        if (targets.Length > 1 && _thisPlayer is PlayerViking viking)
        {
            viking.BeginSwing();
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
            // Repeat the surviving target's actual loss, including its own modifiers and armour.
            int repeated = killedFirst == killedSecond ? 0 : killedFirst
                ? secondHealth - targets[1].XP : firstHealth - targets[0].XP;
            await BattleSkills.DoubleSwing(_thisPlayer, targets, killedFirst, killedSecond, repeated);
            _thisPlayer.EndSwing();
            AchievementsManager.Instance.AddProgress("DoubleStrike", 1);
        }
    }

    public override void ModeSeeCells()
    {
        foreach (var cell in _map.Presenter.GetNeighbors(_thisPlayer.ThisMapSell))
        {
            if (cell.HasCrate || _map.Events?.CanStrikeFixture(cell) == true || (cell.EntityInside is Enemy enemy && enemy.IsAlife))
            {
                _map.Presenter.RecolorToGreenCell(cell);
            }
        }
    }
}
