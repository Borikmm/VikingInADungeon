using static HeroPath;
using static System.Console;

internal static class Run
{
    private enum Plan { Attack, Health, Even, Front }
    private static readonly HeroPath[] Paths = [Berserker, Guardian, Thrower, Sniper, Scout];

    // At N >= 10 the weakest armed hit (Thrower melee) reaches the effective
    // health of a fresh rare tank. Reserve the rest of the choices for red hearts.
    private static int Edges(int cards, Plan plan) => plan switch
    {
        Plan.Attack => cards,
        Plan.Health => 0,
        Plan.Even => cards / 3 + (cards % 3 == 0 ? 0 : 1),
        _ => Math.Min(cards, cards / 3 + 7)
    };

    private static int Sequence(HeroPath path, int first, int length, int seed,
        Plan plan, bool geared, bool careful, bool elite, int recovery = 0, int arrows = -1)
    {
        Campaign.CurrentFloor = first;
        var build = new RunBuild { WeaponPower = geared ? DataBook.Int("shop.axe5.bonus", 5) : 0 };
        build.Choose(path);
        int start = (build.IsArcher ? DataBook.Int("archer.health", 4) : DataBook.Int("viking.health", 3) + 2)
            + (path == Guardian ? RunBuild.GuardianHealth : path == Berserker ? RunBuild.BerserkerHealth : 0)
            + (geared ? DataBook.Int("shop.skin5.bonus", 6) : 0);
        int prior = first - 101;
        var save = new Descent
        {
            Floor = first, Attack = 2, Support = path == Thrower ? 4 : 2,
            Damage = RunBuild.MaxDamageUpgrades + Edges(prior, plan),
            Health = RunBuild.MaxHealthUpgrades + prior - Edges(prior, plan),
            Armor = RunBuild.WardUpgrades
        };
        build.WardLimit = start;
        build.Restore(save);
        if (build.DamageUpgrades != save.Damage || build.HealthUpgrades != save.Health)
        {
            throw new InvalidOperationException($"Progress was truncated at floor {first}.");
        }
        if (arrows >= 0)
        {
            while (build.Arrows > arrows) build.TryShoot(out _);
        }
        int red = start + build.HealthUpgrades;
        for (int i = 0; i < length; i++)
        {
            int floor = first + i;
            Campaign.CurrentFloor = floor;
            int maximum = start + build.HealthUpgrades;
            build.WardLimit = maximum;
            build.Descend(false, FloorBonus.None);
            int heal = recovery > 0 ? (int)(((long)maximum * recovery + 99) / 100) : Endless.Recovery(floor, maximum);
            if (i > 0) red += Math.Min(maximum - red, heal);
            // Only seeds wrap as 32-bit values. The linked game formulas are checked for overflow.
            int board = arrows < 0 ? unchecked(seed * 1009 + floor * 7919) : seed;
            var fight = new Trial(floor, board, build, maximum, red, careful, elite);
            red = fight.Fight();
            if (red <= 0) return i;
            if (arrows >= 0)
            {
                // Every witness can leave with enough life to recover fully, even
                // if no heart was chosen on this floor and no kill heals were given.
                if (red < maximum - Endless.Recovery(floor + 1, maximum)) return 0;
                if (floor >= 281 && fight.Hits > 2) return 0;
            }
            if (Edges(prior + i + 1, plan) > Edges(prior + i, plan)) build.UpgradeDamage();
            else
            {
                build.UpgradeHealth();
                red++;
            }
            if (build.HealthUpgrades + build.DamageUpgrades != save.Health + save.Damage + i + 1)
            {
                throw new InvalidOperationException($"Card failed to improve the hero on floor {floor}.");
            }
        }
        return length;
    }

    private static void Witnesses()
    {
        // A valid kill heal is extra margin. Never assume a particular timing of the death event.
        Trial.Curve = Trial.Rules.NoKillHeal;
        foreach (var path in Paths)
        {
            int samples = 0;
            bool Sustainable(int floor, int seed)
            {
                int cap = path is Sniper or Scout ? RunBuild.Capacity : 0;
                int largest = Math.Max(0, cap - DataBook.Int("archer.descent", 3));
                for (int arrows = 0; arrows <= largest; arrows++)
                {
                    samples++;
                    if (Sequence(path, floor, 1, seed, Plan.Front, false, true, false, arrows: arrows) == 0) return false;
                }
                return true;
            }

            // 18 covers all enemy rosters and terrain parity. Reuse exactly the
            // same board seeds, including on the last representable transitions.
            var repeat = new int[18];
            int worst = 0;
            for (int floor = 101; floor < 299; floor++)
            {
                int seed = 0;
                while (!Sustainable(floor, seed))
                {
                    if (++seed >= 512) throw new InvalidOperationException($"No sustainable layout for {path} on floor {floor}.");
                }
                worst = Math.Max(worst, seed);
                if (floor >= 281) repeat[floor % 18] = seed;
            }
            foreach (int start in new[] { 281, 1_000_001, int.MaxValue - 180 })
            {
                for (int delta = 0; delta < 180; delta++)
                {
                    int floor = start + delta;
                    if (!Sustainable(floor, repeat[floor % 18]))
                    {
                        throw new InvalidOperationException($"Replay failed for {path} on floor {floor}.");
                    }
                }
            }
            WriteLine($"{path}: {samples} attempts, highest seed {worst}, replayed {string.Join(',', repeat)}");
        }
    }

    private static void CheckGrowth()
    {
        if (Endless.Recovery(101, 9) != 0 || Endless.Recovery(102, 9) != 5)
        {
            throw new InvalidOperationException("The descent must restore half, rounding up, after the first arena.");
        }
        int tank = EnemyRanks.Stats(EnemyType.tank, 3).hp + DataBook.Int("rare.health", 2) + DataBook.Int("rare.armour", 2);
        int strongest = new[] { EnemyType.archer, EnemyType.warrior, EnemyType.killer, EnemyType.mag, EnemyType.brute, EnemyType.tank }
            .Max(kind => EnemyRanks.Stats(kind, 3).damage);
        var probe = new RunBuild();
        probe.Choose(Thrower);
        foreach (int start in new[] { 111, 281, 1_000_001, int.MaxValue - 180 })
        {
            for (int delta = 0; delta < 180; delta++)
            {
                int floor = start + delta;
                int cards = floor - 101;
                int edge = Edges(cards, Plan.Front);
                int hearts = RunBuild.MaxHealthUpgrades + cards - edge;
                probe.Restore(new Descent { Floor = floor, Damage = RunBuild.MaxDamageUpgrades + edge, Health = hearts });
                int weakest = probe.PreviewAttack(DataBook.Int("viking.melee", 1), true);
                if (weakest < tank + Endless.HealthBonus(floor))
                {
                    throw new InvalidOperationException($"Even an optimized build fails the rare-tank check at {floor}.");
                }
                int hp = DataBook.Int("archer.health", 4) + hearts;
                int budget = Endless.Recovery(floor + 1, hp);
                int hits = 2 * DataBook.Int("berserker.penalty", 2) * (strongest + Endless.DamageBonus(floor));
                if (floor >= 281 && hits > budget)
                {
                    throw new InvalidOperationException($"Two hits exceed the sustainable budget on floor {floor}.");
                }
            }
        }
        WriteLine("One-hit and two-hit budgets verified.");
    }

    private static void Series(int count)
    {
        WriteLine($"Series of 20 floors, {count} seeds per group. Mean cleared (through 5/10/20).");
        foreach (int start in new[] { 101, 1001 })
        foreach (bool gear in new[] { false, true })
        foreach (var curve in new[] { Trial.Rules.NoKillHeal, Trial.Rules.SharedHeal, Trial.Rules.Game, Trial.Rules.MobileScout })
        {
            Trial.Curve = curve;
            foreach (int recovery in curve == Trial.Rules.NoKillHeal ? new[] { 0, 70 } : new[] { 0 })
            {
                Write($"{start,5} gear={gear,-5} {curve,10} heal={(recovery > 0 ? recovery : Endless.RecoveryPercent)}");
                foreach (var path in Paths)
                {
                    if (curve == Trial.Rules.MobileScout && path != Scout) continue;
                    var cleared = Enumerable.Range(0, count).Select(seed => Sequence(path, start, 20, seed, Plan.Even, gear,
                        true, false, recovery)).ToArray();
                    Write($" {cleared.Average(),4:F1} ({cleared.Count(i => i >= 5),3}/{cleared.Count(i => i >= 10),3}/{cleared.Count(i => i == 20),3})");
                }
                WriteLine();
            }
        }
    }

    private static void Sample(int start, int count, Plan plan, bool careful = true, bool elite = false)
    {
        Write($"{Trial.Curve,10} {start,8} {plan,6} {(careful ? "patient" : "rush"),7} rare={(elite ? "front" : "roll"),5}");
        foreach (var path in Paths)
        {
            var wins = new int[9];
            for (int j = 0; j < wins.Length; j++)
            {
                for (int seed = 0; seed < count; seed++)
                {
                    wins[j] += Sequence(path, start + j, 1, seed, plan, false, careful, elite);
                }
            }
            Write($" {wins.Sum() * 100.0 / wins.Length / count,5:F1}%/{wins.Min(),2}");
        }
        WriteLine();
    }

    private static void Main(string[] args)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        DataBook.Load(args.Length > 0 ? args[0] : "Assets/Resources/Баланс");
        CheckGrowth();
        Trial.CheckBrute();
        WriteLine("Rare brute push, pursuit, charged hit and pit verified.");
        Witnesses();
        if (args.Length < 2) return;

        int count = int.Parse(args[1]);
        if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
        WriteLine("Columns: " + string.Join("  ", Paths));
        WriteLine($"Independent floors, {count} seeds each, 9 consecutive rosters. Win percent / fewest wins on a single floor.");
        foreach (var curve in new[] { Trial.Rules.FirstDraft, Trial.Rules.Relief, Trial.Rules.NoKillHeal, Trial.Rules.Game })
        {
            Trial.Curve = curve;
            Sample(101, count, Plan.Even);
        }
        foreach (int start in new[] { 121, 141, 201, 1001, 1_000_001 }) Sample(start, count, Plan.Even);
        foreach (var plan in new[] { Plan.Front, Plan.Attack, Plan.Health }) Sample(1001, count, plan);
        Sample(101, count, Plan.Even, careful: false);
        Sample(101, count, Plan.Even, elite: true);
        Series(count * 2);
    }
}
