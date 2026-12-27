using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class Allies : MonoBehaviour
{
    private static Allies _current;
    private readonly List<Enemy> _rare = new();
    private Map _map;
    private AllyUnit _rescue;
    private AllyUnit _summon;
    private PartyHud _hud;
    private int _floor;
    private bool _forceRare;
    private bool _cleared;
    private bool _used;
    private bool _closed;
    private int _eventId;

    public static Sprite Gem => RareDrop.Gem;
    public static bool ExitLocked => _current && _current._rescue;
    internal static bool ForceField { get; private set; }
    internal static bool Forge { get; private set; }

    public static Sprite Portrait(int id)
    {
        var rect = id switch
        {
            0 => new Rect(0, 627, 631, 627),
            1 => new Rect(642, 626, 612, 625),
            2 => new Rect(8, 6, 551, 611),
            _ => new Rect(600, 4, 654, 546)
        };
        return SagaArt.Slice("Companions", id, rect, 1254, 1254);
    }

    public static void Enter(Map map, int floor, bool isBoss)
    {
        Forge = ForceField = false;
        if (_current)
        {
            _current.Close();
        }
        if ((!Campaign.Unlocked && !Campaign.BossReward) || !map || map.Model.Player.IsTutor)
        {
            return;
        }

        var party = map.gameObject.AddComponent<Allies>();
        _current = party;
        party._map = map;
        party._floor = floor;
        party._eventId = -1;
        int forced = DeveloperMode.TakeEncounter();
        if (forced >= 0)
        {
            party._forceRare = forced == 3;
            Forge = forced == 4;
            ForceField = forced == 5;
            if (forced < 3)
            {
                party.Encounter(forced);
            }
            return;
        }
        if (isBoss && floor is 50 or 100)
        {
            BootStrap.GameInfoManager.RecordSpecial(floor == 50 ? "frost" : "fire");
        }
        if (isBoss)
        {
            return;
        }
        var journey = BootStrap.GameInfoManager.Pack.Journey;
        int selected = FloorMeeting.Draw(journey, floor, FieldEvents.ForgeUnlocked);
        if (selected < 0)
        {
            return;
        }
        journey.Meetings[selected]++;
        Forge = selected == FloorMeeting.Forge;
        if (!Forge)
        {
            party.Encounter(selected);
        }
    }

    [System.Serializable]
    internal struct Member
    {
        public int Id, Cell, Health, Armour;

        internal Member(AllyUnit unit)
        {
            Id = unit.Id;
            Cell = unit.ThisMapSell.Number;
            Health = unit.XP;
            Armour = unit.Guard;
        }

        internal AllyUnit Resume(Map map, bool visitor)
        {
            if (Cell <= 0) return null;
            var unit = AllyUnit.Place(map, map.GetCellWithNumber(Cell), Id, visitor);
            unit.Resume(Health, Armour);
            return unit;
        }
    }

    [System.Serializable]
    internal struct Party
    {
        public bool Active, Used, Smithy, Forced;
        public int Event;
        public Member Visitor, Fighter;
    }

    internal static Party Capture(Map map)
    {
        var party = _current;
        if (!party || party._map != map) return default;
        return new Party
        {
            Active = true,
            Event = party._eventId,
            Smithy = Forge,
            Forced = ForceField,
            Used = party._used,
            Visitor = party._rescue ? new Member(party._rescue) : default,
            Fighter = party._summon && party._summon.IsAlife ? new Member(party._summon) : default
        };
    }

    internal static void Resume(Map map, Party saved)
    {
        if (_current) _current.Close();
        Forge = saved.Smithy;
        ForceField = saved.Forced;
        if (!saved.Active) return;

        var party = _current = map.gameObject.AddComponent<Allies>();
        party._map = map;
        party._floor = Campaign.CurrentFloor;
        party._eventId = saved.Event;
        party._used = saved.Used;
        party._rescue = saved.Visitor.Resume(map, true);
        party._summon = saved.Fighter.Resume(map, false);
        party._rare.AddRange(map.entitiesOnMap.OfType<Enemy>().Where(enemy => enemy.IsRare));
    }

    internal static void RollRare(Map map, Enemy enemy)
    {
        if (_current && _current._map == map && (Campaign.BossReward || _current._forceRare) &&
            _current._floor >= DataBook.Int("rare.first", 21) &&
            _current._rare.Count < DataBook.Int("rare.max", 2) &&
            (_current._forceRare || Random.Range(0, 100) < DataBook.Int("rare.chance", 7)))
        {
            enemy.MakeRare();
            BootStrap.GameInfoManager.RecordSpecial("rare." + enemy.Type);
            _current._rare.Add(enemy);
        }
    }

    internal static void CrownKeeper(Map map)
    {
        var party = _current;
        if (!party || party._map != map || !Temple.HasKeeper(party._floor) || party._rare.Any(e => e.IsKeeper))
        {
            return;
        }
        // Crown an existing rare first. Otherwise promote one regular fighter without adding a spawn.
        var candidates = party._rare.Count > 0 ? party._rare : map.entitiesOnMap.OfType<Enemy>()
            .Where(enemy => enemy is not (ChainHound or HostileRoger or DungeonBoss)).ToList();
        if (candidates.Count == 0)
        {
            return;
        }
        var keeper = candidates[Random.Range(0, candidates.Count)];
        if (!keeper.IsRare)
        {
            party._rare.Add(keeper);
            BootStrap.GameInfoManager.RecordSpecial("rare." + keeper.Type);
        }
        keeper.Crown();
    }

    private void Start()
    {
        _hud = new PartyHud(_map.Model.Player, _eventId, _rare, Call);
    }

    private void Update()
    {
        if (_closed || !_map.Model.Player || _map.Model.Player.XP <= 0)
        {
            return;
        }
        if (MSManager.MapHollow && !_cleared)
        {
            _cleared = true;
            if (_summon)
            {
                _summon.Retire();
            }
            if (_rescue)
            {
                _rescue.MarkReady();
                _hud.Approach(_rescue.Id);
            }
        }
        if (!CanAct())
        {
            return;
        }
        if (_cleared && _rescue && Distance(_map.GetPlayerCell(), _rescue.ThisMapSell) <= 1)
        {
            _map.Presenter.ReadingStory = true;
            BootStrap.EventBus.Raise(new CanNotAction());
            _hud.Talk(_rescue.Id, Recruit);
        }
        _hud.Refresh(_floor, _summon, _used, _cleared);
    }

    private bool CanAct()
    {
        var hero = _map.Model.Player;
        return hero && hero.CanAction && !hero.IsBusy && hero.XP > 0 && Time.timeScale > 0 &&
            !_map.Presenter.ReadingStory && !AchievementsManager.Instance.IsRevealing;
    }

    private void Recruit()
    {
        Fellowship.Recruit(_rescue.Id);
        _rescue.Retire();
        _rescue = null;
        _map.Presenter.ReadingStory = false;
        ((SimpleMapPresenter)_map.Presenter).CheckEnemys();
        BootStrap.EventBus.Raise(new ChangePlayerMode(PlayerMods.Move));
        BootStrap.EventBus.Raise(new CanAction());
    }

    private void Call()
    {
        int id = Fellowship.Selected;
        if (_closed || !CanAct() || MSManager.MapHollow || _used || id < 0 ||
            !Fellowship.Recruited(id) || _floor < Fellowship.ReadyFloor)
        {
            return;
        }
        var hero = _map.GetPlayerCell();
        var choices = _map.Model.NumberDictMapCells.Values
            .Where(cell => cell.CanEnemyEnter && cell.Hollow && !_map.IsExit(cell) &&
                Distance(hero, cell) is 1 or 2)
            .OrderByDescending(cell => Distance(hero, cell))
            .ThenBy(cell => Random.value);
        var target = choices.FirstOrDefault();
        if (!target)
        {
            _hud.NoRoom();
            return;
        }
        _used = true;
        Fellowship.ReadyFloor = _floor + Mathf.Max(1, Fellowship.Cooldown(id));
        _summon = AllyUnit.Place(_map, target, id, false);
        RunCheckpoint.DeferSave();
        _map.Model.Player.RedrawMayBeMove();
        BootStrap.MusicManager.PlaySound("Pickup");
    }

    internal static async UniTask FightAsync(Map map)
    {
        var group = _current;
        if (!group || group._map != map)
        {
            return;
        }
        if (group._rescue && group._rescue.IsAlife)
        {
            await group._rescue.FightAsync();
        }
        if (group && group._summon && group._summon.IsAlife && !MSManager.MapHollow)
        {
            await group._summon.FightAsync();
        }
    }

    internal static UniTask RespondAsync(Map map, BaseEntity actor)
    {
        var group = _current;
        if (group && group._map == map && actor is Enemy enemy && enemy is not DungeonBoss &&
            enemy is not ChainHound && enemy is not Brute { IsCharging: true } &&
            !enemy.CanTargetHero(map.GetPlayerCell()))
        {
            if (InReach(enemy, group._rescue))
            {
                return group._rescue.TakeAttackAsync(enemy);
            }
            if (InReach(enemy, group._summon))
            {
                return group._summon.TakeAttackAsync(enemy);
            }
        }
        return ((IMainLoopAction)actor).Action();
    }

    private static bool InReach(Enemy enemy, AllyUnit unit) =>
        unit && unit.IsAlife && Distance(enemy.ThisMapSell, unit.ThisMapSell) == 1;

    internal static int Distance(MapCell from, MapCell to) =>
        FlatHexGrid.Distance((from.X, from.Y), (to.X, to.Y));

    internal bool Encounter(int id)
    {
        var centres = _map.Model.NumberDictMapCells.Values
            .Where(c => Free(c) && Distance(c, _map.GetPlayerCell()) >= 5)
            .OrderBy(_ => Random.value);
        foreach (var centre in centres)
        {
            var ring = _map.Presenter.GetNeighbors(centre).Where(Free).OrderBy(_ => Random.value).ToList();
            if (ring.Count < 4 || !Safe(centre, ring))
            {
                continue;
            }

            _eventId = id;
            if (id > 0)
            {
                BootStrap.GameInfoManager.RecordSpecial(id == 1 ? "hound" : "roger");
            }
            if (id == 2 && !Fellowship.HasBone)
            {
                var foe = new GameObject("Roger").AddComponent<HostileRoger>();
                foe.AssignRank(EnemyType.warrior, 2);
                _map.SpawnEnemyOnCell(foe, centre.X, centre.Y);
                return true;
            }

            _rescue = AllyUnit.Place(_map, centre, id, true);
            if (id == 0)
            {
                for (int i = 0; i < 4; i++)
                {
                    var type = Random.Range(0, 3) switch
                    {
                        1 => EnemyType.tank,
                        2 => EnemyType.killer,
                        _ => EnemyType.warrior
                    };
                    var enemy = _map.EntitysManager.CreateEnemy(type);
                    enemy.AssignRank(type, Random.Range(1, 4));
                    _map.SpawnEnemyOnCell(enemy, ring[i].X, ring[i].Y);
                }
            }
            else if (id == 1)
            {
                var hound = new GameObject("Chain Hound").AddComponent<ChainHound>();
                hound.Guard(centre);
                _map.SpawnEnemyOnCell(hound, ring[0].X, ring[0].Y);
            }
            return true;
        }
        return false;
    }

    private bool Free(MapCell cell) => cell.CanEnemyEnter && !_map.IsExit(cell) &&
        _map.Model.WisdomCells.Contains((cell.X, cell.Y));

    // The rescue site must never seal the only bridge across an abyss.
    private bool Safe(MapCell centre, List<MapCell> ring)
    {
        bool Walkable((int x, int y) p)
        {
            var cell = _map.GetCellWithXY(p.x, p.y);
            return cell != centre && !cell.IsBlocked;
        }
        return _map.Presenter.GetNeighbors(centre).Where(n => !n.IsBlocked)
            .All(n => _map.Model.Grid.FirstStep(_map.Model.PlayerPosition, (n.X, n.Y), Walkable).HasValue) &&
            ring.Any(cell => _map.Presenter.GetNeighbors(cell).Any(n => ring.Contains(n)));
    }

    private void Close()
    {
        _closed = true;
        enabled = false;
        _hud?.Clear();
        _current = null;
        Destroy(this);
    }

    private void OnDestroy()
    {
        if (_current == this)
        {
            _current = null;
        }
    }
}
