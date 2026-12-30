using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// Store cell numbers rather than Unity object references. Numbers are assigned by the fixed hex grid.
[Serializable]
internal sealed class FloorSnapshot
{
    [Serializable]
    internal struct Pickup
    {
        public int Cell, Partner;
        public FloorObject Kind;
    }

    public int Floor, Exit;
    public PlayerSnapshot Hero;
    public bool Cleared, HeartChecked, Choosing, HealUsed, WoundedAtRoll;
    public Random.State Roll;
    public string[] Rejected;
    public Allies.Party Party;
    public FieldSnapshot Field;
    public DeepSnapshot Deep;
    public DungeonDecor.Detail[] Decor;
    // Bits 0..3 are intact glaciers. A fifth bit distinguishes a clear arena from a pre-YG-31 save.
    public int GlacierMask;
    public List<int> Rocks = new(), Pits = new();
    public List<Pickup> Pickups = new();
    public List<EnemySnapshot> Enemies = new();

    internal void Capture(Map map)
    {
        var (x, y) = map.Model.StairPosition;
        Exit = map.GetCellWithXY(x, y).Number;
        Hero = map.Model.Player.CaptureTurn();
        Party = Allies.Capture(map);
        Field = map.Events?.Capture();
        Deep = map.Deep?.Capture();
        Decor = map.GetComponentsInChildren<DungeonDecor>().Select(detail => detail.Capture()).ToArray();
        if (Floor == 50) GlacierMask = Glaciers.Capture(map);
        foreach (var actor in map.entitiesOnMap)
        {
            if (actor is Enemy enemy && enemy && enemy.IsAlife)
            {
                Enemies.Add(EnemySnapshot.Capture(enemy));
            }
        }
        foreach (var cell in map.Model.NumberDictMapCells.Values)
        {
            if (cell.IsAbyss) Pits.Add(cell.Number);
            if (cell.IsRock) Rocks.Add(cell.Number);
            if (cell.DroppedShield) (Hero.DroppedShields ??= new List<int>()).Add(cell.Number);
            if (cell.Pickup)
            {
                var other = cell.Pickup.PartnerCell;
                Pickups.Add(new Pickup
                {
                    Cell = cell.Number,
                    Kind = cell.Pickup.Kind,
                    Partner = other && cell.Number < other.Number ? other.Number : 0
                });
            }
        }
    }

    internal Player Populate(Map map)
    {
        MapCell Cell(int number) => map.GetCellWithNumber(number);
        void Block(MapCell cell, bool rock)
        {
            map.Model.WisdomCells.Remove((cell.X, cell.Y));
            if (rock) cell.MakeRock();
            else cell.MakeAbyss();
        }

        MSManager.MapHollow = Cleared;
        map.Model.StairPosition = (Cell(Exit).X, Cell(Exit).Y);
        var start = Cell(Hero.Cell);
        var player = map.SpawnPlayer(start.X, start.Y, BootStrap.GameInfoManager.PlayerClassNow);
        foreach (int number in Pits) Block(Cell(number), false);
        foreach (int number in Rocks) Block(Cell(number), true);
        var rescue = Party.Visitor.Cell > 0 ? Cell(Party.Visitor.Cell) : null;
        foreach (var enemy in Enemies) enemy.Spawn(map, rescue);
        Allies.Resume(map, Party);

        // A dropped axe, a rune and an actor can legally share a tile.
        foreach (var item in Pickups)
        {
            var cell = Cell(item.Cell);
            var pickup = new GameObject("Floor pickup").AddComponent<FloorPickup>();
            cell.SetObjectInside(pickup.gameObject);
            map.Model.WisdomCells.Remove((cell.X, cell.Y));
            pickup.Init(cell, player, item.Kind);
        }
        foreach (var item in Pickups)
        {
            if (item.Partner > 0) Cell(item.Cell).Pickup.Link(Cell(item.Partner).Pickup, true);
        }
        if (!DungeonDecor.SetArena(map, Floor)) DungeonDecor.Resume(map, Decor);
        if (Floor == 50) Glaciers.Place(map, GlacierMask, Hero);
        FieldEvents.RestoreFloor(map, Field);
        if (Cleared) ((SimpleMapPresenter)map.Presenter).CheckEnemys();
        return player;
    }
}

internal sealed class RunCheckpoint : MonoBehaviour, IEventReceiver<CanAction>
{
    private static RunCheckpoint _active;
    private Map _map;
    private FloorSnapshot _saved;
    private bool _dirty = true;
    private int _created;
    private static CampaignRecord Record => BootStrap.GameInfoManager.Pack.Journey;

    internal FloorSnapshot Open(Map map)
    {
        _map = map;
        _created = Time.frameCount;
        _active = this;
        BootStrap.EventBus.Register(this);
        if (!Record.InProgress) return null;
        try
        {
            _saved = JsonUtility.FromJson<FloorSnapshot>(Record.Checkpoint);
            if (_saved?.Floor == Campaign.CurrentFloor && _saved.Hero?.MaxHealth > 0 &&
                map.GetCellWithNumber(_saved.Hero.Cell) && map.GetCellWithNumber(_saved.Exit))
            {
                return _saved;
            }
        }
        catch (ArgumentException) { }
        Debug.LogWarning("Не удалось прочитать состояние поля. Восстанавливаем героя из записи вылазки.");
        Record.Checkpoint = null;
        return _saved = null;
    }

    internal void RestoreHero(Player hero, Descent passage)
    {
        hero.RestoreTurn(passage, _saved.Hero);
        DeepBattle.Enter(_map, _saved.Floor, _saved);
        _saved = null;
    }

    public void OnEvent(CanAction action) => _dirty = true;

    // During combat gold, inventory and the board must reach disk in the same transaction.
    // If the process stops in an animation, the previous completed turn is still playable.
    internal static bool DeferSave()
    {
        if (!_active) return false;
        _active._dirty = true;
        return true;
    }

    internal void Stop()
    {
        if (_active == this) _active = null;
    }

    internal void Flush(bool heartChecked, bool choosing, BaseRewardsManager rewards, bool force)
    {
        if (_active != this || _saved != null || _created == Time.frameCount || (!_dirty && !force)) return;
        var hero = _map.Model.Player;
        if (!hero || !hero.ThisMapSell || hero.IsTutor || !hero.ReadyForSave) return;
        var state = new FloorSnapshot
        {
            Floor = Campaign.CurrentFloor,
            Cleared = MSManager.MapHollow,
            HeartChecked = heartChecked,
            Choosing = choosing,
            Roll = choosing ? rewards.RollSeed : Random.state,
            Rejected = choosing ? rewards.Rejected : null,
            HealUsed = rewards.HealUsed,
            WoundedAtRoll = rewards.WoundedAtRoll
        };
        state.Capture(_map);
        Record.Passage = new Descent(hero, state.Floor);
        Record.Checkpoint = JsonUtility.ToJson(state);
        Expedition.WritePack();
        if (heartChecked && state.Floor > Campaign.Last) YandexGameBridge.PublishRecord();
        _dirty = false;
    }
}
