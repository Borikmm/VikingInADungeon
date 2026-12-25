using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

internal sealed partial class FieldEvents
{
    private readonly Dictionary<MapCell, SpriteRenderer> _barrels = new();

    internal bool IsBarrel(MapCell cell) => cell && _barrels.ContainsKey(cell);

    private void PlaceBarrel(MapCell cell)
    {
        if (!cell)
        {
            return;
        }
        cell.Fixture = true;
        _map.Model.WisdomCells.Remove((cell.X, cell.Y));
        var view = FieldArt.Place(cell, FieldArt.Barrel, .79f, 4);
        view.name = "FieldBarrel";
        _barrels.Add(cell, view);
    }

    private void AddBarrels(FieldLayout layout, int floor, bool force)
    {
        if (!force && !BarrelUnlocked)
        {
            return;
        }
        int chance = DataBook.Int("field.barrelChance", 50);
        if (!force && floor != DataBook.Int("ach.FieldBarrel.floor", 7) && Random.Range(0, 100) >= chance)
        {
            return;
        }
        var first = layout.Take(true, true);
        PlaceBarrel(first);
        if (first && (force || Random.Range(0, 100) < chance))
        {
            PlaceBarrel(layout.Take(true, true, first));
        }
    }

    internal bool CanStrikeBarrel(MapCell cell) =>
        IsBarrel(cell) && _player.ModeNow is PlayerAttackMode && _player.Build.Skills.Ready(Feat.Barrel) &&
        !_player.Build.Skills.BonusStep && Allies.Distance(cell, _map.GetPlayerCell()) == 1;

    private bool InspectBarrel(MapCell cell)
    {
        if (!IsBarrel(cell))
        {
            return false;
        }
        if (CanStrikeBarrel(cell) && !_map.Presenter.SeeEnemysMove && _map.Presenter.GreenCells.Contains(cell))
        {
            return false;
        }

        string message = _player.Build.Skills.Rank(Feat.Barrel) == 0 ?
            DataBook.Text("tasks17.noBarrel", "Нужен талант «Бочка»") :
            !_player.Build.Skills.Ready(Feat.Barrel) ? DataBook.Text("tasks17.emptyBarrel", "На этом этаже удары закончились") :
            Allies.Distance(cell, _map.GetPlayerCell()) > 1 ? DataBook.Text("Field.Near", "Подойди ближе") :
            DataBook.Text("tasks17.hitBarrel", "Выбери удар");
        PickupEffect.Label(cell, FieldArt.Barrel, message);
        return true;
    }

    internal async UniTask StrikeBarrelAsync(MapCell origin)
    {
        if (!CanStrikeBarrel(origin) || !_player.Build.Skills.Spend(Feat.Barrel))
        {
            return;
        }
        var direction = HexDirection.Up;
        while (direction < HexDirection.RightDown && Next(_map.GetPlayerCell(), direction) != origin)
        {
            direction++;
        }
        _map.Presenter.ClearPlayerMove();
        var end = origin;
        int range = DataBook.Int("field.barrelRange", 3);
        Enemy victim = null;
        for (int step = 0; step < range; step++)
        {
            var next = Next(end, direction);
            if (!next || next.IsBlocked || next.HasCrate || next.HasAlly)
            {
                break;
            }
            end = next;
            if (end.EntityInside is Enemy foe && foe.IsAlife)
            {
                victim = foe;
                break;
            }
        }

        var view = _barrels[origin];
        var roll = System.Threading.Tasks.Task.CompletedTask;
        await _player.AttackAnimation(origin.transform, () =>
        {
            _barrels.Remove(origin);
            origin.Fixture = false;
            _map.Model.WisdomCells.Add((origin.X, origin.Y));
            float duration = .1f + .09f * Allies.Distance(origin, end);
            view.sortingOrder = 90;
            view.transform.DORotate(new Vector3(0, 0, -330), duration, RotateMode.FastBeyond360)
                .SetLink(view.gameObject);
            roll = view.transform.DOMove(end.transform.position, duration).SetEase(Ease.Linear)
                .SetLink(view.gameObject).AsyncWaitForCompletion();
        });
        await roll;
        if (!view || !_map || _map.Events != this)
        {
            return;
        }
        PickupEffect.Scatter(end, view);
        Object.Destroy(view.gameObject);
        BootStrap.MusicManager.PlaySound("Break");
        if (victim && victim.IsAlife)
        {
            await BattleSkills.Damage(victim, _player.Build.Skills.Power(Feat.Barrel), Feat.Barrel);
        }
    }
}
