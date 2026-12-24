#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static Component[] LandscapeCells() =>
            ((IList)Read(Map, "MapCells")).Cast<IList>().SelectMany(row => row.Cast<Component>()).ToArray();

        private static void CheckPickupSize(Component cell, float minWidth, float maxWidth)
        {
            Physics2D.SyncTransforms();
            var item = (Component)Read(cell, "Pickup");
            var sprite = item.transform.Find("Item").GetComponent<SpriteRenderer>();
            var bounds = sprite.bounds;
            var polygon = cell.GetComponent<PolygonCollider2D>();
            Assert.IsTrue(sprite.enabled);
            Assert.That(bounds.size.x, Is.InRange(minWidth, maxWidth));
            Assert.IsTrue(polygon.OverlapPoint(bounds.center));
            Assert.IsTrue(polygon.OverlapPoint(new Vector2(bounds.center.x, bounds.max.y)));
            Assert.IsTrue(polygon.OverlapPoint(new Vector2(bounds.center.x, bounds.min.y)));
            Assert.IsNull(item.GetComponentInChildren<Collider2D>());
        }

        private static IEnumerator DescendWithoutCards()
        {
            var bus = GameType("BootStrap").GetField("EventBus").GetValue(null);
            var next = GameType("NextLevel");
            bus.GetType().GetMethod("Raise").MakeGenericMethod(next)
                .Invoke(bus, new[] { Activator.CreateInstance(next) });
            yield return Ready();
        }

        private static IEnumerator ClearWave()
        {
            foreach (var target in Enemies.Cast<Component>().ToArray())
            {
                Damage(target, 500);
            }
            yield return Ready();
            Assert.IsEmpty(Enemies);
        }

        [UnityTest]
        public IEnumerator LootAndExitRemainUsableAfterTwoDiscoveriesOnClearedFloor()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return ClearWave();
            yield return DescendWithoutCards();
            var progress = Find("AchievementsManager");
            var build = Read(Hero, "Build");
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            Call(build, "TryStoreRune", Enum.Parse(GameType("FloorObject"), "Power"));
            Click("SkipCycle");
            yield return Ready();
            yield return ClearWave();
            Assert.AreEqual(1, Read(build, "ArmorPoints"));
            var exit = ((int, int))Read(Model, "StairPosition");
            var stairs = Call(Map, "GetCellWithXY", exit.Item1, exit.Item2);
            var crate = LandscapeCells().Single(c => (bool)Read(c, "HasCrate"));
            Click("Meele attack");
            Tap(crate);
            yield return Until(() => (bool)Read(progress, "IsRevealing") && !(bool)Read(Hero, "IsBusy"),
                "first reward queued after impact");
            Assert.AreEqual(1, Read(build, "ArmorPoints"));
            Assert.AreEqual(1, Read(build, "StrikeRunes"));
            var item = Read(crate, "Pickup");
            Assert.AreNotEqual("Crate", Read(item, "Kind").ToString());

            // Simulate another achievement landing before the first lock is dismissed.
            Call(progress, "AddProgress", "Kill10Range", 10f);
            string save = System.IO.File.ReadAllText(System.IO.Path.Combine(_profile, "rewards.json"));
            StringAssert.IsMatch(@"""Loot""\s*:\s*true", save);
            StringAssert.IsMatch(@"""PlayerArcher""\s*:\s*false", save);
            Tap(stairs);
            Assert.IsNull(Find("RewardCard"));
            yield return ReadDiscoveries("Руна удара", "Руна щита");
            Assert.AreSame(item, Read(crate, "Pickup"));
            Tap(Cell(Hero));
            Tap(crate);
            yield return Ready();
            Assert.AreSame(crate, Cell(Hero));
            Assert.AreEqual(2, (int)Read(build, "StrikeRunes") + (int)Read(build, "ShieldRunes"));
            Tap(stairs);
            Assert.IsNotNull(Find("RewardCard"));
        }

        [UnityTest]
        public IEnumerator BreakCrateByHitOrStepThenCollectThreeBonusesAndUnlockRocks()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();
            var progress = Find("AchievementsManager");
            var build = Read(Hero, "Build");
            bool HasReward(string name) => (bool)Call(progress, "CheckReward", name);
            int Runes() => (int)Read(build, "StrikeRunes") + (int)Read(build, "ShieldRunes");
            Assert.IsNull(Find("FloorPickup"));
            yield return ClearWave();
            yield return DescendWithoutCards();

            var start = Cell(Hero);
            var crate = LandscapeCells().Single(c => (bool)Read(c, "HasCrate"));
            Assert.AreEqual(false, Read(crate, "CanEnemyEnter"));
            Assert.AreEqual(true, Read(crate, "CanHeroEnter"));
            Assert.IsFalse(HasReward("Loot"));
            Tap(start);
            Assert.Contains(crate, (IList)Read(Presenter, "GreenCells"));
            var marker = crate.transform.Find("Step marker").GetComponent<SpriteRenderer>();
            Assert.IsTrue(marker.enabled);
            CheckPickupSize(crate, 0.8f, 0.85f);
            yield return Snapshot("crate");
            Click("Meele attack");
            Assert.Contains(crate, (IList)Read(Presenter, "GreenCells"));
            Assert.IsFalse(marker.enabled);
            Tap(crate);
            yield return Ready();
            Assert.AreSame(start, Cell(Hero));
            Assert.IsTrue(HasReward("Loot"));
            Assert.AreEqual(false, Read(crate, "HasCrate"));
            Assert.That(Read(Read(crate, "Pickup"), "Kind").ToString(), Is.EqualTo("Power").Or.EqualTo("Shield"));
            Assert.AreEqual(0, Runes());
            Assert.AreEqual(2, Enemies.Count);
            // Cover the whole hover cycle. A single frame can miss the upper edge of the hex.
            var rune = ((Component)Read(crate, "Pickup")).transform.Find("Item");
            Assert.IsNotNull(rune);
            float lowest = rune.position.y;
            float highest = lowest;
            float elapsed = 0;
            while (elapsed < 1.5f)
            {
                CheckPickupSize(crate, 0.84f, 0.86f);
                lowest = Mathf.Min(lowest, rune.position.y);
                highest = Mathf.Max(highest, rune.position.y);
                yield return null;
                elapsed += Time.deltaTime;
            }
            Assert.Greater(highest - lowest, .03f, "The rune still floats inside the cell");
            yield return Snapshot("rune");

            // Isolate collection from a shield being consumed on the enemies' very next hit.
            yield return ClearWave();
            Tap(start);
            Assert.IsTrue(marker.enabled);
            var stairs = Find("Stair").GetComponent<SpriteRenderer>();
            Assert.That(stairs.bounds.size.x, Is.InRange(0.8f, 0.85f));
            yield return Snapshot("rune-selected");
            float speed = Time.timeScale;
            Time.timeScale = 1;
            Tap(crate);
            yield return Until(() => crate.transform.Find("Loot label"), "pickup label");
            yield return new WaitForSeconds(0.18f);
            Time.timeScale = 0;
            yield return Snapshot("pickup");
            Time.timeScale = speed;
            yield return Ready();
            Assert.AreSame(crate, Cell(Hero));
            Assert.AreEqual(1, Runes());
            Assert.IsNull(Read(crate, "Pickup"));
            Assert.IsFalse(HasReward("Rocks"));
            Assert.AreEqual(1, ((IList)Read(crate, "ContainsObjects")).Count);
            yield return DescendWithoutCards();
            Assert.IsFalse(crate);
            Assert.AreEqual(1, Runes());
            Call(build, "Attack", 5, true);
            Call(build, "TakeHit", 1);
            Assert.AreEqual(0, Runes());

            yield return ClearWave();
            var pickups = LandscapeCells().Where(c => (Component)Read(c, "Pickup")).ToArray();
            Assert.AreEqual(2, pickups.Length);
            Assert.AreEqual(1, pickups.Count(c => (bool)Read(c, "HasCrate")));
            foreach (var cell in pickups)
            {
                if ((Component)Read(cell, "Pickup"))
                {
                    if (!(bool)Read(cell, "HasCrate"))
                    {
                        CheckPickupSize(cell, 0.84f, 0.86f);
                    }
                    yield return WalkTo(cell);
                }
                Assert.IsNull(Read(cell, "Pickup"));
            }
            Assert.AreEqual(2, Runes());
            Assert.IsTrue(HasReward("Rocks"));
            yield return DescendWithoutCards();
            var rocks = LandscapeCells().Where(c => (bool)Read(c, "IsRock")).ToArray();
            Assert.AreEqual(3, rocks.Length);
            foreach (var rock in rocks)
            {
                Assert.AreEqual(false, Read(rock, "CanHeroEnter"));
                Assert.AreEqual(false, Read(rock, "CanEnemyEnter"));
                Assert.IsNull(Read(rock, "EntityInside"));
                Assert.IsNull(Read(rock, "Pickup"));
            }
            Tap(Cell(Hero));
            yield return Snapshot("rocks");
            var before = Cell(Hero);
            Tap(rocks[0]);
            Assert.AreSame(before, Cell(Hero));
            Assert.AreEqual(true, Read(Hero, "CanAction"));
        }
    }
}
#endif
