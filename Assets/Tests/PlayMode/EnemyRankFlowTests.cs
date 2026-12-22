#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static string BadgeText(Component enemy, string name)
        {
            var label = enemy.transform.Find("Enemy badge/" + name).GetComponent("TextMeshPro");
            return (string)Read(label, "text");
        }

        private static void VerifyWave(int floor)
        {
            Physics2D.SyncTransforms();
            var rules = GameType("RunFloors");
            int Count(string name) => (int)rules.GetMethod(name).Invoke(null, new object[] { floor });
            Assert.AreEqual(Count("EnemyCount"), Enemies.Count, "Floor " + floor);
            var seen = new Dictionary<string, int>();
            var occupied = new HashSet<object>();
            var badges = new List<Bounds>();
            var heroHeight = Hero.transform.Find("Saga").GetComponent<SpriteRenderer>().bounds.size.y;
            var bodies = new List<Bounds>();
            var exit = ((int, int))Read(Model, "StairPosition");
            foreach (var actor in Enemies.Cast<Component>())
            {
                var cell = Cell(actor);
                Assert.IsTrue(occupied.Add(cell), "Multiple enemies on one tile");
                Assert.AreSame(actor, Read(cell, "EntityInside"));
                Assert.IsNull(Read(cell, "Pickup"));
                Assert.AreEqual(false, Read(cell, "IsBlocked"));
                Assert.AreNotEqual(exit, ((int)Read(cell, "X"), (int)Read(cell, "Y")));
                Assert.GreaterOrEqual(HexDistance(Cell(Hero), cell), occupied.Count == 1 && floor <= 4 ? 3 : 4);

                var type = Read(actor, "Type");
                string key = type.ToString();
                seen.TryGetValue(key, out int index);
                seen[key] = index + 1;
                int rank = (int)rules.GetMethod("Rank").Invoke(null, new[] { floor, type, index });
                var stats = ((int hp, int damage))GameType("EnemyRanks").GetMethod("Stats")
                    .Invoke(null, new[] { type, rank });
                Assert.AreEqual(rank, Read(actor, "Rank"));
                Assert.AreEqual(stats.hp, Read(actor, "XP"));
                Assert.AreEqual(stats.damage, Read(actor, "Damage"));
                Assert.AreEqual(stats.hp.ToString(), BadgeText(actor, "Health"));
                Assert.AreEqual(stats.damage.ToString(), BadgeText(actor, "Damage"));

                var badge = actor.transform.Find("Enemy badge");
                Assert.IsTrue(badge.gameObject.activeInHierarchy);
                Assert.AreEqual(key == "tank", badge.Find("Tower shield") != null);
                var bounds = badge.Find("Rank " + rank).GetComponent<SpriteRenderer>().bounds;
                Assert.IsFalse(badges.Any(other => bounds.Intersects(other)), "Overlapping ranks on floor " + floor);
                var body = BodyBounds(actor);
                Assert.That(body.size.y / heroHeight, Is.InRange(0.76f, 0.87f), key);
                Assert.Less(body.size.x, 1.05f);
                Assert.IsFalse(badges.Any(other => body.Intersects(other)), "Helmet under a rank on floor " + floor);
                Assert.IsFalse(bodies.Any(other => bounds.Intersects(other)), "Rank over a helmet on floor " + floor);
                var polygon = ((Component)cell).GetComponent<PolygonCollider2D>();
                Assert.IsTrue(polygon.OverlapPoint(body.center + Vector3.up * body.size.y * 0.26f), "Enemy face");
                Assert.IsTrue(polygon.OverlapPoint(bounds.center), "Enemy rank");
                bodies.Add(body);
                badges.Add(bounds);
            }
            foreach (var pair in new[] { ("archer", "Archers"), ("mag", "Mages"), ("tank", "Tanks") })
            {
                seen.TryGetValue(pair.Item1, out int actual);
                Assert.AreEqual(Count(pair.Item2), actual, pair.Item1 + " on floor " + floor);
            }
        }

        private static Bounds BodyBounds(Component actor) =>
            actor.transform.Find("Saga").GetComponent<SpriteRenderer>().bounds;

        private static void VerifyRankOverHero(Component actor)
        {
            var plate = actor.transform.Find("Enemy badge/Rank 3").GetComponent<SpriteRenderer>().bounds;
            var hero = BodyBounds(Hero);
            Assert.Greater(plate.min.y, hero.center.y + hero.size.y * 0.32f, "Keep hero's face clear");
            var body = BodyBounds(actor);
            Assert.Greater(body.max.y - plate.max.y, 0.43f, "Keep enemy's face clear");
            var polygon = ((Component)Cell(actor)).GetComponent<PolygonCollider2D>();
            Assert.IsTrue(polygon.OverlapPoint(body.center + Vector3.up * body.size.y * 0.26f));
            Assert.IsTrue(polygon.OverlapPoint(plate.center));
        }

        [UnityTest]
        public IEnumerator EveryFloorSpawnsItsRanksAndConcurrentHitsUseArmorOnce()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();
            VerifyWave(1);
            yield return ClearWave();
            for (int floor = 2; floor < 20; floor++)
            {
                if (floor == 4)
                {
                    Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
                }
                yield return DescendWithoutCards();
                Assert.AreEqual(floor, Read(Find("MSManager"), "Floor"));
                VerifyWave(floor);
                if (floor is 4 or 7 or 18)
                {
                    yield return Snapshot("ranks-" + floor);
                }
                if (floor == 18)
                {
                    yield return ConcurrentHitsOnGuardian();
                }
            }
        }

        private static IEnumerator ConcurrentHitsOnGuardian()
        {
            var build = Read(Hero, "Build");
            Assert.AreEqual(1, Read(build, "ArmorPoints"));
            var wave = Enemies.Cast<Component>().ToArray();
            var tank = wave.Single(e => e.GetType().Name == "TankSkeleton" && (int)Read(e, "Rank") == 3);
            var warrior = wave.Single(e => e.GetType().Name == "Warrior" && (int)Read(e, "Rank") == 3);
            foreach (var enemy in wave.Where(e => e != tank && e != warrior))
            {
                Damage(enemy, 500);
            }
            yield return Ready();
            Call(Map, "MoveToCell", Cell(tank), Call(Map, "GetCellWithXY", 2, 0), tank.gameObject);
            Call(Map, "MoveToCell", Cell(warrior), Call(Map, "GetCellWithXY", 2, 1), warrior.gameObject);
            yield return null;
            var plate = warrior.transform.Find("Enemy badge/Rank 3").GetComponent<SpriteRenderer>().bounds;
            Assert.Less(BodyBounds(tank).max.y, plate.min.y);
            Click("Meele attack");
            Assert.Contains(Cell(tank), (IList)Read(Presenter, "GreenCells"));
            Assert.Contains(Cell(warrior), (IList)Read(Presenter, "GreenCells"));
            yield return Snapshot("ranks-stacked");
            Call(Map, "MoveToCell", Cell(warrior), Call(Map, "GetCellWithXY", 3, 1), warrior.gameObject);
            Call(Hero, "RedrawModeAction");
            yield return null;
            VerifyRankOverHero(warrior);
            yield return Snapshot("rank-over-hero");
            var above = Call(Map, "GetCellWithXY", 3, 2);
            if ((bool)Read(above, "CanEnemyEnter"))
            {
                Call(Map, "MoveToCell", Cell(tank), above, tank.gameObject);
                Call(Hero, "RedrawModeAction");
                yield return null;
                VerifyRankOverHero(warrior);
                var tankPlate = tank.transform.Find("Enemy badge/Rank 3").GetComponent<SpriteRenderer>().bounds;
                Assert.Less(BodyBounds(warrior).max.y, tankPlate.min.y);
                yield return Snapshot("ranks-over-hero");
                Call(Map, "MoveToCell", Cell(tank), Call(Map, "GetCellWithXY", 2, 0), tank.gameObject);
            }
            Call(Map, "MoveToCell", Cell(warrior), Call(Map, "GetCellWithXY", 4, 0), warrior.gameObject);
            Tap(Cell(Hero));
            yield return null;
            Assert.That(BodyBounds(tank).size.y, Is.InRange(1f, 1.06f), "Free space above tank");
            Assert.AreEqual(0f, warrior.transform.Find("Enemy badge").localPosition.y, 0.001f);
            int health = (int)Read(Hero, "XP");
            Click("SkipCycle");
            yield return Ready();
            Assert.AreEqual(health - 3, Read(Hero, "XP"), "Two hits of 2 against a single armor point");
            Assert.AreEqual(0, Read(build, "ArmorPoints"));
            Assert.AreEqual(1, Read(warrior, "XP"));
            Assert.AreEqual(5, Read(tank, "XP"));
            Assert.AreEqual("5", BadgeText(tank, "Health"));
            yield return Snapshot("tank-counter");

            // Repeated damage during the same flash must still update actual and displayed HP.
            Damage(tank, 1);
            Damage(tank, 2);
            Assert.AreEqual(2, Read(tank, "XP"));
            Assert.AreEqual("2", BadgeText(tank, "Health"));
            Call(Hero, "FullHeal");
            Click("SkipCycle");
            yield return Ready();
            Assert.AreEqual(health - 4, Read(Hero, "XP"), "Waiting must not regenerate armor");
            Assert.AreEqual(1, Read(tank, "XP"));
            Assert.AreEqual(1, Enemies.Count);
            Assert.IsFalse(warrior.transform.Find("Enemy badge").gameObject.activeSelf);
            Damage(tank, 1);
            Assert.IsEmpty(Enemies);
            Assert.IsFalse(tank.transform.Find("Enemy badge").gameObject.activeSelf);
            yield return Ready();
        }
    }
}
#endif
