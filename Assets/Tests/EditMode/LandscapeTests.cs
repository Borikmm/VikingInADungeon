using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace VikingInADungeon.Tests
{
    public sealed class LandscapeTests
    {
        private static readonly Type Grid = Type.GetType("FlatHexGrid, Assembly-CSharp", true);
        private static readonly Type Build = Type.GetType("RunBuild, Assembly-CSharp", true);
        private static readonly (int x, int y) Player = (3, 0);

        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name).Invoke(target, args);

        private static object Value(string type, string name) =>
            Enum.Parse(Type.GetType(type + ", Assembly-CSharp", true), name);

        private static int Distance((int x, int y) a, (int x, int y) b)
        {
            int dx = Math.Abs(a.x - b.x);
            int dy = Math.Abs(2 * (a.y - b.y) + (a.x & 1) - (b.x & 1));
            return Math.Max(dx, (dx + dy) / 2);
        }

        private static List<(int x, int y)> Board() =>
            (from x in Enumerable.Range(0, 11) from y in Enumerable.Range(0, 8) select (x, y)).ToList();

        [TestCase(4, 0, 3)]
        [TestCase(7, 2, 3)]
        [TestCase(11, 3, 2)]
        [TestCase(17, 4, 1)]
        [TestCase(18, 4, 1)]
        public void AllUnitsAndExitStayConnectedWithoutCollectingItems(int floor, int clusters, int rockLimit)
        {
            for (int seed = 0; seed < 96; seed++)
            {
                var grid = Activator.CreateInstance(Grid, 11, 8, seed);
                var exit = (1 + 2 * (seed % 5), 7);
                var pits = (HashSet<(int x, int y)>)Call(grid, "GenerateAbysses", Player, exit, clusters,
                    clusters + 1, clusters + 3);
                var ground = Board().Where(c => !pits.Contains(c)).ToList();
                var free = ground.Where(c => c != Player).ToList();
                for (int i = 0; i < 10; i++)
                {
                    var enemy = ((int, int))Call(grid, "ChooseSpawn", free, Player, exit, i < 3, i == 0);
                    Assert.IsTrue(free.Remove(enemy));
                }

                var plan = (IDictionary)Call(grid, "PlanLandscape", free, pits, Player, exit, floor, true, true, true);
                var objects = plan.Keys.Cast<(int x, int y)>().ToList();
                Assert.That(objects, Is.SubsetOf(free));
                Assert.IsFalse(objects.Contains(exit));
                Assert.IsTrue(objects.All(c => Distance(c, Player) > 1));
                Assert.AreEqual(1, objects.Count(c => plan[c].ToString() == "Crate"));
                Assert.AreEqual(floor % 2, objects.Count(c => plan[c].ToString() is "Shield" or "Power"));
                Assert.That(objects.Count(c => plan[c].ToString() == "Rock"), Is.InRange(1, rockLimit));
                ground.RemoveAll(objects.Contains);
                if (clusters >= 3)
                {
                    Assert.IsTrue(Enumerable.Range(3, 3).Any(row =>
                        ground.Count(c => c.y == row) == (clusters == 3 ? 3 : 2) &&
                        ground.Where(c => c.y == row).All(c =>
                            ground.Contains((c.x, row - 1)) && ground.Contains((c.x, row + 1)))));
                }

                // Independent flood fill with all objects, including breakables, treated as walls.
                var reached = new HashSet<(int, int)> { Player };
                var queue = new Queue<(int, int)>();
                queue.Enqueue(Player);
                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    foreach (var next in ground)
                    {
                        if (Distance(current, next) == 1 && reached.Add(next))
                        {
                            queue.Enqueue(next);
                        }
                    }
                }
                Assert.AreEqual(ground.Count, reached.Count, $"Floor {floor}, seed {seed}");
                Assert.IsTrue(objects.All(c => reached.Any(n => Distance(c, n) == 1)));
            }
        }

        [Test]
        public void FirstCrateRequiresAWinAndCanBeReachedInOneStep()
        {
            var grid = Activator.CreateInstance(Grid, 11, 8, 71);
            IDictionary Plan(int floor, bool unlocked) => (IDictionary)Call(grid, "PlanLandscape",
                Board(), new HashSet<(int, int)>(), Player, (5, 7), floor, unlocked, false, false);
            Assert.IsEmpty(Plan(1, true));
            Assert.IsEmpty(Plan(2, false));
            var first = Plan(2, true);
            var cell = first.Keys.Cast<(int, int)>().Single();
            Assert.AreEqual("Crate", first[cell].ToString());
            Assert.AreEqual(1, Distance(Player, cell));
            Assert.AreEqual(1, Plan(7, true).Count);
        }

        [Test]
        public void HealingIsRareAndOnlyOfferedToWoundedHeroes()
        {
            var build = Activator.CreateInstance(Build);
            int Hearts(bool wounded) => Enumerable.Range(0, 30)
                .Count(roll => Call(build, "CrateContents", roll, wounded).ToString() == "Heart");
            Assert.AreEqual(1, Hearts(true));
            Assert.AreEqual(0, Hearts(false));
        }

        [Test]
        public void RunesCarryAcrossFloorsAndOnlyOneChargeAppliesPerAction()
        {
            var build = Activator.CreateInstance(Build);
            foreach (string rune in new[] { "Power", "Shield" })
            {
                bool Store() => (bool)Call(build, "TryStoreRune", Value("FloorObject", rune));
                Assert.IsTrue(Store());
                Assert.IsTrue(Store());
                Assert.IsFalse(Store());
            }
            Call(build, "Choose", Value("HeroPath", "Guardian"));
            Call(build, "Descend", false, Value("FloorBonus", "Block"));
            Call(build, "Wait");
            Assert.AreEqual(0, Call(build, "TakeHit", 1));
            Assert.AreEqual(0, Call(build, "TakeHit", 1));
            Assert.AreEqual(0, Call(build, "TakeHit", 2));
            Assert.AreEqual(0, Call(build, "TakeHit", 1));
            Assert.AreEqual(1, Call(build, "TakeHit", 1));
            Call(build, "Descend", true, Value("FloorBonus", "Strike"));
            Assert.AreEqual(11, Call(build, "Attack", 5, true));
            var shot = new object[] { 0 };
            Assert.AreEqual(true, Call(build, "TryShoot", shot));
            Assert.AreEqual(8, shot[0]);
            Assert.AreEqual(6, Call(build, "Attack", 5, true));
        }
    }
}
