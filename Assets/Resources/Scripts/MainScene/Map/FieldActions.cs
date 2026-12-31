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
            feat is not (Feat.Push or Feat.Thor))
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
        if (feat == Feat.Thor)
        {
            foreach (var cell in _map.Model.NumberDictMapCells.Values)
            {
                if (ThunderTarget(cell)) _map.Presenter.RecolorToGreenCell(cell);
            }
            if (_map.Presenter.GreenCells.Count > 0)
            {
                PickupEffect.Label(_map.GetPlayerCell(), Feats.Icon(feat),
                    DataBook.Text("Temple.ThorAim", "Выберите врага для удара молнией"), _map);
            }
        }
        else
        {
            for (var direction = HexDirection.Up; direction <= HexDirection.RightDown; direction++)
            {
                MapCell cell = Target(direction);
                if (cell) _map.Presenter.RecolorToGreenCell(cell);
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

    private static bool ThunderTarget(MapCell cell) =>
        cell && cell.EntityInside is Enemy enemy && enemy.IsAlife && enemy is not DungeonBoss;

    private MapCell Target(HexDirection direction)
    {
        var cell = Next(_map.GetPlayerCell(), direction);
        if (!cell || cell.IsBlocked || cell.HasCrate || cell.HasAlly ||
            cell.EntityInside is not Enemy enemy || !enemy.IsAlife ||
            enemy is DungeonBoss or ChainHound || !CanPush(Next(cell, direction)))
        {
            return null;
        }
        return cell;
    }

    private static bool CanPush(MapCell cell) => cell && (cell.IsAbyss || !cell.IsBlocked) && !cell.HasAlly && !cell.Pickup &&
        !cell.DroppedShield && (!cell.EntityInside || !cell.EntityInside.IsAlife);

    internal MapCell Chain => _chain;

    internal bool CanStrikeFixture(MapCell cell) =>
        CanStrikeBarrel(cell) || (cell && cell == _chain && !_player.Build.Skills.BonusStep &&
            _player.ModeNow is PlayerAttackMode or PlayerVikingRangeAttackMode or PlayeArcherRangeAttackMode);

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
                if (feat == Feat.Thor && ThunderTarget(cell) && _player.Build.Skills.Spend(feat))
                {
                    Selected = null;
                    _player.ThunderAsync((Enemy)cell.EntityInside).Forget();
                    return true;
                }
                for (var direction = HexDirection.Up; feat == Feat.Push && direction <= HexDirection.RightDown; direction++)
                {
                    if (cell == Target(direction) && _player.Build.Skills.Spend(feat))
                    {
                        PushAsync(cell, direction).Forget();
                        return true;
                    }
                }
            }
            CancelAim(_map);
            _player.RedrawMayBeMove();
            return true;
        }
        if (InspectBarrel(cell))
        {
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
        if (cell == _chain)
        {
            if (CanStrikeFixture(cell) && !_map.Presenter.SeeEnemysMove && _map.Presenter.GreenCells.Contains(cell))
            {
                return false;
            }
            PickupEffect.Label(cell, FieldArt.Chain,
                DataBook.Format("Field.StrikeChain", $"Удар или бросок\nУрон люстры — {LampDamage(Campaign.CurrentFloor)}"), _map);
        }
        else if (Allies.Distance(cell, _map.GetPlayerCell()) > 1)
        {
            PickupEffect.Label(cell, FieldArt.Forge, DataBook.Text("Field.Near", "Подойди ближе"));
        }
        else if (_exchanged)
        {
            PickupEffect.Label(cell, FieldArt.Forge, DataBook.Text("Field.Used", "Обмен завершён"));
        }
        else
        {
            ExchangeAsync().Forget();
        }
        return true;
    }

    private async UniTask PushAsync(MapCell cell, HexDirection direction)
    {
        _acting = true;
        Selected = null;
        _player.BeginFreeSkill();
        try
        {
            await PushTargetAsync(cell, direction);
        }
        finally
        {
            _acting = false;
            if (_map && _map.Events == this && _player && _player.XP > 0)
            {
                _player.FinishFreeSkill();
            }
        }
    }

    private async UniTask PushTargetAsync(MapCell cell, HexDirection direction)
    {
        const Feat feat = Feat.Push;
        var skills = _player.Build.Skills;
        var enemy = (Enemy)cell.EntityInside;
        int damage = skills.Power(feat);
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
            if (next.IsAbyss)
            {
                _map.Events?.Leaving(cell);
                await FallAsync(enemy, next);
                if (enemy && enemy.IsAlife)
                {
                    enemy.Fall();
                }
                return;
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
    }

    internal static async UniTask PushHeroAsync(Brute brute, Player hero)
    {
        var map = hero.Map;
        var cell = hero.ThisMapSell;
        BootStrap.MusicManager.PlaySound("Punch");
        for (var dir = HexDirection.Up; dir <= HexDirection.RightDown; dir++)
        {
            if (BattleSkills.Next(map, brute.ThisMapSell, dir) != cell)
            {
                continue;
            }
            var next = BattleSkills.Next(map, cell, dir);
            if (!CanPush(next))
            {
                return;
            }
            if (next.IsAbyss)
            {
                await FallAsync(hero, next);
                if (hero && hero.IsAlife)
                {
                    await hero.FallAsync();
                }
                return;
            }
            if (!next.Hollow)
            {
                return;
            }
            map.Presenter.ReserveMove(cell, next, hero.gameObject);
            await hero.MovePlayerAsync(next);
            if (hero && next)
            {
                map.Presenter.FinishMove(next, hero.gameObject);
                map.Presenter.ChangePlayerPos((next.X, next.Y));
            }
            return;
        }
    }

    private static async UniTask FallAsync(BaseEntity actor, MapCell pit)
    {
        // Бездна не становится занятой. При спасении герой остаётся на последней надёжной клетке.
        var body = actor.transform;
        var position = body.position;
        var scale = body.localScale;
        BootStrap.MusicManager.PlaySound("Break");
        await DOTween.Sequence().SetLink(actor.gameObject)
            .Append(body.DOMove(pit.transform.position, .2f).SetEase(Ease.OutQuad))
            .Insert(.1f, body.DOScale(Vector3.zero, .22f).SetEase(Ease.InQuad))
            .AsyncWaitForCompletion();
        if (body)
        {
            body.position = position;
            body.localScale = scale;
        }
    }

    internal Enemy LampTarget { get; private set; }

    internal static int LampDamage(int floor)
    {
        int baseDamage = DataBook.Int("field.lampDamage", 2);
        int percent = Mathf.Clamp(DataBook.Int("field.lampHpPercent", 67), 0, 100);
        int health = Mathf.Max(0, Campaign.HealthBonusAt(floor));
        // Keep the trap at its late campaign strength during the grace period after the last boss.
        if (floor > Campaign.Last)
        {
            health = Mathf.Max(health, Campaign.HealthBonusAt(Campaign.Last - 1));
        }
        return baseDamage + (int)((long)health * percent / 100);
    }

    // Player.ActionFromMode already owns the turn for melee, thrown and ranged hits.
    internal async UniTask CutAsync()
    {
        if (!_chain || !_lamp || _map.Events != this)
        {
            return;
        }
        Object.Destroy(_chainView.gameObject);
        var target = _danger[0].transform.position;
        _lamp.transform.DOKill();
        _lamp.transform.position = target + Vector3.up * 1.3f;
        SagaArt.Fit(_lamp, FieldArt.Chandelier, 1.1f, 1.1f, 90);
        await _lamp.transform.DOMove(target, .27f).SetEase(Ease.InQuad)
            .SetLink(_lamp.gameObject).AsyncWaitForCompletion();
        if (!_lamp || !_map || _map.Events != this)
        {
            return;
        }
        FreeChain();
        Object.Destroy(_lamp.gameObject);
        BootStrap.MusicManager.PlaySound("Break");
        int damage = LampDamage(Campaign.CurrentFloor);
        // Determine the hero's loss before a final kill can start the exit sequence.
        _danger.Sort((a, b) => (b.EntityInside is Player).CompareTo(a.EntityInside is Player));
        foreach (var cell in _danger)
        {
            if (!cell)
            {
                return;
            }
            Restore(cell);
            LampTarget = cell.EntityInside as Enemy;
            try
            {
                await ImpactAsync(cell, FieldArt.Chandelier, damage);
            }
            finally
            {
                LampTarget = null;
            }
        }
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
            RunCheckpoint.DeferSave();
            _player.RefreshStatus();
            BootStrap.MusicManager.PlaySound("Pickup");
            PickupEffect.Label(_forge, HubArt.Rune(spend == FloorObject.Power ? 2 : 1),
                DataBook.Text("Field.Forged", "Руна готова"));
        }
    }
}
