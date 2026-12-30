using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

// Owned by one map floor. A replay, a new floor or a restart discards all targets.
internal sealed partial class FieldEvents
{
    private readonly Map _map;
    private readonly Player _player;
    private MapCell _ice;
    private MapCell _horn;
    private MapCell _forge;
    private MapCell _chain;
    private SpriteRenderer _iceView;
    private SpriteRenderer _hornView;
    private SpriteRenderer _chainView;
    private SpriteRenderer _lamp;
    private List<MapCell> _danger;
    private int _hornResponses;
    internal bool AttacksBlocked => _hornResponses > 0;
    private bool _steppedOnPickup;
    private bool _exchanged;
    private bool _acting;

    private FieldEvents(Map map)
    {
        _map = map;
        _player = map.Model.Player;
    }

    private static bool Open(string id) =>
        AchievementsManager.Instance && AchievementsManager.Instance.CheckAchievement(id);

    internal static bool BarrelUnlocked => Open("FieldBarrel");
    internal static bool ForgeUnlocked => Open("FieldForge");

    internal static void BerserkerSwing(int floor, int kills)
    {
        if (kills >= 2 && floor >= DataBook.Int("ach.FieldHorn.floor", 5))
        {
            AchievementsManager.Instance.AddProgress("FieldHorn", 1);
        }
        if (kills >= 1 && floor >= DataBook.Int("ach.FieldForge.floor", 16))
        {
            AchievementsManager.Instance.AddProgress("FieldForge", 1);
        }
    }

    internal static bool PairedFloor(int floor)
    {
        int first = DataBook.Int("field.pairStart", 11); // Первый этаж с парными рунами
        int gap = DataBook.Int("field.pairEvery", 10); // Интервал между парами рун
        return gap > 0 && floor >= first && (floor - first) % gap == 0;
    }

    internal static void Enter(Map map, int floor, bool isBoss, bool forge)
    {
        var field = map.Events = new FieldEvents(map);
        if (isBoss || field._player.IsTutor)
        {
            return;
        }
        var progress = AchievementsManager.Instance;
        int ice = DataBook.Int("ach.FieldIce.floor", 12);
        int lamp = DataBook.Int("ach.FieldChandelier.floor", 18);
        if (floor >= DataBook.Int("ach.FieldBarrel.floor", 7))
        {
            progress.AddProgress("FieldBarrel", 1);
        }
        if (floor >= ice)
        {
            progress.AddProgress("FieldIce", 1);
        }
        if (floor >= lamp)
        {
            progress.AddProgress("FieldChandelier", 1);
        }

        bool force = Allies.ForceField;
        bool pair = force || PairedFloor(floor) && progress.CheckReward("Loot");
        bool encounters = force || !forge && !Allies.ExitLocked;
        if (!forge && !pair && !encounters && !BarrelUnlocked)
        {
            return;
        }
        var layout = new FieldLayout(map);
        if (forge)
        {
            field.AddForge(layout);
        }
        if (pair)
        {
            layout.Pair();
        }
        if (encounters)
        {
            field.Populate(layout, floor, ice, lamp, force);
        }
        field.AddBarrels(layout, floor, force);
    }

    private void Populate(FieldLayout layout, int floor, int ice, int lamp, bool force)
    {
        // One obstacle event at most. A first encounter is guaranteed on the unlocking floor.
        var roll = Random.Range(0, 100);
        bool Pick(int chance)
        {
            roll -= Mathf.Clamp(chance, 0, 100);
            return roll < 0;
        }
        if (force || (floor >= ice && floor != lamp && Open("FieldIce") &&
            (floor == ice || Pick(DataBook.Int("field.iceChance", 15))))) // Шанс появления тонкого льда, %
        {
            PlaceIce(layout.Take(true, interior: true));
            if (!force)
            {
                return;
            }
        }
        if (force || (floor >= lamp && Open("FieldChandelier") &&
            (floor == lamp || Pick(DataBook.Int("field.lampChance", 15))))) // Шанс появления люстры, %
        {
            AddLamp(layout);
            if (!force)
            {
                return;
            }
        }
        if (force || floor >= DataBook.Int("ach.FieldHorn.floor", 5) && Open("FieldHorn") &&
            Pick(DataBook.Int("field.hornChance", 15))) // Шанс появления рога, %
        {
            PlaceHorn(layout.Take(false, interior: true));
        }
    }

    private void PlaceHorn(MapCell cell)
    {
        if (cell)
        {
            _horn = cell;
            _hornView = FieldArt.Place(_horn, FieldArt.Horn, .84f, 2);
            _hornView.transform.DOLocalRotate(new Vector3(0, 0, -12), .64f)
                .SetLoops(-1, LoopType.Yoyo).SetLink(_hornView.gameObject);
        }
    }

    private void AddForge(FieldLayout layout) => PlaceForge(layout.Take(true, true));

    private void PlaceForge(MapCell cell)
    {
        _forge = cell;
        if (_forge)
        {
            FieldArt.Place(_forge, FieldArt.Forge, 1.05f);
        }
    }

    private void AddLamp(FieldLayout layout)
    {
        _chain = layout.Take(true, true, interior: true);
        if (!_chain)
        {
            return;
        }
        _danger = layout.Danger(_chain, Random.Range(1, 7));
        if (_danger.Count == 0)
        {
            FreeChain();
            return;
        }
        ShowLamp();
    }

    private void ShowLamp()
    {
        foreach (var cell in _danger)
        {
            _map.Presenter.RecolorToAnyColorCell(cell, Color.red);
        }
        _chainView = FieldArt.Place(_chain, FieldArt.Chain, .75f);
        _lamp = FieldArt.Place(_chain, FieldArt.Chandelier, .59f, 4);
        _lamp.transform.position += new Vector3(.21f, .11f);
        _lamp.transform.DOLocalRotate(new Vector3(0, 0, 9), .5f)
            .SetLoops(-1, LoopType.Yoyo).SetLink(_lamp.gameObject);
    }

    private void FreeChain()
    {
        _chain.Fixture = false;
        if (_chain.Hollow)
        {
            _map.Model.WisdomCells.Add((_chain.X, _chain.Y));
        }
        _chain = null;
    }

    private SpriteRenderer _icePulse;

    private void PlaceIce(MapCell cell)
    {
        if (!cell)
        {
            return;
        }
        _ice = cell;
        cell.AvoidIce = true;
        _iceView = FieldArt.Place(cell, FieldArt.Ice, .7f, 1);
        _iceView.transform.DOScale(_iceView.transform.localScale * .91f, .8f)
            .SetLoops(-1, LoopType.Yoyo).SetLink(_iceView.gameObject);
    }

    internal void Entered(MapCell cell)
    {
        if (cell != _ice || !cell.AvoidIce || _icePulse)
        {
            return;
        }
        // The hero covers the slab. The entire hex flashes while it bears weight.
        _icePulse = cell.PulseTile("Ice warning", new Color(1f, 1f, 1f, .54f), .22f, CellMarker.Ice);
        _iceView.transform.DOKill();
        _iceView.transform.DOScale(_iceView.transform.localScale * 1.36f, .22f)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(_iceView.gameObject);
    }

    internal void Leaving(MapCell from)
    {
        // Called only on a real move, never merely by standing or dying on the ice.
        if (from != _ice || !from.AvoidIce)
        {
            return;
        }
        from.AvoidIce = false;
        if (_icePulse)
        {
            Object.Destroy(_icePulse.gameObject);
        }
        _iceView.transform.DOKill();
        _iceView.transform.DOLocalRotate(new Vector3(0, 0, 12), .065f)
            .SetLoops(-1, LoopType.Yoyo).SetLink(_iceView.gameObject);
        _iceView.color = new Color(1f, .38f, .36f);
        _map.Presenter.RecolorToAnyColorCell(from, Color.red);
    }

    internal static UniTask RespondAsync(Map map, BaseEntity actor)
    {
        if (actor is Enemy { Stunned: true } stunned)
        {
            stunned.SkipStunnedTurn();
            return UniTask.CompletedTask;
        }
        map.Deep?.Acting(actor);
        if (map.Events?.AttacksBlocked != true || actor is not Enemy enemy)
        {
            return Allies.RespondAsync(map, actor);
        }
        // Bypass attacks on allies too. Ranged enemies still seek a firing position,
        // but StopShot prevents the attack without using up a separate disarm.
        if (!enemy.IsAlife || enemy.Rooted)
        {
            return UniTask.CompletedTask;
        }
        if (enemy is Archer or Mag)
        {
            return enemy.Action();
        }
        var hero = map.GetPlayerCell();
        if (enemy is Warrior warrior && Allies.Distance(enemy.ThisMapSell, hero) > 1)
        {
            return warrior.MoveEnemyTowardsPlayer(hero);
        }
        return UniTask.CompletedTask;
    }

    internal static async UniTask AfterTurnAsync(Map map)
    {
        var field = map.Events;
        if (field == null)
        {
            return;
        }
        if (field.AttacksBlocked)
        {
            field._hornResponses--;
        }
        var ice = field._ice;
        if (!ice || ice.AvoidIce)
        {
            return;
        }
        field._ice = null;
        PickupEffect.Scatter(ice, field._iceView);
        Object.Destroy(field._iceView.gameObject);
        BootStrap.MusicManager.PlaySound("Break");
        Restore(ice);
        int damage = DataBook.Int("field.iceDamage", 2); // Урон от расколовшегося льда
        await ImpactAsync(ice, FieldArt.Ice, damage);
    }

    private static void Restore(MapCell cell)
    {
        cell.ColorNow = cell.DefaultColor;
        cell.SetStartColor();
    }

    private static async UniTask ImpactAsync(MapCell cell, Sprite icon, int damage)
    {
        var target = cell.HasAlly ? cell.Helper : cell.EntityInside;
        if (!target || !target.IsAlife)
        {
            return;
        }
        PickupEffect.Label(cell, icon, DataBook.Format("Field.Impact", $"Урон {damage}"));
        if (target is AllyUnit helper)
        {
            await helper.TakeHitAsync(damage);
        }
        else if (target is Player hero)
        {
            await hero.TakeHazardAsync(damage);
        }
        else
        {
            await target.GetDamage(damage);
        }
    }

    internal void SteppedOnPickup() => _steppedOnPickup = true;

    internal static async UniTask AfterStepAsync(Player player)
    {
        var field = player.Map.Events;
        if (field == null)
        {
            return;
        }
        var hero = player.Map.GetPlayerCell();
        if (hero == field._horn)
        {
            field._hornResponses = 2;
            field._horn = null;
            Object.Destroy(field._hornView.gameObject);
            PickupEffect.Label(hero, FieldArt.Horn, DataBook.Text("Field.Horn", "Два ответа без атак!"));
            BootStrap.MusicManager.PlaySound("Pickup");
        }
        bool stepped = field._steppedOnPickup;
        field._steppedOnPickup = false;
        var skills = player.Build.Skills;
        if (!skills.Ready(Feat.Gather)) return;

        int range = skills.Power(Feat.Gather);
        var nearby = player.Map.Model.NumberDictMapCells.Values
            .Where(cell => cell != hero && cell.Pickup && BattleSkills.Distance(hero, cell) <= range)
            .OrderBy(cell => cell.Number).Select(cell => cell.Pickup).ToList();
        bool gathered = false;
        // Only runes lying on the ground before this step participate in the ordinary choice.
        if (!stepped)
        {
            var choices = nearby.Where(item => item.Available).ToList();
            if (choices.Count > 0)
            {
                var rune = choices.Count > 1 || choices[0].Linked
                    ? await RuneChoice.GatherAsync(player, choices) : choices[0];
                if (!player || !player.Map || player.Map.Events != field) return;
                gathered = rune && rune.Collect(true);
            }
        }
        if (skills.Rank(Feat.Gather) >= 3)
        {
            foreach (var item in nearby)
            {
                if (!item || item.Kind != FloorObject.Crate) continue;
                item.BreakCrate();
                if (item.Kind == FloorObject.Crate) continue;
                gathered = true;
                if (item.Available) item.Collect(true);
            }
        }
        if (gathered)
        {
            skills.Spend(Feat.Gather);
            SkillFX.Signal(player, Feat.Gather);
        }
    }

    internal static bool Hook(Player player, MapCell axe)
    {
        if (!axe || !player.Build.Skills.Ready(Feat.Hook))
        {
            return false;
        }
        if (axe.Pickup && axe.Pickup.Collect(true))
        {
            return true;
        }
        return player.Map.Presenter.GetNeighbors(axe).Any(cell => cell.Pickup && cell.Pickup.Collect(true));
    }
}
