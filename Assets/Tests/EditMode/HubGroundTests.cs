#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Cell = System.ValueTuple<int, int>;

namespace Viking.Tests
{
    public sealed class HubGroundTests
    {
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly Type Ground = Type.GetType("HubGround, Assembly-CSharp", true);

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void BuildingsReserveRealCellsAndEveryWalkableTileCanBeReached(int mask)
        {
            Func<int, bool> rescued = id => (mask & (1 << id)) != 0;
            var ground = Activator.CreateInstance(Ground, Internal, null, new object[] { rescued }, null);
            object Call(string method, params object[] args) =>
                Ground.GetMethod(method, Internal).Invoke(ground, args);
            var counts = new int[8];
            var paths = new List<Cell>();
            for (int x = 0; x < 13; x++)
            {
                for (int y = 0; y < 6; y++)
                {
                    Cell cell = (x, y);
                    int occupant = (int)Call("Occupant", cell);
                    if (occupant == -1)
                    {
                        paths.Add(cell);
                    }
                    else
                    {
                        counts[occupant]++;
                    }
                }
            }

            CollectionAssert.AreEqual(new[] { 7, 7, 3, 3, 3, mask & 1, (mask >> 1) & 1, (mask >> 2) & 1 }, counts);
            foreach (var target in paths)
            {
                Cell traveler = (6, 2);
                var visited = new HashSet<Cell>();
                while (traveler != target)
                {
                    Assert.True(visited.Add(traveler), $"Loop while walking to {target}");
                    var step = Call("Step", traveler, target);
                    Assert.IsNotNull(step, $"No route to {target}");
                    traveler = (Cell)step;
                    CollectionAssert.Contains(paths, traveler);
                }
            }
            Assert.IsNull(Call("Step", (6, 2), (11, 3)), "No crossing an occupied building");
            for (int id = 0; id < counts.Length; id++)
            {
                if (counts[id] == 0)
                {
                    continue;
                }
                Assert.False((bool)Call("Near", (6, 2), id));
                foreach (var start in paths)
                {
                    var door = (Cell)Call("Door", start, id);
                    Assert.True((bool)Call("Near", door, id));
                    CollectionAssert.Contains(paths, door);
                    Cell traveler = start;
                    int steps = 0;
                    while (traveler != door)
                    {
                        Assert.False((bool)Call("Near", traveler, id), "Do not walk past a usable entrance");
                        traveler = (Cell)Call("Step", traveler, door);
                        Assert.Less(++steps, paths.Count);
                    }
                }
            }
            Assert.IsNull(Call("Door", (6, 2), 8), "No destination must never start a walk");
        }
    }
}
#endif
