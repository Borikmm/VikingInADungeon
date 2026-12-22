using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace VikingInADungeon.Tests
{
    // Unity cannot reference Assembly-CSharp directly from a test asmdef.
    public class MapGenerationTests
    {
        private const int Width = 11;
        private const int Height = 8;
        private static readonly (int x, int y) Start = (3, 0);
        private static readonly Type GridType = Type.GetType("FlatHexGrid, Assembly-CSharp", true);

        private static object NewGrid(int seed)
        {
            return Activator.CreateInstance(GridType, Width, Height, seed);
        }

        private static T Invoke<T>(object grid, string method, params object[] args)
        {
            return (T)GridType.GetMethod(method).Invoke(grid, args);
        }

        // Independent check in doubled vertical coordinates, matching HexagonFlatMapView's layout.
        private static int Distance((int x, int y) a, (int x, int y) b)
        {
            int dx = Math.Abs(a.x - b.x);
            int dy = Math.Abs(2 * (a.y - b.y) + a.x % 2 - b.x % 2);
            return Math.Max(dx, (dx + dy) / 2);
        }

        private static List<(int x, int y)> DryTiles(HashSet<(int x, int y)> pits)
        {
            var tiles = new List<(int x, int y)>();
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    if (!pits.Contains((x, y)))
                    {
                        tiles.Add((x, y));
                    }
                }
            }
            return tiles;
        }

        private static void AssertConnected(List<(int x, int y)> dry, int seed)
        {
            var reached = new HashSet<(int x, int y)> { Start };
            var queue = new Queue<(int x, int y)>();
            queue.Enqueue(Start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var next in dry)
                {
                    if (Distance(cell, next) == 1 && reached.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }
            Assert.That(reached.Count, Is.EqualTo(dry.Count), $"Disconnected ground on seed {seed}");
        }

        [TestCase(2, 3, 5)]
        [TestCase(3, 4, 6)]
        [TestCase(4, 5, 7)]
        public void FloorsHaveConnectedGroundOpenStartsAndSpaceForFullWave(int clusters, int min, int max)
        {
            for (int seed = 0; seed < 128; seed++)
            {
                var grid = NewGrid(seed);
                var exit = (1 + 2 * (seed % 5), Height - 1);
                var pits = Invoke<HashSet<(int x, int y)>>(grid, "GenerateAbysses", Start, exit, clusters, min, max);
                Assert.That(pits.Count, Is.InRange(clusters * min, clusters * (max - 1)), $"Seed {seed}");
                Assert.That(pits.Contains(exit), Is.False);
                Assert.That(pits.All(cell => Distance(cell, Start) > 1), Is.True);

                var free = DryTiles(pits);
                Assert.That(free.Count + pits.Count, Is.EqualTo(Width * Height));
                AssertConnected(free, seed);
                if (clusters >= 3)
                {
                    int bridges = clusters == 3 ? 3 : 2;
                    Assert.That(Enumerable.Range(3, 3).Any(row =>
                        free.Count(c => c.y == row) == bridges &&
                        free.Where(c => c.y == row).All(c =>
                            free.Contains((c.x, row - 1)) && free.Contains((c.x, row + 1)))), Is.True);
                }

                free.Remove(Start);
                for (int i = 0; i < 10; i++)
                {
                    bool ranged = i < 3;
                    var pos = Invoke<(int, int)?>(grid, "ChooseSpawn", free, Start, exit, ranged, i == 0);
                    Assert.That(pos.HasValue, Is.True);
                    Assert.That(pos.Value, Is.Not.EqualTo(exit));
                    Assert.That(free.Remove(pos.Value), Is.True);
                    Assert.That(Distance(pos.Value, Start), Is.GreaterThanOrEqualTo(ranged ? 4 : 3));
                }
            }
        }

        [Test]
        public void OpeningWarriorIsThreeStepsAwayAndReinforcementsAreFarther()
        {
            for (int seed = 0; seed < 64; seed++)
            {
                var grid = NewGrid(seed);
                var exit = (9, Height - 1);
                var pits = Invoke<HashSet<(int, int)>>(grid, "GenerateAbysses", Start, exit, 0, 0, 0);
                Assert.That(pits, Is.Empty);
                var free = DryTiles(pits);
                free.Remove(Start);
                var first = Invoke<(int, int)?>(grid, "ChooseSpawn", free, Start, exit, false, true);
                Assert.That(Distance(first.Value, Start), Is.EqualTo(3));
                free.Remove(first.Value);
                var second = Invoke<(int, int)?>(grid, "ChooseSpawn", free, Start, exit, false, false);
                Assert.That(Distance(second.Value, Start), Is.GreaterThan(3));
            }
        }

        [Test]
        public void OccupiedStairMovesToClosestVacancyOnHighestFreeRow()
        {
            var grid = NewGrid(3);
            var free = new List<(int, int)> { (1, 7), (7, 7), (5, 6) };
            Assert.That(Invoke<(int, int)?>(grid, "ChooseStair", free, (5, 7)), Is.EqualTo((7, 7)));
            free.RemoveRange(0, 2);
            Assert.That(Invoke<(int, int)?>(grid, "ChooseStair", free, (5, 7)), Is.EqualTo((5, 6)));
            free.Clear();
            Assert.That(Invoke<(int, int)?>(grid, "ChooseStair", free, (5, 7)), Is.Null);
            Assert.That(Invoke<(int, int)?>(grid, "ChooseSpawn", free, Start, (5, 7), false, true), Is.Null);
        }

        [Test]
        public void PathDetoursAroundWallAndStopsWhenBridgeCloses()
        {
            var grid = NewGrid(1);
            var from = (1, 0);
            var goal = (3, 0);
            Func<(int x, int y), bool> open = c => c.x != 2 || c.y == 6;
            Func<(int x, int y), bool> closed = c => c.x != 2;
            Assert.That(Invoke<(int, int)?>(grid, "FirstStep", from, goal, closed), Is.Null);

            var visited = new HashSet<(int, int)> { from };
            while (from != goal)
            {
                var next = Invoke<(int, int)?>(grid, "FirstStep", from, goal, open);
                Assert.That(next.HasValue && open(next.Value), Is.True);
                Assert.That(Distance(from, next.Value), Is.EqualTo(1));
                Assert.That(visited.Add(next.Value), Is.True);
                from = next.Value;
            }
            Assert.That(visited.Contains((2, 6)), Is.True);
        }
    }
}
