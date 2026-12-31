#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator ArcherHitsThroughTwoPitsBothWaysAndPreviewMatches()
        {
            yield return OpenRouteBoard();
            PutWarrior((Component)Enemies[0], 7);
            var signature = new[] { GameType("EnemyType"), typeof(int), typeof(int) };
            Map.GetType().GetMethod("SpawnEnemyOnCell", signature).Invoke(Map,
                new[] { Enum.Parse(signature[0], "archer"), 3, 3 });
            yield return null;
            var archer = Find("Archer");
            Call(Hero, "PlusMaxXP", 6);
            Call(Hero, "FullHeal");
            int health = (int)Read(Hero, "XP");
            // Two consecutive pits require a three-cell shot regardless of the live balance.
            var range = archer.GetType().GetField("attackRange", Members);
            int previous = (int)range.GetValue(archer);
            try
            {
                range.SetValue(archer, 3);
                foreach (int side in new[] { -1, 1 })
                {
                    if (side > 0)
                    {
                        PlaceForField(RouteCell(3, 6));
                    }
                    var first = RouteCell(3, 3 + side);
                    var second = RouteCell(3, 3 + 2 * side);
                    Call(first, "MakeAbyss");
                    Call(second, "MakeAbyss");
                    Tap(Cell(archer));
                    var preview = (IList)Read(Presenter, "GreenCells");
                    CollectionAssert.DoesNotContain(preview, first);
                    CollectionAssert.DoesNotContain(preview, second);
                    CollectionAssert.Contains(preview, Cell(Hero));
                    CollectionAssert.DoesNotContain(preview, RouteCell(3, 7));
                    Assert.IsTrue((bool)Call(archer, "CanShootPlayer", Cell(archer), Cell(Hero)));
                    yield return Snapshot(side > 0 ? "archer-up" : "archer-down");
                    Call(Presenter, "ClearPlayerMove");
                    yield return AwaitBoss(FieldCall("RespondAsync", Map, archer));
                    Assert.AreSame(RouteCell(3, 3), Cell(archer));
                    health -= (int)Read(archer, "Damage");
                    Assert.AreEqual(health, Read(Hero, "XP"));
                }
            }
            finally
            {
                if (archer) range.SetValue(archer, previous);
            }
        }

        [UnityTest]
        public IEnumerator EnemyDeathReleasesTheTileBeforeDebrisSettles()
        {
            yield return OpenRouteBoard();
            var follower = (Component)Enemies[0];
            PutWarrior(follower, 2);
            var front = SpawnWarrior(3, 1);
            yield return null;
            var cell = Cell(front);
            Damage(front, 100);
            Assert.IsNull(Read(cell, "EntityInside"));
            CollectionAssert.DoesNotContain((IList)Read(cell, "ContainsObjects"), front.gameObject);
            CollectionAssert.Contains((IList)Read(Model, "WisdomCells"), (3, 1));
            Assert.AreEqual(true, Read(cell, "Hollow"));
            Assert.AreEqual(true, Read(cell, "CanEnemyEnter"));
            yield return AwaitBoss(Call(follower, "Action"));
            Assert.AreSame(cell, Cell(follower));
            AssertReserved(follower, 1);
        }

        private static Component RareAt(string type, int y)
        {
            var signature = new[] { GameType("EnemyType"), typeof(int), typeof(int) };
            Map.GetType().GetMethod("SpawnEnemyOnCell", signature).Invoke(Map,
                new[] { Enum.Parse(signature[0], type), 3, y });
            var enemy = (Component)Read(RouteCell(3, y), "EntityInside");
            Call(enemy, "MakeRare");
            return enemy;
        }

        [UnityTest]
        public IEnumerator PushKillDoesNotAdvanceTheSurvivingEnemy()
        {
            yield return OpenRouteBoard();
            var other = (Component)Enemies[0];
            PutWarrior(other, 5);
            var target = SpawnWarrior(3, 1);
            var skills = Train("Push", 2);
            Call(Hero, "RefreshStatus");
            yield return null;
            PressVisibleButton("Push");
            Tap(Cell(target));
            yield return Ready();
            Assert.IsFalse(Enemies.Contains(target));
            Assert.AreSame(RouteCell(3, 5), Cell(other));
            Assert.AreEqual(0, Call(skills, "Remaining", Enum.Parse(GameType("Feat"), "Push")));
            Assert.IsTrue((bool)Read(Hero, "CanAction"));
        }

        [UnityTest]
        public IEnumerator PushPreservesTheTurnAndSavesTheNewPositionAndCharge()
        {
            yield return OpenRouteBoard();
            var foe = (Component)Enemies[0];
            PutWarrior(foe, 1);
            foe.GetType().GetField("_xp", Members).SetValue(foe, 20);
            var push = Enum.Parse(GameType("Feat"), "Push");
            var skills = Train("Push", 4);
            var build = Read(Hero, "Build");
            var speed = Read(Call(Hero, "CaptureTurn"), "SpeedRemaining");
            Call(build, "Empower", 3, 10);
            Call(Hero, "RefreshStatus");
            yield return null;
            PressVisibleButton("Push");
            Tap(Cell(foe));
            yield return Ready();
            Assert.AreSame(RouteCell(3, 3), Cell(foe));
            Assert.AreEqual(20 - Math.Max(1, (int)Read(Hero, "XP") / 2), Read(foe, "XP"));
            Assert.AreEqual(1, Call(skills, "Remaining", push));
            Assert.AreEqual(3, Read(build, "EmpoweredTurns"));
            Assert.AreEqual(speed, Read(Call(Hero, "CaptureTurn"), "SpeedRemaining"));
            yield return ReopenTurn(true);
            yield return Ready();
            var loaded = Read(Hero, "Build");
            Assert.AreSame(RouteCell(3, 3), Cell((Component)Enemies[0]));
            Assert.AreEqual(1, Call(Read(loaded, "Skills"), "Remaining", push));
            Assert.AreEqual(3, Read(loaded, "EmpoweredTurns"));
            Assert.AreEqual(speed, Read(Call(Hero, "CaptureTurn"), "SpeedRemaining"));
            Click("Step");
            Tap(RouteCell(3, 1));
            yield return Ready();
            Assert.AreSame(RouteCell(3, 1), Cell(Hero));
            Assert.AreSame(RouteCell(3, 2), Cell((Component)Enemies[0]));
            Assert.AreEqual(2, Read(loaded, "EmpoweredTurns"));
        }

        [UnityTest]
        public IEnumerator PushDropsArmouredEnemyIntoSecondPitAndPaysOnce()
        {
            yield return OpenRouteBoard();
            PutWarrior((Component)Enemies[0], 7);
            var foe = RareAt("tank", 1);
            var pit = RouteCell(3, 3);
            Call(pit, "MakeAbyss");
            var skills = Train("Push", 3);
            Call(Hero, "RefreshStatus");
            yield return null;
            int gold = (int)ExpeditionValue("Gold");
            int bounty = (int)GameType("EnemyRanks").GetMethod("Gold")
                .Invoke(null, new[] { Read(foe, "Type"), Read(foe, "Rank") });
            int multiplier = (int)GameType("DataBook").GetMethod("Int").Invoke(null, new object[] { "gold.rare", 2 });
            PressVisibleButton("Push");
            Tap(Cell(foe));
            yield return Ready();
            Assert.AreEqual(false, Read(foe, "IsAlife"));
            Assert.IsFalse(Enemies.Contains(foe));
            Assert.AreSame(RouteCell(3, 7), Cell((Component)Enemies[0]));
            Assert.AreEqual(gold + bounty * multiplier * 80 / 100, ExpeditionValue("Gold"));
            Assert.AreEqual(1, Call(skills, "Remaining", Enum.Parse(GameType("Feat"), "Push")));
            Assert.IsNull(Read(RouteCell(3, 1), "EntityInside"));
            Assert.IsNull(Read(RouteCell(3, 2), "EntityInside"));
            Assert.IsNull(Read(pit, "EntityInside"));
            Assert.AreEqual(true, Read(pit, "IsAbyss"));
        }

        [UnityTest]
        public IEnumerator RareBrutePushesOnArrivalAndKeepsChargeUntilOneHit()
        {
            yield return OpenRouteBoard();
            PutWarrior((Component)Enemies[0], 7);
            PlaceForField(RouteCell(3, 3));
            var brute = RareAt("brute", 1);
            Call(Hero, "PlusMaxXP", 10);
            Call(Hero, "FullHeal");
            yield return null;
            int health = (int)Read(Hero, "XP");
            Call(Find("MainGameLoopMechanic"), "NewIter");
            yield return Ready();
            Assert.AreSame(RouteCell(3, 2), Cell(brute));
            Assert.AreSame(RouteCell(3, 4), Cell(Hero));
            Assert.IsNull(Read(RouteCell(3, 3), "EntityInside"));
            Assert.AreSame(Cell(Hero), Call(Map, "GetPlayerCell"));
            Assert.AreEqual(true, Read(brute, "IsCharging"));
            Assert.AreEqual(health, Read(Hero, "XP"));
            yield return Snapshot("rare-brute-push");
            PlaceForField(RouteCell(3, 5));
            for (int step = 0; step < 2; step++)
            {
                yield return AwaitBoss(Call(brute, "Action"));
                Assert.AreEqual(true, Read(brute, "IsCharging"));
                Assert.AreEqual(health, Read(Hero, "XP"));
            }
            Assert.AreSame(RouteCell(3, 4), Cell(brute));
            yield return AwaitBoss(Call(brute, "Action"));
            Assert.AreEqual(false, Read(brute, "IsCharging"));
            Assert.AreEqual(health - 2 * (int)Read(brute, "Damage"), Read(Hero, "XP"));
            Assert.AreSame(RouteCell(3, 5), Cell(Hero));
            yield return AwaitBoss(Call(brute, "Action"));
            Assert.AreEqual(true, Read(brute, "IsCharging"));
            Assert.AreEqual(health - 2 * (int)Read(brute, "Damage"), Read(Hero, "XP"));
        }

        [UnityTest]
        public IEnumerator RareBrutePitUsesCheatDeathThenRevivalOnOriginalCell()
        {
            yield return OpenRouteBoard();
            PutWarrior((Component)Enemies[0], 7);
            var safe = RouteCell(3, 2);
            PlaceForField(safe);
            var pit = RouteCell(3, 3);
            Call(pit, "MakeAbyss");
            var brute = RareAt("brute", 1);
            var skills = Train("CheatDeath");
            var build = Read(Hero, "Build");
            // На первом этаже предел синих сердец равен трём. Для удара ×2 нужно хотя бы четыре.
            Call(Hero, "PlusMaxXP", 7);
            Call(Hero, "FullHeal");
            Call(build, "AddArmor", 10);
            int ward = (int)Read(build, "Ward");
            // Сначала закрываем первый урок брони. Иначе он останется поверх боя до возрождения.
            yield return null;
            yield return Ready();
            var hook = GameType("YandexGameBridge").GetField("TestVideo", BindingFlags.Static | BindingFlags.NonPublic);
            Action<bool> reply = null;
            hook.SetValue(null, (Action<Action<bool>>)(callback => reply = callback));
            try
            {
                yield return AwaitBoss(Call(brute, "Action"));
                Assert.AreEqual(1, Read(Hero, "XP"));
                Assert.AreEqual(true, Read(skills, "Rescued"));
                Assert.AreEqual(ward, Read(build, "Ward"), "Falling bypasses the blue hearts");
                Assert.AreSame(safe, Cell(Hero));
                Assert.AreEqual(true, Read(brute, "IsCharging"));
                Call(build, "EndTurn");
                yield return AwaitBoss(Call(brute, "Action"));
                Assert.AreEqual(1, Read(Hero, "XP"), "The saved hero still has armour for a normal hit");
                Assert.AreEqual(ward - 2 * (int)Read(brute, "Damage"), Read(build, "Ward"));
                Assert.AreEqual(false, Read(brute, "IsCharging"));
                yield return AwaitBoss(Call(brute, "Action"));
                yield return Until(() => CanPress("Revive"), "pit revival offered");
                Click("Revive");
                reply(true);
                yield return Ready();
                Assert.AreSame(safe, Cell(Hero));
                Assert.AreSame(safe, Call(Map, "GetPlayerCell"));
                Assert.AreSame(Hero, Read(safe, "EntityInside"));
                Assert.IsNull(Read(pit, "EntityInside"));
                Assert.AreEqual(true, Read(pit, "IsAbyss"));
                Assert.AreEqual(Read(Hero, "MaxHealth"), Read(Hero, "XP"));
                Assert.AreEqual(true, Read(ExpeditionState(), "Revived"));
                Assert.AreEqual(true, Read(brute, "IsCharging"));
            }
            finally
            {
                hook.SetValue(null, null);
            }
        }

        [UnityTest]
        public IEnumerator FieldSnapshotRestoresRareBruteDamageAndPendingSwing()
        {
            yield return OpenRouteBoard();
            PutWarrior((Component)Enemies[0], 7);
            Call(Hero, "PlusMaxXP", 12);
            Call(Hero, "FullHeal");
            var type = GameType("EnemySnapshot");
            var saved = Activator.CreateInstance(type);
            void Set(string key, object value) => type.GetField(key).SetValue(saved, value);
            Set("Cell", Read(RouteCell(3, 1), "Number"));
            Set("Type", Enum.Parse(GameType("EnemyType"), "brute"));
            Set("Rank", 2);
            Set("Rare", true);
            Set("Health", 2);
            Set("FullHealth", 7);
            Set("Damage", 3);
            Set("Charging", true);
            Set("Spent", true);
            Set("Intercepted", true);
            var roundTrip = JsonUtility.FromJson(JsonUtility.ToJson(saved), type);
            var brute = (Component)Call(roundTrip, "Spawn", Map, null);
            yield return null;
            Assert.IsTrue(brute.transform.Find("Double strike").GetComponent<SpriteRenderer>().enabled);
            Assert.IsTrue(brute.transform.Find("Rare"));
            var now = type.GetMethod("Capture", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { brute });
            foreach (var key in new[] { "Type", "Cell", "Rank", "Rare", "Health", "FullHealth", "Damage",
                "Charging", "Spent", "Intercepted" })
            {
                Assert.AreEqual(Read(saved, key), Read(now, key), key);
            }
            int health = (int)Read(Hero, "XP");
            yield return AwaitBoss(Call(brute, "Action"));
            Assert.AreEqual(health - 6, Read(Hero, "XP"));
            Assert.AreEqual(false, Read(brute, "IsCharging"));
        }

        [UnityTest]
        public IEnumerator FieldSnapshotRestoresBossWarningBetweenRams()
        {
            yield return LoadAtHall(50);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            var boss = Enemies[0];
            yield return HurtBoss(boss, 95);
            yield return EnterPhase(boss, "KillerStage");
            int[] Warning() => (int[])Read(Read(Enemies[0], "Turn"), "Zone");
            Assert.IsNotEmpty(Warning());
            PlaceForField(RouteCell(9, 6));
            yield return AwaitBoss(Call(boss, "Action"));
            var warning = Warning();
            Assert.IsNotEmpty(warning);
            Assert.AreEqual(2, Read(Read(boss, "Turn"), "Strike"));
            PlaceForField(RouteCell(1, 1));
            yield return ReopenTurn();
            CollectionAssert.AreEqual(warning, Warning());
            Assert.AreEqual(5, Read(Read(Enemies[0], "Turn"), "Damage"));
            Assert.AreEqual(2, Read(Read(Enemies[0], "Turn"), "Strike"));
            var health = Read(Hero, "XP");
            yield return AwaitBoss(Call(Enemies[0], "Action"));
            Assert.IsEmpty(Warning());
            Assert.AreEqual(health, Read(Hero, "XP"));
            Assert.AreEqual(2, Read(Read(Enemies[0], "Turn"), "Ordinary"));
        }

        [UnityTest]
        public IEnumerator FieldSnapshotRestoresHoundLane()
        {
            yield return PartyBoard();
            yield return Meet(1);
            var dog = Find("ChainHound");
            var near = LandscapeCells().First(c => HexDistance(Cell(Hero), c) == 3 && (bool)Read(c, "CanEnemyEnter"));
            Call(Map, "MoveToCell", Cell(dog), near, dog.gameObject);
            yield return AwaitBoss(Call(dog, "Action"));
            Assert.IsTrue((bool)Read(dog, "IsCharging"));
            int[] Threats() => LandscapeCells().Select(c => (int)Call(dog, "Threat", c)).ToArray();
            int[] before = Threats();
            PlaceForField(LandscapeCells().First(c => HexDistance(Cell(Hero), c) == 2 &&
                (int)Call(dog, "Threat", c) == 0 && (bool)Read(c, "CanHeroEnter")));
            yield return ReopenTurn();
            dog = Find("ChainHound");
            Assert.IsTrue((bool)Read(dog, "IsCharging"));
            CollectionAssert.AreEqual(before, Threats());
            var health = Read(Hero, "XP");
            yield return AwaitBoss(Call(dog, "Action"));
            Assert.IsFalse((bool)Read(dog, "IsCharging"));
            Assert.AreEqual(health, Read(Hero, "XP"));
        }

        [UnityTest]
        public IEnumerator FieldChainDropsOnMeleeContact() => StrikeChain(false, false);

        [UnityTest]
        public IEnumerator FieldChainDropsOnAxeThrow() => StrikeChain(true, false);

        [UnityTest]
        public IEnumerator FieldChainDropsOnBowShot() => StrikeChain(true, true);

        private static object RestoreChain(object chain, params object[] danger)
        {
            var type = GameType("FieldSnapshot");
            var saved = Activator.CreateInstance(type);
            type.GetField("Chain").SetValue(saved, Read(chain, "Number"));
            type.GetField("Danger").SetValue(saved, danger.Select(c => (int)Read(c, "Number")).ToArray());
            type.GetField("HornResponses").SetValue(saved, 2);
            FieldCall("RestoreFloor", Map, JsonUtility.FromJson(JsonUtility.ToJson(saved), type));
            return Read(Map, "Events");
        }

        [UnityTest]
        public IEnumerator FieldChainScalesOnFloor102AndCreditsOnlyItsKill()
        {
            const int damage = 7;
            yield return LoadEndlessFloor(102, 10, 30, "Thrower");
            var warriors = Enemies.Cast<Component>().Where(e => Read(e, "Type").ToString() == "warrior")
                .Take(2).ToArray();
            Assert.AreEqual(2, warriors.Length);
            var open = LandscapeCells().Where(c => (bool)Read(c, "CanEnemyEnter")).ToArray();
            var center = open.First(c => open.Count(other => HexDistance(c, other) == 1) >= 4);
            var neighbors = open.Where(c => HexDistance(center, c) == 1).Take(4).ToArray();
            var chain = neighbors[2];
            PlaceForField(center);
            for (int i = 0; i < warriors.Length; i++)
            {
                Call(Map, "MoveToCell", Cell(warriors[i]), neighbors[i], warriors[i].gameObject);
            }
            int health = (int)Read(warriors[0], "XP");
            Assert.Greater(health, damage);
            int wound = (int)Read(warriors[1], "XP") - damage;
            yield return AwaitBoss(warriors[1].GetType().GetMethod("GetDamage", new[] { typeof(int) })
                .Invoke(warriors[1], new object[] { wound }));
            var ally = GameType("AllyUnit").GetMethod("Place", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { Map, neighbors[3], 0, false });
            int allyHealth = (int)Read(ally, "XP");
            int guard = (int)Read(ally, "Guard");
            Assert.That(guard, Is.InRange(1, damage - 1));
            var field = RestoreChain(chain, neighbors[0], neighbors[1], center, neighbors[3]);
            var build = Read(Hero, "Build");
            int Hearts() => (int)Read(Hero, "XP") + (int)Read(build, "Ward");
            int before = Hearts();
            Tap(Cell(Hero));
            Tap(chain);
            StringAssert.EndsWith(damage.ToString(), TalentLabel(chain.transform, "Loot label/Bonus"));
            yield return Snapshot("chain-floor102");
            yield return AwaitBoss(Call(field, "CutAsync"));

            Assert.AreEqual(health - damage, Read(warriors[0], "XP"));
            Assert.IsFalse(Enemies.Contains(warriors[1]));
            Assert.AreEqual(0, Read(ally, "Guard"));
            Assert.AreEqual(allyHealth - damage + guard, Read(ally, "XP"));
            Assert.AreEqual(before - damage + 1, Hearts(), "The hero is hit before the endless kill restores one heart");
            Assert.AreEqual(ShopSetting("gold.lamp") * ShopSetting("gold.runPercent") / 100,
                Read(Read(ExpeditionState(), "Income"), "Lamp"));
            Assert.IsNull(Read(field, "LampTarget"));
        }

        private IEnumerator StrikeChain(bool ranged, bool archer)
        {
            yield return LoadDamageHero(archer
                ? @"{""Kill10Range"":10,""FirstBlood"":1,""ArcherKnife"":5}"
                : @"{""Stage4"":1,""FirstBlood"":1}", archer);
            var victim = (Component)Enemies[0];
            int distance = ranged ? 2 : 1;
            PutWarrior(victim, distance + 1);
            victim.GetType().GetField("_xp", Members).SetValue(victim, 10);
            var chain = RouteCell(3, distance);
            var danger = Cell(victim);
            var field = RestoreChain(chain, danger);
            Assert.AreEqual(Color.red, Read(danger, "ColorNow"));
            Tap(Cell(Hero));
            Tap(chain);
            Assert.AreEqual(true, Read(chain, "Fixture"), "Walking cannot cut the chain");
            var hint = ((Component)chain).transform.Find("Loot label");
            Assert.IsTrue(hint);
            var position = hint.position;
            foreach (var actor in new[] { victim, Hero })
            {
                var distanceToHint = actor.transform.position - position;
                Assert.IsTrue(Mathf.Abs(distanceToHint.x) > 2.4f || Mathf.Abs(distanceToHint.y) > 1.15f,
                    "The chain hint should leave the hero and the target visible");
            }
            var build = Read(Hero, "Build");
            int arrows = (int)Read(build, "Arrows");
            Click(ranged ? "RangeAttack" : "Meele attack");
            CollectionAssert.Contains((IList)Read(Presenter, "GreenCells"), chain);
            yield return Snapshot(archer ? "chain-arrow" : ranged ? "chain-axe" : "chain-melee");
            Tap(chain);
            yield return Ready();
            Assert.IsNull(Read(field, "_chain"));
            Assert.AreEqual(false, Read(chain, "Fixture"));
            Assert.AreEqual(Read(danger, "DefaultColor"), Read(danger, "ColorNow"));
            Assert.AreEqual(8, Read(victim, "XP"));
            Assert.AreEqual(1, Read(field, "_hornResponses"), "One hit consumes one response");
            Assert.AreEqual(archer ? arrows - 1 : arrows, Read(build, "Arrows"));
            if (ranged && !archer)
            {
                Assert.AreEqual(false, Read(Read(Hero, "Model"), "IsHaveWeapon"));
                Assert.IsTrue(((Component)chain).GetComponentInChildren(GameType("AxeThrow")));
                CollectionAssert.DoesNotContain((IList)Read(Model, "WisdomCells"), (3, distance));
            }
            var consumed = Call(field, "Capture");
            Assert.AreEqual(0, Read(consumed, "Chain"));
            CollectionAssert.IsEmpty((IList)Read(consumed, "Danger"));
            Assert.AreEqual(1, Read(consumed, "HornResponses"));
        }
    }
}
#endif
