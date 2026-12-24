#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static IEnumerator OpenRouteBoard()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(1, Enemies.Count);
            Assert.AreSame(RouteCell(3, 0), Cell(Hero));
        }

        private static object RouteCell(int x, int y) => Call(Map, "GetCellWithXY", x, y);

        private static Component SpawnWarrior(int x, int y)
        {
            var types = new[] { GameType("EnemyType"), typeof(int), typeof(int) };
            Map.GetType().GetMethod("SpawnEnemyOnCell", types).Invoke(Map,
                new[] { Enum.Parse(types[0], "warrior"), x, y });
            return (Component)Read(RouteCell(x, y), "EntityInside");
        }

        private static void PutWarrior(Component actor, int y)
        {
            var target = RouteCell(3, y);
            if (!ReferenceEquals(Cell(actor), target))
            {
                Call(Map, "MoveToCell", Cell(actor), target, actor.gameObject);
            }
        }

        private static void AssertReserved(Component actor, int y)
        {
            var cell = RouteCell(3, y);
            Assert.AreSame(actor, Read(cell, "EntityInside"));
            Assert.IsFalse((bool)Read(cell, "CanEnemyEnter"));
            Assert.IsFalse((bool)Read(cell, "Hollow"));
            Assert.Contains(actor.gameObject, (IList)Read(cell, "ContainsObjects"));
            CollectionAssert.DoesNotContain((IList)Read(Model, "WisdomCells"), (3, y));
        }

        [UnityTest]
        public IEnumerator EnemyRoutesFillTheVacatedCorridorInEitherSpawnOrder()
        {
            yield return OpenRouteBoard();
            var rear = (Component)Enemies[0];
            PutWarrior(rear, 5);
            var middle = SpawnWarrior(3, 4);
            var front = SpawnWarrior(3, 3);
            yield return null;
            for (int y = 0; y < (int)Read(Map, "Y"); y++)
            {
                Call(RouteCell(2, y), "MakeAbyss");
                Call(RouteCell(4, y), "MakeAbyss");
            }

            var health = Read(Hero, "XP");
            for (int target = 2; target >= 1; target--)
            {
                float speed = Time.timeScale;
                Time.timeScale = 0;
                Call(Find("MainGameLoopMechanic"), "NewIter");
                yield return null;
                // Every reservation must exist before even the first animation finishes.
                Assert.AreSame(RouteCell(3, target + 1), Cell(front));
                Assert.AreSame(RouteCell(3, target + 3), Cell(rear));
                AssertReserved(front, target);
                AssertReserved(middle, target + 1);
                AssertReserved(rear, target + 2);
                Time.timeScale = speed;
                yield return Ready();
                Assert.AreSame(RouteCell(3, target), Cell(front));
                Assert.AreSame(RouteCell(3, target + 1), Cell(middle));
                Assert.AreSame(RouteCell(3, target + 2), Cell(rear));
                AssertReserved(middle, target + 1);
                AssertReserved(rear, target + 2);
                Assert.IsTrue((bool)Read(RouteCell(3, target + 3), "CanEnemyEnter"));
                Assert.AreEqual(health, Read(Hero, "XP"), "A step cannot also hit");
                Enemies[0] = front;
                Enemies[2] = rear;
            }
            Call(Find("MainGameLoopMechanic"), "NewIter");
            yield return Ready();
            Assert.AreEqual((int)health - 1, Read(Hero, "XP"));
            AssertReserved(front, 1);
            AssertReserved(middle, 2);
            AssertReserved(rear, 3);
        }

        [UnityTest]
        public IEnumerator EnemyRoutesReserveTheOnlyGapForOneFighter()
        {
            yield return OpenRouteBoard();
            var first = (Component)Enemies[0];
            PutWarrior(first, 2);
            var second = SpawnWarrior(2, 2);
            yield return null;
            foreach (var position in new[] { (1, 1), (1, 2), (2, 1), (2, 3), (3, 3), (4, 2), (4, 3) })
            {
                Call(RouteCell(position.Item1, position.Item2), "MakeAbyss");
            }
            var start = Cell(second);
            Call(Find("MainGameLoopMechanic"), "NewIter");
            yield return Ready();
            AssertReserved(first, 1);
            Assert.AreSame(start, Cell(second));
            Assert.AreSame(second, Read(start, "EntityInside"));
            Assert.AreEqual(1, ((IList)Read(RouteCell(3, 1), "ContainsObjects")).Count);
        }

        [UnityTest]
        public IEnumerator EnemyRoutesSplitBetweenTheShortestPathAndAnOpenFlank()
        {
            yield return OpenRouteBoard();
            var rear = (Component)Enemies[0];
            PutWarrior(rear, 3);
            var front = SpawnWarrior(3, 2);
            yield return null;
            Call(Find("MainGameLoopMechanic"), "NewIter");
            yield return Ready();
            AssertReserved(front, 1);
            AssertReserved(rear, 2);

            PutWarrior(rear, 3);
            PutWarrior(front, 2);
            Enemies[0] = front;
            Enemies[1] = rear;
            var start = Cell(rear);
            Call(Find("MainGameLoopMechanic"), "NewIter");
            yield return Ready();
            AssertReserved(front, 1);
            Assert.AreEqual(1, HexDistance(start, Cell(rear)));
            Assert.AreNotEqual(3, Read(Cell(rear), "X"), "The flanker uses the free side lane");
            Assert.IsTrue((bool)Read(RouteCell(3, 2), "CanEnemyEnter"));
        }
    }
}
#endif
