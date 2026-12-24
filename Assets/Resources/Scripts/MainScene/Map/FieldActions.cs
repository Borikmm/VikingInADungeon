using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

internal sealed partial class FieldEvents
{
    internal Feat? Selected { get; private set; }
    internal bool Aiming => Selected.HasValue;

    internal static void CancelAim(Map map)
    {
        if (map && map.Events?.Aiming == true)
        {
            map.Events.Selected = null;
            map.Presenter.ClearPlayerMove();
            map.Model.Player.RefreshStatus();
        }
    }

    internal void Aim(Feat feat)
    {
        if (!_player.CanUseItem || _acting || _player.Build.Skills.BonusStep ||
            feat is not (Feat.Barrel or Feat.Push))
        {
            return;
        }
        bool cancel = Selected == feat;
        CancelAim(_map);
        if (cancel || !_player.Build.Skills.Ready(feat))
        {
            _player.RedrawMayBeMove();
            return;
        }

        _map.Presenter.ClearPlayerMove();
        Selected = feat;
        for (var direction = HexDirection.Up; direction <= HexDirection.RightDown; direction++)
        {
            MapCell cell = Target(direction, feat);
            if (cell)
            {
                _map.Presenter.RecolorToGreenCell(cell);
            }
        }
        if (_map.Presenter.GreenCells.Count == 0)
        {
            Selected = null;
            PickupEffect.Label(_map.GetPlayerCell(), Feats.Icon(feat), DataBook.Text("Field.NoTargets", "Нет цели"));
            _player.RedrawMayBeMove();
        }
        _player.RefreshStatus();
    }

    private MapCell Next(MapCell cell, HexDirection direction)
    {
        var next = FlatHexGrid.Step((cell.X, cell.Y), direction);
        return _map.Model.Grid.Contains(next) ? _map.GetCellWithXY(next.x, next.y) : null;
    }

    private MapCell Target(HexDirection direction, Feat feat)
    {
        var cell = _map.GetPlayerCell();
        int range = feat == Feat.Barrel ? DataBook.Int("field.barrelRange", 3) : 1; // Дальность бочки
        for (int step = 0; step < range; step++)
        {
            cell = Next(cell, direction);
            if (!cell || cell.IsBlocked || cell.HasCrate || cell.HasAlly)
            {
                return null;
            }
            if (cell.EntityInside is Enemy enemy && enemy.IsAlife)
            {
                // A failed push must not charge the hero or deal damage through an obstacle.
                if (feat == Feat.Push && (enemy is DungeonBoss or ChainHound || !CanPush(Next(cell, direction))))
                {
                    return null;
                }
                return cell;
            }
        }
        return null;
    }

    private static bool CanPush(MapCell cell) => cell && !cell.IsBlocked && !cell.HasAlly && !cell.Pickup &&
        !cell.DroppedShield && (!cell.EntityInside || !cell.EntityInside.IsAlife);

    internal bool Click(MapCell cell)
    {
        if (_acting)
        {
            return true;
        }
        if (Selected is Feat feat)
        {
            if (_player.CanUseItem && !_player.Build.Skills.BonusStep &&
                _map.Presenter.GreenCells.Contains(cell))
            {
                for (var direction = HexDirection.Up; direction <= HexDirection.RightDown; direction++)
                {
                    if (cell == Target(direction, feat) && _player.Build.Skills.Spend(feat))
                    {
                        AttackAsync(cell, feat, direction).Forget();
                        return true;
                    }
                }
            }
            CancelAim(_map);
            _player.RedrawMayBeMove();
            return true;
        }
        if (cell != _forge && cell != _chain)
        {
            return false;
        }
        if (_player.Build.Skills.BonusStep)
        {
            return true;
        }
        if (Allies.Distance(cell, _map.GetPlayerCell()) > 1)
        {
            PickupEffect.Label(cell, cell == _forge ? FieldArt.Forge : FieldArt.Chain,
                DataBook.Text("Field.Near", "Подойди ближе"));
        }
        else if (cell == _forge)
        {
            if (_exchanged)
            {
                PickupEffect.Label(cell, FieldArt.Forge, DataBook.Text("Field.Used", "Обмен завершён"));
            }
            else
            {
                ExchangeAsync().Forget();
            }
        }
        else if (_player.CanUseItem)
        {
            CutAsync().Forget();
        }
        return true;
    }

    private void StartAction()
    {
        _acting = true;
        Selected = null;
        _map.Presenter.ClearPlayerMove();
        _player.BeginFieldAction();
    }

    private void FinishAction()
    {
        _acting = false;
        if (_map && _map.Events == this && _player && _player.XP > 0)
        {
            _player.CompleteFieldAction();
        }
    }

    private async UniTask AttackAsync(MapCell cell, Feat feat, HexDirection direction)
    {
        StartAction();
        var skills = _player.Build.Skills;
        var enemy = (Enemy)cell.EntityInside;
        int damage = skills.Power(feat);
        if (feat == Feat.Barrel)
        {
            var barrel = FieldArt.Place(_map.GetPlayerCell(), FieldArt.Barrel, .7f, 90);
            barrel.transform.DORotate(new Vector3(0, 0, -330), .3f, RotateMode.FastBeyond360)
                .SetLink(barrel.gameObject);
            await barrel.transform.DOMove(cell.transform.position, .3f).SetEase(Ease.Linear)
                .SetLink(barrel.gameObject).AsyncWaitForCompletion();
            if (!barrel)
            {
                return;
            }
            PickupEffect.Scatter(cell, barrel);
            Object.Destroy(barrel.gameObject);
        }
        else
        {
            if (damage < 0)
            {
                damage = Mathf.Max(1, _player.XP / 2);
            }
            int distance = skills.Rank(feat) >= 3 ? 2 : 1;
            for (int i = 0; i < distance; i++)
            {
                var next = Next(cell, direction);
                if (!CanPush(next))
                {
                    break;
                }
                // Forced movement can push an enemy onto intact ice. Voluntary movement cannot.
                _map.Presenter.ReserveMove(cell, next, enemy.gameObject);
                await enemy.MovePlayerAsync(next);
                if (!enemy || !next)
                {
                    return;
                }
                _map.Presenter.FinishMove(next, enemy.gameObject);
                cell = next;
            }
            if (enemy is Brute brute)
            {
                brute.CancelIfOutOfReach(_map.Model.PlayerPosition);
            }
        }

        BootStrap.MusicManager.PlaySound("Break");
        if (enemy && enemy.IsAlife)
        {
            if (damage > 0)
            {
                await BattleSkills.Damage(enemy, damage, feat);
            }
            else
            {
                PickupEffect.Label(cell, FieldArt.Push, Feats.Name(feat));
            }
        }
        FinishAction();
    }

    private async UniTask CutAsync()
    {
        StartAction();
        Object.Destroy(_chainView.gameObject);
        var target = _danger[0].transform.position;
        _lamp.transform.DOKill();
        _lamp.transform.position = target + Vector3.up * 1.3f;
        SagaArt.Fit(_lamp, FieldArt.Chandelier, 1.1f, 1.1f, 90);
        await _lamp.transform.DOMove(target, .27f).SetEase(Ease.InQuad)
            .SetLink(_lamp.gameObject).AsyncWaitForCompletion();
        if (!_lamp)
        {
            return;
        }
        FreeChain();
        Object.Destroy(_lamp.gameObject);
        BootStrap.MusicManager.PlaySound("Break");
        int damage = DataBook.Int("field.lampDamage", 2); // Урон от люстры
        // Determine the hero's loss before a final kill can start the exit sequence.
        _danger.Sort((a, b) => (b.EntityInside is Player).CompareTo(a.EntityInside is Player));
        foreach (var cell in _danger)
        {
            if (!cell)
            {
                return;
            }
            Restore(cell);
            await ImpactAsync(cell, FieldArt.Chandelier, damage);
        }
        FinishAction();
    }

    private async UniTask ExchangeAsync()
    {
        _acting = true;
        _map.Presenter.ReadingStory = true;
        var spend = await RuneChoice.ExchangeAsync(_player);
        if (!_player || !_map || _map.Events != this)
        {
            return;
        }
        _map.Presenter.ReadingStory = false;
        _acting = false;
        if (spend.HasValue && _player.Build.ExchangeRune(spend.Value))
        {
            _exchanged = true;
            _player.RefreshStatus();
            BootStrap.MusicManager.PlaySound("Pickup");
            PickupEffect.Label(_forge, HubArt.Rune(spend == FloorObject.Power ? 2 : 1),
                DataBook.Text("Field.Forged", "Руна готова"));
        }
    }
}
