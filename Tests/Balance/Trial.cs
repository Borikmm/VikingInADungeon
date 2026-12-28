using Hex = (int x, int y);
using static EnemyType;
using static FlatHexGrid;
using static HeroPath;

// Runs one ordinary wave on the production grid. No allies, revives, extra skills,
// consumables or beneficial ground events assist this player.
internal sealed class Trial
{
    // Historical hypotheses are only used in the comparison. Game uses the current linked rules.
    internal enum Rules { FirstDraft, Relief, NoKillHeal, SharedHeal, Game, MobileScout }
    internal static Rules Curve;
    internal int Hits { get; private set; }
    private readonly int _floor;
    private sealed class Enemy(EnemyType type, Hex cell, int life, int damage, bool rare)
    {
        public readonly EnemyType Kind = type;
        public readonly int Damage = damage;
        public readonly bool Rare = rare;
        public Hex Cell = cell;
        public int Life = life;
        public bool Charged;
        public bool Spent;
        public bool IsRanged => Kind is archer or mag;
        public bool Special => Rare && !Spent;

        internal void Hit(int amount)
        {
            if (Kind == tank && Special)
            {
                Spent = true;
                amount = Math.Max(0, amount - DataBook.Int("rare.armour", 2));
            }
            Life -= amount;
        }
    }

    private Hex _hero = (3, 0);
    private readonly List<Enemy> _foes = new();
    private readonly HashSet<Hex> _blocked;
    private readonly HashSet<Hex> _pits;
    private readonly HashSet<Hex> _units = new();
    private readonly FlatHexGrid _grid;
    private readonly RunBuild _build;
    private readonly SpeedManager _turns = new();
    private readonly int _maximum;
    private int _health;
    private bool _armed = true;
    private readonly bool _careful;

    private static readonly Hex[][] Adjacent = Enumerable.Range(0, 88).Select(i =>
        Enum.GetValues<HexDirection>().Select(direction => Step((i % 11, i / 11), direction))
        .Where(p => p.x is >= 0 and < 11 && p.y is >= 0 and < 8).ToArray()).ToArray();

    private static Hex[] Near(Hex from) => Adjacent[from.y * 11 + from.x];
    private bool Open(Hex p) => !_blocked.Contains(p) && !_units.Contains(p) && p != _hero;

    internal Trial(int floor, int seed, RunBuild build, int maximum, int health, bool careful, bool elite)
    {
        _floor = floor;
        _maximum = maximum;
        _health = health;
        _build = build;
        _careful = careful;
        _turns.Init(SpeedManager.MaxRank);
        _turns.StartFloor(build.Path == Thrower ? build.SupportRank : 0);
        _grid = new FlatHexGrid(11, 8, seed);
        // Match MapPresenter.GetPositionsStair. Use a separate deterministic stream
        // for the entrance and rare rolls, which use UnityEngine.Random in-game.
        var random = new Random(unchecked(seed * 16777619 + 101));
        Hex stair = (1 + 2 * random.Next(5), 7);
        _pits = _grid.GenerateAbysses(_hero, stair, 4, 5, 7);
        _blocked = new HashSet<Hex>(_pits);
        var free = Enumerable.Range(0, 88).Select(i => (i % 11, i / 11)).Where(Open).ToList();
        int wave = Curve is Rules.FirstDraft or Rules.Relief ? Endless.Wave(floor) : floor;
        int bows = RunFloors.Archers(wave);
        int mages = RunFloors.Mages(wave);
        int killers = RunFloors.Assassins(wave);
        int tanks = RunFloors.Tanks(wave);
        int brutes = RunFloors.Brutes(wave);
        int warriors = RunFloors.EnemyCount(wave) - bows - mages - tanks - killers - brutes;
        int rare = 0;
        void Spawn(EnemyType type, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Hex at = _grid.ChooseSpawn(free, _hero, stair, type is archer or mag, _foes.Count == 0).Value;
                int rank = RunFloors.Rank(wave, type, i);
                var (hp, damage) = EnemyRanks.Stats(type, rank);
                bool tough = rare < DataBook.Int("rare.max", 2) &&
                    (elite || random.Next(100) < DataBook.Int("rare.chance", 7));
                if (tough)
                {
                    hp += DataBook.Int("rare.health", 2);
                    rare++;
                }
                int bonusHp = Curve == Rules.FirstDraft ? DataBook.Int("wave.99.hp", 8) + (floor - 101) / 3 : Endless.HealthBonus(floor);
                int bonusDamage = Curve == Rules.FirstDraft ? DataBook.Int("wave.99.damage", 2) + (floor - 101) / 20 : Endless.DamageBonus(floor);
                _foes.Add(new Enemy(type, at, hp + bonusHp, damage + bonusDamage, tough));
                _units.Add(at);
                free.Remove(at);
            }
        }
        Spawn(archer, bows);
        Spawn(mag, mages);
        Spawn(warrior, warriors);
        Spawn(killer, killers);
        Spawn(tank, tanks);
        Spawn(brute, brutes);
        var landscape = _grid.PlanLandscape(free, _blocked, _hero, stair, floor, true, true, true);
        _blocked.UnionWith(landscape.Keys);
    }

    private static bool Aims(EnemyType kind, Hex from, Hex target)
    {
        int distance = Distance(from, target);
        if (distance == 1) return true;
        if (kind == mag)
        {
            return distance <= DataBook.Int("mag.range", 2) &&
                (from.x == target.x || from.y == target.y && (from.x - target.x) % 2 == 0);
        }
        // Three axes on a flat-top hex grid. Shots can cross pits and other enemies.
        int dx = from.x - target.x;
        int dz = from.y - from.x / 2 - target.y + target.x / 2;
        return distance <= DataBook.Int("archer.range", 3) && (dx == 0 || dz == 0 || dx == -dz);
    }

    private bool Bone(Enemy e, int distance) => e.Kind == warrior && e.Special &&
        distance > 1 && distance <= DataBook.Int("rare.boneRange", 3);

    private bool Threat(Enemy e, Hex at)
    {
        int d = Distance(e.Cell, at);
        if (e.IsRanged) return Aims(e.Kind, e.Cell, at);
        if (e.Kind == brute) return e.Charged ? d == 1 : e.Rare && d is 1 or 2;
        return d == 1 || Bone(e, d);
    }

    private Hex? FiringStep(Enemy e)
    {
        if (e.Kind == mag)
        {
            return Near(e.Cell).Where(p => Open(p) && Aims(mag, p, _hero))
                .OrderByDescending(p => Distance(p, _hero)).Cast<Hex?>().FirstOrDefault() ??
                _grid.FirstStep(e.Cell, _hero, p => p == _hero || Open(p));
        }
        var frontier = new Queue<(Hex at, Hex first)>();
        frontier.Enqueue((e.Cell, e.Cell));
        var seen = new HashSet<Hex> { e.Cell };
        int nearest = Distance(e.Cell, _hero);
        int range = DataBook.Int("archer.range", 3);
        int preferred = Math.Min(nearest, range);
        Hex? backup = null;
        while (frontier.Count > 0)
        {
            Hex? lane = null;
            for (int left = frontier.Count; left > 0; left--)
            {
                var (cell, first) = frontier.Dequeue();
                foreach (var next in Near(cell))
                {
                    if (!Open(next) || !seen.Add(next)) continue;
                    int d = Distance(next, _hero);
                    if (d < 2) continue;
                    var step = cell == e.Cell ? next : first;
                    if (Aims(archer, next, _hero))
                    {
                        if (d == preferred) return step;
                        lane ??= step;
                    }
                    if (d >= range && d < nearest)
                    {
                        nearest = d;
                        backup = step;
                    }
                    frontier.Enqueue((next, step));
                }
            }
            if (lane != null) return lane;
        }
        return backup;
    }

    private void Strike(Enemy e)
    {
        int factor = e.Kind == brute ? DataBook.Int("brute.factor", 2) : 1;
        Hits += factor;
        int loss = _build.TakeHit(factor * e.Damage);
        _health -= loss;
        if (loss > 0 && _health > 0)
        {
            if (_build.Reflection > 0)
            {
                e.Hit(_build.Reflection);
                if (e.Life <= 0) Heal(1);
            }
            if (e.Life > 0 && e.Kind == mag && e.Special)
            {
                e.Life += DataBook.Int("rare.leech", 2);
                e.Spent = true;
            }
        }
    }

    private void MoveHero(Hex to)
    {
        _hero = to;
        foreach (var e in _foes)
        {
            if (e.Kind == brute && !e.Rare && e.Charged && Distance(e.Cell, to) != 1) e.Charged = false;
        }
    }

    private void ApproachAndPush(Enemy e)
    {
        if (Distance(e.Cell, _hero) > 1)
        {
            var step = _grid.FirstStep(e.Cell, _hero, p => p == _hero || Open(p));
            if (step == null || !Open(step.Value)) return;
            _units.Remove(e.Cell);
            e.Cell = step.Value;
            _units.Add(e.Cell);
        }
        // The previous push may have moved the hero out of reach.
        if (Distance(e.Cell, _hero) != 1) return;
        e.Charged = true;
        for (var dir = HexDirection.Up; dir <= HexDirection.RightDown; dir++)
        {
            if (Step(e.Cell, dir) != _hero) continue;
            var to = Step(_hero, dir);
            if (!_grid.Contains(to)) return;
            if (_pits.Contains(to)) _health = 0;
            else if (Open(to)) MoveHero(to);
            return;
        }
    }

    private void Respond()
    {
        var origins = new HashSet<Hex>(_units);
        var distances = new Dictionary<Hex, int> { [_hero] = 0 };
        var frontier = new Queue<Hex>();
        frontier.Enqueue(_hero);
        while (frontier.TryDequeue(out var p))
        {
            foreach (var n in Near(p))
            {
                if (!_blocked.Contains(n) && distances.TryAdd(n, distances[p] + 1)) frontier.Enqueue(n);
            }
        }
        int Steps(Hex p) => distances.GetValueOrDefault(p, int.MaxValue);
        var flank = _foes.Where(e => !e.IsRanged).Where((_, i) => i % 2 == 1).ToHashSet();
        List<Enemy> pushes = null;
        foreach (var e in _foes.OrderBy(e => e.IsRanged ? -1 : Steps(e.Cell)))
        {
            int d = Distance(e.Cell, _hero);
            if (e.Kind == brute)
            {
                if (e.Rare && !e.Charged && d <= 2)
                {
                    (pushes ??= []).Add(e);
                    continue;
                }
                if (!e.Rare && d == 1 && !e.Charged)
                {
                    e.Charged = true;
                    continue;
                }
            }
            if (Threat(e, _hero))
            {
                if (Bone(e, d)) e.Spent = true;
                Strike(e);
                if (_health > 0 && e.Life > 0 && e.Kind == archer && e.Special)
                {
                    e.Spent = true;
                    Strike(e);
                }
                e.Charged = false;
                if (_health <= 0) return;
                continue;
            }
            int speed = e.Kind == killer ? DataBook.Int("killer.steps", 2) +
                (e.Rare ? DataBook.Int("rare.extraStep", 1) : 0) : 1;
            for (int i = 0; i < speed; i++)
            {
                Hex? step = null;
                if (e.IsRanged) step = FiringStep(e);
                else
                {
                    if (i == 0 && flank.Contains(e))
                    {
                        step = _grid.FirstStep(e.Cell, _hero, p => p == _hero || !origins.Contains(p) && Open(p));
                    }
                    if (i == 0 && step == null)
                    {
                        foreach (var n in Near(e.Cell))
                        {
                            if (!Open(n) || Steps(n) >= Steps(e.Cell)) continue;
                            if (origins.Contains(n))
                            {
                                step = n;
                                break;
                            }
                            step ??= n;
                        }
                    }
                    step ??= _grid.FirstStep(e.Cell, _hero, p => p == _hero || Open(p));
                }
                if (!step.HasValue || !Open(step.Value)) break;
                _units.Remove(e.Cell);
                _units.Add(step.Value);
                e.Cell = step.Value;
                if (Distance(e.Cell, _hero) == 1) break;
            }
        }
        if (pushes == null) return;
        Cull();
        foreach (var e in pushes)
        {
            ApproachAndPush(e);
            if (_health <= 0) return;
        }
    }

    private void Cull()
    {
        foreach (var e in _foes)
        {
            if (e.Life <= 0) _units.Remove(e.Cell);
        }
        _foes.RemoveAll(e => e.Life <= 0);
    }

    private void Heal(int killed)
    {
        int heal = Curve switch
        {
            Rules.Game or Rules.MobileScout => Endless.KillRecovery(_floor, _build.Path is Berserker or Scout),
            Rules.SharedHeal => 1 + (_floor - 101) / 20,
            _ => 0
        };
        _health += Math.Min(_maximum - _health, heal * killed);
    }

    // Same Scout and rules, alternate tactics. Move before firing if the move is free.
    // When out of arrows, trade a wait for a safer position or a step that grants ammo.
    private Hex? ScoutShift(bool shootingPossible, int idle)
    {
        if (Curve != Rules.MobileScout || _build.Path != Scout || idle >= 4) return null;
        bool free = _build.FreeSteps > 0;
        bool arrow = _build.Steps + 1 >= RunBuild.ScoutSteps;
        if (shootingPossible && (!free || _build.AfterStep)) return null;
        int Threats(Hex cell) => _foes.Count(e => Threat(e, cell));
        int Closest(Hex cell) => _foes.Min(e => Distance(e.Cell, cell));
        int current = Threats(_hero);
        foreach (var p in Near(_hero).Where(Open).OrderBy(Threats)
            .ThenBy(p => Math.Abs(Closest(p) - 2)))
        {
            if (free && (!shootingPossible || Closest(p) <= 2)) return p;
            if (!_build.CanShoot && (Threats(p) < current || arrow && Threats(p) <= current)) return p;
            if (!shootingPossible && Threats(p) < current) return p;
        }
        return null;
    }

    private bool Act(int idle)
    {
        var path = _build.Path;
        bool bow = _build.IsArcher;
        int reach = bow ? 2 : path == Thrower && _armed ? 3 : 1;
        int DistanceTo(Enemy e) => Distance(e.Cell, _hero);
        var target = _foes.Where(e => DistanceTo(e) <= reach)
            .OrderByDescending(e => Threat(e, _hero))
            .ThenByDescending(e => e.IsRanged)
            .ThenBy(e => e.Life)
            .FirstOrDefault();
        var shift = ScoutShift(target != null && _build.CanShoot, idle);
        if (shift.HasValue)
        {
            MoveHero(shift.Value);
            if (_build.Step(true)) return true;
        }
        else if (bow && !_build.CanShoot || !_armed)
        {
            _build.Wait();
            _armed = true;
        }
        else if (target != null)
        {
            int before = _foes.Count;
            if (bow)
            {
                if (!_build.TryShoot(out int hit)) throw new InvalidOperationException();
                target.Hit(hit);
            }
            else if (DistanceTo(target) > 1)
            {
                target.Hit(_build.Throw(DataBook.Int("viking.throw", 2)));
                _armed = false;
            }
            else
            {
                int hit = _build.Attack(DataBook.Int("viking.melee", 1), true);
                if (path == Berserker)
                {
                    var second = _foes.Where(e => e != target && DistanceTo(e) == 1)
                        .OrderBy(e => Distance(e.Cell, target.Cell)).ThenBy(e => e.Life).FirstOrDefault();
                    second?.Hit(hit);
                }
                target.Hit(hit);
            }
            Cull();
            Heal(before - _foes.Count);
            if (before - _foes.Count == 2)
            {
                _health += Math.Min(_maximum - _health, DataBook.Int("berserker.heal", 2));
            }
        }
        else
        {
            Hex? next = null;
            foreach (var enemy in _foes.OrderByDescending(e => Threat(e, _hero)).ThenBy(DistanceTo))
            {
                next = _grid.FirstStep(_hero, enemy.Cell, p => p == enemy.Cell || Open(p));
                if (next != null) break;
            }
            if (_careful && idle <= 3 && !_foes.Any(e => Threat(e, _hero)) &&
                (!bow || _build.Arrows < RunBuild.Capacity || _foes.Any(e => DistanceTo(e) < 4)))
            {
                next = null;
            }
            if (next.HasValue)
            {
                MoveHero(next.Value);
                if (_build.Step(true)) return true;
            }
            else _build.Wait();
        }
        return _turns.CheckDoubleMove();
    }

    internal static void CheckBrute()
    {
        var battle = new Trial(101, 0, new RunBuild(), 10, 10, true, false);
        var foe = new Enemy(brute, (3, 2), 5, 2, true);
        battle._units.Clear();
        battle._units.Add(foe.Cell);
        battle._foes.Clear();
        battle._foes.Add(foe);
        battle._blocked.Clear();
        battle._pits.Clear();

        void Expect(Hex position, bool charged, int hp)
        {
            battle.Respond();
            if (battle._hero != position || foe.Charged != charged || battle._health != hp)
            {
                throw new InvalidOperationException($"Rare brute at {foe.Cell}: hero {battle._hero}, charge={foe.Charged}, HP={battle._health}.");
            }
        }

        // Initial contact at the edge arms the strike without pushing the hero off the map.
        Expect((3, 0), true, 10);
        battle.MoveHero((3, 3));
        Expect((3, 3), true, 10);
        int hp = 10 - foe.Damage * DataBook.Int("brute.factor", 2);
        Expect((3, 3), false, hp);
        Expect((3, 4), true, hp);
        Expect((3, 4), true, hp);
        hp -= foe.Damage * DataBook.Int("brute.factor", 2);
        Expect((3, 4), false, hp);
        battle._pits.Add((3, 5));
        battle._blocked.Add((3, 5));
        Expect((3, 4), true, 0);
    }

    internal int Fight()
    {
        int idle = 0;
        for (int i = 0; i < 100; i++)
        {
            int before = _foes.Count;
            if (!Act(idle)) Respond();
            Cull();
            idle = before == _foes.Count ? idle + 1 : 0;
            if (_foes.Count == 0 || _health <= 0) return _health;
        }
        return 0;
    }
}
