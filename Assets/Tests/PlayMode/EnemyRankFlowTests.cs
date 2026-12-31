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
                Assert.IsNull(badge.Find("Tower shield"), "Equipment is baked into the new tank silhouette");
                if (key is "tank" or "brute" or "killer" or "warrior" or "archer" or "mag")
                {
                    var illustration = actor.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite;
                    int row = Array.IndexOf(new[] { "tank", "brute", "killer", "warrior", "archer", "mag" }, key);
                    Assert.AreEqual((row < 3 ? "Bulwarks" : "Raiders") + (row * 3 + rank - 1), illustration.name);
                    Assert.Greater(illustration.texture.mipmapCount, 1);
                }
                var bounds = badge.Find("Rank " + rank).GetComponent<SpriteRenderer>().bounds;
                Assert.IsFalse(badges.Any(other => bounds.Intersects(other)), "Overlapping ranks on floor " + floor);
                var body = BodyBounds(actor);
                Assert.That(body.size.y / heroHeight, Is.InRange(0.81f, 0.87f), key);
                Assert.Less(body.size.x, 1.05f);
                Assert.IsFalse(badges.Any(other => body.Intersects(other)), "Helmet under a rank on floor " + floor);
                Assert.IsFalse(bodies.Any(other => bounds.Intersects(other)), "Rank over a helmet on floor " + floor);
                var polygon = ((Component)cell).GetComponent<PolygonCollider2D>();
                Assert.IsTrue(polygon.OverlapPoint(body.center + Vector3.up * body.size.y * 0.26f), "Enemy face");
                Assert.IsTrue(polygon.OverlapPoint(bounds.center), "Enemy rank");
                bodies.Add(body);
                badges.Add(bounds);
            }
            foreach (var pair in new[] { ("archer", "Archers"), ("mag", "Mages"), ("tank", "Tanks"), ("killer", "Assassins"), ("brute", "Brutes") })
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
                if (floor is 4 or 7 or 8 or 18)
                {
                    yield return Snapshot("ranks-" + floor);
                }
                if (floor == 18)
                {
                    yield return ConcurrentHitsOnGuardian();
                }
            }
        }

        [UnityTest]
        public IEnumerator RankThreeShotsOnFloorsTwelveAndSixteenUseReleaseDamage()
        {
            yield return LoadAtHall(12);
            var passage = Read(ExpeditionState(), "Passage");
            passage.GetType().GetField("Path").SetValue(passage, Enum.Parse(GameType("HeroPath"), "Thrower"));
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Call(Hero, "PlusMaxXP", 8); // Survive all three shots, including a consecutive arrow and fireball.
            for (int floor = 12; floor <= 16; floor++)
            {
                if (floor > 12) yield return DescendWithoutCards();
                if (floor != 12 && floor != 16) continue;
                Assert.AreEqual(floor, Read(Find("MSManager"), "Floor"));
                foreach (string type in floor == 12 ? new[] { "archer" } : new[] { "archer", "mag" })
                {
                    var enemy = Enemies.Cast<Component>().First(e =>
                        Read(e, "Type").ToString() == type && (int)Read(e, "Rank") == 3);
                    var destination = LandscapeCells().First(c => (bool)Read(c, "CanEnemyEnter") &&
                        HexDistance(c, Cell(Hero)) == 2 && (bool)Call(enemy, "CanShootPlayer", c, Cell(Hero)));
                    Call(Map, "MoveToCell", Cell(enemy), destination, enemy.gameObject);
                    yield return null;
                    Assert.AreEqual(3, Read(enemy, "Damage"));
                    int Remaining() => (int)Read(Hero, "XP") + (int)Read(Read(Hero, "Build"), "Ward");
                    int before = Remaining();
                    yield return AwaitBoss(Call(enemy, "Action"));
                    Assert.AreEqual(3, before - Remaining(), $"{type} III, floor {floor}");
                }
                yield return Snapshot("volley-" + floor);
            }
        }

        [UnityTest]
        public IEnumerator ArcherFiresBeforeMovingAndAssassinCannotChargeAndHitTogether()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();

            // Work on the opening board so all six directions and the enemy factory are real.
            object At(int x, int y) => Call(Map, "GetCellWithXY", x, y);
            void Place(Component actor, int x, int y) =>
                Call(Map, "MoveToCell", Cell(actor), At(x, y), actor.gameObject);
            void Spawn(string type, int x, int y)
            {
                var types = new[] { GameType("EnemyType"), typeof(int), typeof(int) };
                Map.GetType().GetMethod("SpawnEnemyOnCell", types).Invoke(Map,
                    new[] { Enum.Parse(types[0], type), x, y });
            }
            Place((Component)Enemies[0], 10, 7);
            Assert.AreSame(At(3, 0), Cell(Hero));
            Spawn("archer", 8, 4);
            Spawn("killer", 3, 3);
            yield return null;
            var archer = Find("Archer");
            var assassin = Find("Assassin");
            // Two arrows and a dagger deal four damage before the final detour.
            Call(Hero, "PlusMaxXP", 2);
            int health = (int)Read(Hero, "XP");
            var sprite = assassin.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite;
            Assert.AreEqual("Bulwarks6", sprite.name);
            Assert.AreEqual(1, Read(assassin, "XP"));
            Assert.AreEqual(2, Read(assassin, "Damage"));
            Assert.Greater(sprite.texture.mipmapCount, 1);
            // The archer used to skip every turn outside attack range. Force a detour from there.
            Call(At(7, 4), "MakeAbyss");
            Call(At(7, 3), "MakeAbyss");
            for (int step = 0; step < 10 && !(bool)Call(archer, "CanShootPlayer", Cell(archer), Cell(Hero)); step++)
            {
                var before = Cell(archer);
                yield return AwaitBoss(Call(archer, "Action"));
                Assert.AreEqual(1, HexDistance(before, Cell(archer)), "Advance by one accessible cell");
                Assert.IsFalse((bool)Read(Cell(archer), "IsBlocked"), "Detour around the pits");
                Assert.GreaterOrEqual(HexDistance(Cell(archer), Cell(Hero)), 2, "Keep out of melee");
                Assert.AreEqual(health, Read(Hero, "XP"), "Reposition and shoot on separate turns");
            }
            Assert.IsTrue((bool)Call(archer, "CanShootPlayer", Cell(archer), Cell(Hero)));
            yield return Snapshot("archer-approach");
            int range = (int)Read(archer, "attackRange");
            int distance = Math.Min(3, range);
            int laneX = 3 + distance;
            int laneY = (distance + 1) / 2;
            if (!ReferenceEquals(Cell(archer), At(laneX, laneY)))
            {
                Place(archer, laneX, laneY);
            }
            Assert.AreEqual(distance, HexDistance(Cell(archer), Cell(Hero)));
            Assert.AreEqual(true, Call(archer, "CanShootPlayer", Cell(archer), Cell(Hero)));
            yield return AwaitBoss(Call(archer, "Action"));
            Assert.AreSame(At(laneX, laneY), Cell(archer));
            Assert.AreEqual(--health, Read(Hero, "XP"), $"Diagonal shot from {distance} cells");

            Place(archer, 4, 2);
            yield return AwaitBoss(Call(archer, "Action"));
            Assert.AreEqual(2, HexDistance(Cell(archer), Cell(Hero)), "Use an equally distant firing lane");
            Assert.IsTrue((bool)Call(archer, "CanShootPlayer", Cell(archer), Cell(Hero)));
            yield return Snapshot("archer-flank");

            Place(archer, 4, 1);
            yield return AwaitBoss(Call(archer, "Action"));
            Assert.AreSame(At(4, 1), Cell(archer), "Fire immediately even in melee");
            Assert.AreEqual(--health, Read(Hero, "XP"));

            Place(archer, 8, 4);
            var size = BodyBounds(assassin).size;
            float speed = Time.timeScale;
            Time.timeScale = 0;
            var dash = Call(assassin, "Action");
            yield return null;
            Assert.AreSame(assassin, Read(At(3, 2), "EntityInside"));
            Assert.AreSame(At(3, 3), Cell(assassin));
            Assert.AreEqual(0f, assassin.transform.Find("Enemy badge").localPosition.y, 0.001f,
                "The next cell is reserved by this assassin, not another figure below it");
            Time.timeScale = speed;
            yield return AwaitBoss(dash);
            Assert.AreSame(At(3, 1), Cell(assassin));
            Assert.IsNull(Read(At(3, 2), "EntityInside"));
            Assert.AreEqual(health, Read(Hero, "XP"), "Dash cannot also hit");
            Assert.Less(Vector3.Distance(size, BodyBounds(assassin).size), 0.001f);
            yield return Snapshot("assassin-dash");
            yield return AwaitBoss(Call(assassin, "Action"));
            health -= 2;
            Assert.AreEqual(health, Read(Hero, "XP"), "Assassin hits on the following turn");

            Place(assassin, 3, 3);
            Call(At(3, 2), "MakeAbyss");
            yield return AwaitBoss(Call(assassin, "Action"));
            Assert.AreEqual(2, HexDistance(Cell(assassin), Cell(Hero)), "Detour around the pit");
            Assert.AreEqual(health, Read(Hero, "XP"));
            yield return AwaitBoss(Call(assassin, "Action"));
            Assert.AreEqual(1, HexDistance(Cell(assassin), Cell(Hero)), "Stop when adjacent");
            Assert.AreEqual(health, Read(Hero, "XP"));
            Damage(assassin, 1);
            Assert.IsFalse(Enemies.Contains(assassin), "Assassin falls after one point of damage");

            // Block every non-melee firing cells around the hero at the bottom of the map.
            foreach (var lane in new[] { At(0, 2), At(1, 1), At(3, 3), At(5, 1), At(6, 2) })
            {
                Call(lane, "MakeAbyss");
            }
            for (int step = 0; step < 10 && HexDistance(Cell(archer), Cell(Hero)) > 3; step++)
            {
                var before = Cell(archer);
                yield return AwaitBoss(Call(archer, "Action"));
                Assert.AreEqual(1, HexDistance(before, Cell(archer)), "Advance even without a clear lane");
            }
            Assert.AreEqual(3, HexDistance(Cell(archer), Cell(Hero)));
            Assert.AreEqual(health, Read(Hero, "XP"));
        }

        [UnityTest]
        public IEnumerator BruteTelegraphsDoubleDamageAndFreeStepImmediatelyCancelsIt()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();

            object At(int x, int y) => Call(Map, "GetCellWithXY", x, y);
            var warrior = (Component)Enemies[0];
            Call(Map, "MoveToCell", Cell(warrior), At(10, 7), warrior.gameObject);
            var types = new[] { GameType("EnemyType"), typeof(int), typeof(int) };
            Map.GetType().GetMethod("SpawnEnemyOnCell", types).Invoke(Map,
                new[] { Enum.Parse(types[0], "brute"), 3, 2 });
            yield return null;
            var brute = Find("Brute");
            Call(Hero, "PlusMaxXP", 4);
            Call(Hero, "FullHeal");
            var warning = brute.transform.Find("Double strike").GetComponent<SpriteRenderer>();
            int health = (int)Read(Hero, "XP");
            var restingPosition = brute.transform.Find("Saga").localPosition;
            Assert.AreEqual(3, Read(brute, "XP"));
            Assert.IsFalse(warning.enabled);

            yield return AwaitBoss(Call(brute, "Action"));
            Assert.AreSame(At(3, 1), Cell(brute));
            Assert.AreEqual(false, Read(brute, "IsCharging"), "Movement uses the first turn");
            yield return AwaitBoss(Call(brute, "Action"));
            Assert.AreEqual(true, Read(brute, "IsCharging"));
            Assert.IsTrue(warning.enabled);
            Assert.AreEqual(health, Read(Hero, "XP"), "Charging takes the second turn");
            yield return Snapshot("brute-windup");
            Assert.Greater(warning.bounds.min.y, BodyBounds(brute).center.y + 0.24f, "Keep the face clear");

            // Check a real free move followed by a return to the same neighbour. The old swing is lost.
            Call(Read(Hero, "Build"), "Descend", false, Enum.Parse(GameType("FloorBonus"), "FreeStep"));
            Call(Read(Hero, "Build"), "ToggleDash");
            Tap(Cell(Hero));
            Tap(At(4, 0));
            yield return Ready();
            Assert.AreSame(At(4, 0), Cell(Hero));
            Assert.AreSame(At(10, 7), Cell(warrior), "The enemies did not get a turn");
            Assert.AreEqual(false, Read(brute, "IsCharging"));
            Assert.IsFalse(warning.enabled);
            Assert.AreEqual(restingPosition, brute.transform.Find("Saga").localPosition);
            Tap(At(3, 0));
            yield return Ready();
            Assert.AreSame(At(3, 0), Cell(Hero));
            Assert.AreEqual(true, Read(brute, "IsCharging"), "The brute has to charge again");
            Assert.AreEqual(health, Read(Hero, "XP"));
            yield return AwaitBoss(Call(brute, "Action"));
            Assert.AreEqual(health - 4, Read(Hero, "XP"), "Strike deals double the listed damage");
            Assert.IsFalse(warning.enabled);
            yield return AwaitBoss(Call(brute, "Action"));
            Assert.IsTrue(warning.enabled);
            Damage(brute, 3);
            Assert.IsFalse(warning.enabled, "Death clears the warning");
            Assert.IsFalse(Enemies.Contains(brute));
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
            var stackedTank = BodyBounds(tank);
            var centre = tank.transform.Find("Saga").localPosition;
            var tankSprite = tank.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite;
            Assert.AreEqual(1.02f, stackedTank.size.y, 0.001f, "Stacked tank retains full size");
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
            Assert.Less(Vector3.Distance(stackedTank.size, BodyBounds(tank).size), 0.001f);
            Assert.Less(Vector3.Distance(centre, tank.transform.Find("Saga").localPosition), 0.001f);
            Assert.AreSame(tankSprite, tank.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite);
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
