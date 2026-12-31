#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static IEnumerator HurtBoss(object boss, int damage) => AwaitBoss(
            boss.GetType().GetMethod("GetDamage", new[] { typeof(int) }).Invoke(boss, new object[] { damage }));

        private IEnumerator LoadBossArena(int floor, string path = "Guardian", int attack = 1)
        {
            if (path is "Sniper" or "Scout") EnableFutureArcher();
            yield return LoadAtHall(floor);
            var passage = Read(ExpeditionState(), "Passage");
            passage.GetType().GetField("Path").SetValue(passage, System.Enum.Parse(GameType("HeroPath"), path));
            passage.GetType().GetField("Attack").SetValue(passage, attack);
            passage.GetType().GetField("Archer").SetValue(passage, path is "Sniper" or "Scout");
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
        }

        private static IEnumerator BossResponse() => AwaitBoss(Call(Enemies[0], "Action"));
        private static object NextBoss => Read(Enemies[0], "Turn");
        private static string NextAttack => Read(NextBoss, "Step").ToString();
        private static int[] AttackCells => (int[])Read(NextBoss, "Zone");

        private static IEnumerator ResumeWarning()
        {
            string expected = JsonUtility.ToJson(NextBoss);
            int health = (int)Read(Hero, "XP");
            yield return ReopenTurn();
            Assert.AreEqual(expected, JsonUtility.ToJson(NextBoss));
            Assert.AreEqual(health, Read(Hero, "XP"));
        }

        [UnityTest]
        public IEnumerator GatekeeperMissCostsOneShieldAndPursuesWithoutAttacking()
        {
            yield return LoadBossArena(20);
            yield return HurtBoss(Enemies[0], 19);
            Assert.AreEqual(36, Read(Enemies[0], "XP"));
            yield return BossResponse();
            Assert.AreEqual("Shield", NextAttack);
            int original = (int)Read(Cell(Hero), "Number");
            PlaceForField(RouteCell(4, 1));
            yield return ReopenTurn();
            CollectionAssert.AreEqual(new[] { original }, AttackCells);
            var position = Cell(Enemies[0]);
            var hp = Read(Hero, "XP");
            yield return BossResponse();
            Assert.AreEqual(1, Read(Enemies[0], "Armor"));
            Assert.AreNotSame(position, Cell(Enemies[0]));
            Assert.AreEqual(hp, Read(Hero, "XP"));
            Assert.AreEqual("Pursue", NextAttack);
            yield return HurtBoss(Enemies[0], 80);
            Assert.AreEqual(36, Read(Enemies[0], "XP"));
            yield return HurtBoss(Enemies[0], 21);
            yield return BossResponse();
            Assert.AreEqual("Fury", NextAttack);
        }

        [UnityTest]
        public IEnumerator JarlBreaksIceAndPreservesSpentPlatesAfterLoading()
        {
            yield return LoadBossArena(50);
            var jarl = (Component)Enemies[0];
            Call(Map, "MoveToCell", Cell(jarl), RouteCell(5, 3), jarl.gameObject);
            PlaceForField(RouteCell(3, 1));
            yield return BossResponse();
            Assert.AreEqual("Ram", NextAttack);
            Assert.AreEqual(Read(RouteCell(2, 1), "Number"), AttackCells.Last());
            PlaceForField(RouteCell(3, 2));
            yield return BossResponse();
            Assert.AreEqual(115, Read(jarl, "XP"));
            Assert.AreSame(RouteCell(3, 1), Cell(jarl));
            Assert.IsTrue((bool)Read(RouteCell(2, 1), "CanEnemyEnter"));
            yield return HurtBoss(jarl, 25);
            Assert.AreEqual(4, Read(jarl, "Armor"));
            yield return BossResponse();
            Assert.AreEqual(Read(RouteCell(3, 3), "Number"), AttackCells.Last());
            PlaceForField(RouteCell(4, 2));
            yield return BossResponse();
            Assert.AreEqual(1, Read(jarl, "Armor"));
            Assert.AreEqual(90, Read(jarl, "XP"));
            yield return ReopenTurn();
            Assert.AreEqual(1, Read(Enemies[0], "Armor"));
            Assert.IsTrue((bool)Read(RouteCell(3, 3), "CanEnemyEnter"));
            Assert.AreEqual(86, LandscapeCells().Count(cell => !(bool)Read(cell, "IsBlocked")));
        }

        [UnityTest]
        public IEnumerator RootedJarlKeepsOldPowerAcrossPhaseChangeAndCannotBreakIce()
        {
            yield return LoadBossArena(50);
            var jarl = (Component)Enemies[0];
            Call(Map, "MoveToCell", Cell(jarl), RouteCell(5, 3), jarl.gameObject);
            PlaceForField(RouteCell(3, 1));
            yield return BossResponse();
            var lane = AttackCells;
            yield return HurtBoss(jarl, 56);
            Assert.AreEqual(3, Read(NextBoss, "Damage"));
            CollectionAssert.AreEqual(lane, AttackCells);
            PlaceForField(RouteCell(3, 2));
            GameType("Enemy").GetField("Rooted", Members).SetValue(jarl, true);
            yield return BossResponse();
            Assert.AreSame(RouteCell(5, 3), Cell(jarl));
            Assert.AreEqual(4, Read(jarl, "Armor"));
            Assert.AreEqual(true, Read(RouteCell(2, 1), "IsBlocked"));
            yield return BossResponse();
            Assert.AreEqual(4, Read(NextBoss, "Damage"));
        }

        [UnityTest]
        public IEnumerator LordFallsIntoEmbersThenRotatesHisCrown()
        {
            yield return LoadBossArena(100);
            yield return HurtBoss(Enemies[0], 120);
            PlaceForField(RouteCell(4, 4));
            yield return BossResponse();
            Assert.AreEqual("Strip", NextAttack);
            CollectionAssert.AreEquivalent(new[] { 3, 4, 5 }.Select(y => (int)Read(RouteCell(4, y), "Number")), AttackCells);
            PlaceForField(RouteCell(3, 4));
            yield return BossResponse();
            Assert.AreEqual("Ember", NextAttack);
            PlaceForField(RouteCell(4, 4));
            yield return BossResponse();
            Assert.AreEqual("Jump", NextAttack);
            PlaceForField(RouteCell(5, 3));
            yield return ReopenTurn();
            yield return BossResponse();
            Assert.AreSame(RouteCell(4, 4), Cell(Enemies[0]));
            Assert.AreEqual(215, Read(Enemies[0], "XP"));
            Assert.AreEqual("Crown", NextAttack);
            yield return BossResponse();
            Assert.AreEqual("Rays", NextAttack);
            yield return ResumeWarning();
            int axis = (int)Read(NextBoss, "Axis");
            PlaceForField(RouteCell(5, 4));
            yield return BossResponse();
            Assert.AreEqual("Rotate", NextAttack);
            Assert.AreEqual(axis ^ 1, Read(NextBoss, "Axis"));
            yield return ResumeWarning();
            PlaceForField(RouteCell(4, 5));
            yield return BossResponse();
            Assert.AreEqual("Start", NextAttack);
        }

        [UnityTest]
        public IEnumerator SplitKeepsRemainderAndOnePendingWaveAfterAxeDeath()
        {
            yield return LoadBossArena(100);
            yield return HurtBoss(Enemies[0], 292);
            yield return BossResponse();
            Assert.AreEqual("Strip", NextAttack);
            yield return HurtBoss(Enemies[0], 15);
            Assert.AreEqual(2, Enemies.Count);
            var axe = Enemies[0];
            var crown = Enemies[1];
            Assert.AreEqual("axe", Read(axe, "Role"));
            Assert.AreEqual("crown", Read(crown, "Role"));
            Assert.AreEqual(27, Read(axe, "XP"));
            Assert.AreEqual(26, Read(crown, "XP"));
            Assert.AreEqual("Start", NextAttack);
            yield return AwaitBoss(Call(crown, "Action"));
            Assert.AreEqual("Start", NextAttack, "The second piece must not take its own turn");
            yield return BossResponse();
            PlaceForField(RouteCell(1, 4));
            yield return BossResponse();
            yield return BossResponse();
            Assert.AreEqual("Rays", NextAttack);
            Assert.IsNotEmpty((int[])Read(NextBoss, "Echo"));
            var rays = AttackCells;
            yield return Snapshot("lord-echo-rays");
            yield return HurtBoss(axe, 27);
            Assert.AreEqual(1, Enemies.Count);
            Assert.AreSame(crown, Enemies[0]);
            Assert.AreEqual(false, Read(axe, "IsFinalDeath"));
            Assert.AreEqual(false, GameType("MSManager").GetField("MapHollow").GetValue(null));
            yield return ReopenTurn();
            Assert.AreEqual(1, Enemies.Count);
            Assert.AreEqual("crown", Read(Enemies[0], "Role"));
            CollectionAssert.AreEqual(rays, AttackCells);
            Assert.IsEmpty((int[])Read(NextBoss, "Echo"));
            yield return BossResponse();
            Assert.AreEqual("Rotate", NextAttack);
        }

        [UnityTest]
        public IEnumerator LastHitPointCreatesOnlyAnAxe()
        {
            yield return LoadBossArena(100);
            yield return HurtBoss(Enemies[0], 359);
            Assert.AreEqual(1, Enemies.Count);
            Assert.AreEqual(1, Read(Enemies[0], "XP"));
            Assert.AreEqual(30, Read(Enemies[0], "HealthLimit"));
            Assert.AreEqual("axe", Read(Enemies[0], "Role"));
            yield return BossResponse();
            Assert.AreEqual("Strip", NextAttack);
        }

        [UnityTest]
        public IEnumerator LordPursuitKeepsAimAfterBlocksAndNeverRepeatsEcho()
        {
            yield return LoadBossArena(100);
            PlaceForField(RouteCell(4, 4));
            yield return BossResponse();
            yield return ResumeWarning();
            PlaceForField(RouteCell(3, 4));
            yield return BossResponse();
            PlaceForField(RouteCell(4, 4));
            yield return BossResponse();
            int health = (int)Read(Hero, "XP");
            int shields = (int)Read(Read(Hero, "Build"), "ArmorPoints");
            for (int i = 1; i <= 2; i++)
            {
                GameType("Enemy").GetField("Rooted", Members).SetValue(Enemies[0], true);
                yield return BossResponse();
                Assert.AreEqual(true, Read(NextBoss, "Chase"));
                Assert.AreEqual("Jump", NextAttack);
                Assert.AreEqual(Read(Cell(Hero), "Number"), Read(NextBoss, "Target"));
                Assert.IsEmpty((int[])Read(NextBoss, "Echo"));
                Assert.AreEqual(shields - i, Read(Read(Hero, "Build"), "ArmorPoints"));
                Assert.AreEqual(health, Read(Hero, "XP"));
                Assert.AreSame(RouteCell(5, 4), Cell(Enemies[0]));
                yield return ResumeWarning();
            }
            PlaceForField(RouteCell(5, 3));
            yield return BossResponse();
            Assert.AreEqual("Start", NextAttack);
            Assert.AreEqual(360, Read(Enemies[0], "XP"));
        }

        private static IEnumerator BaitLord()
        {
            PlaceForField(RouteCell(4, 4));
            yield return BossResponse();
            PlaceForField(RouteCell(3, 4));
            yield return BossResponse();
            Assert.AreEqual("Strip", NextAttack);
            Assert.AreEqual(2, Read(NextBoss, "Strike"));
            Assert.AreNotEqual(0, Read(NextBoss, "Axis"));
            yield return ResumeWarning();
            PlaceForField(RouteCell(4, 4));
            yield return BossResponse();
            Assert.AreEqual("Ember", NextAttack);
            yield return BossResponse();
            Assert.AreEqual("Jump", NextAttack);
            PlaceForField(RouteCell(5, 3));
        }

        [UnityTest]
        public IEnumerator LordTrapSplitsAtSixtyAndSavesBothParts()
        {
            yield return LoadBossArena(100, "Sniper");
            yield return HurtBoss(Enemies[0], 275);
            yield return BaitLord();
            yield return BossResponse();
            Assert.AreEqual(2, Enemies.Count);
            Assert.AreEqual(30, Read(Enemies[0], "XP"));
            Assert.AreEqual(30, Read(Enemies[1], "XP"));
            Assert.AreSame(RouteCell(4, 4), Cell(Enemies[0]));
            Assert.AreEqual("Start", NextAttack);
            yield return BossResponse();
            yield return ResumeWarning();
            Assert.AreSame(Read(Enemies[0], "Turn"), Read(Enemies[1], "Turn"));
        }

        [UnityTest]
        public IEnumerator LordInterceptionCancelsOldTrapAfterSplit()
        {
            yield return LoadBossArena(100, "Scout");
            yield return HurtBoss(Enemies[0], 299);
            yield return BaitLord();
            Train("Intercept");
            yield return BossResponse();
            Assert.AreEqual(2, Enemies.Count);
            Assert.Greater(Enemies.Cast<object>().Sum(e => (int)Read(e, "XP")), 50);
            Assert.AreEqual("Start", NextAttack);
            Assert.IsEmpty(AttackCells);
        }

        [UnityTest]
        public IEnumerator LordCounterCancelsSecondStripOnSplit()
        {
            yield return LoadBossArena(100);
            yield return HurtBoss(Enemies[0], 299);
            var build = Read(Hero, "Build");
            build.GetType().GetProperty("ArmorPoints").SetValue(build, 0);
            build.GetType().GetProperty("Ward").SetValue(build, 0);
            yield return BossResponse();
            yield return BossResponse();
            Assert.AreEqual(2, Enemies.Count);
            Assert.AreEqual(61 - (int)Read(build, "Reflection"), Enemies.Cast<object>().Sum(e => (int)Read(e, "XP")));
            Assert.AreEqual("Start", NextAttack);
            Assert.IsEmpty(AttackCells);
        }

        [UnityTest]
        public IEnumerator LordCounterCancelsRayRotationOnSplit() => CounterOnFirstRay(false);

        [UnityTest]
        public IEnumerator LordCounterCancelsRestoredRayRotationOnSplit() => CounterOnFirstRay(true);

        private static void CheckVisibleAttacks()
        {
            var visible = Enemies.Cast<object>()
                .SelectMany(actor => ((IList)Read(Read(actor, "Motion"), "_signals")).Cast<object>())
                .Where(signal => (bool)Read(signal, "Visible")).ToList();
            foreach (var signal in visible)
            {
                var number = (Component)Read(Read(signal, "Mark"), "_number");
                Assert.IsTrue(number.gameObject.activeInHierarchy);
                Assert.AreEqual(Read(signal, "Damage").ToString(), Read(number, "text"));
            }
            var advertised = visible.Select(signal => (int)Read(Read(signal, "Cell"), "Number"));
            CollectionAssert.AreEquivalent(AttackCells.Union((int[])Read(NextBoss, "Echo")), advertised);
        }

        private IEnumerator CounterOnFirstRay(bool restore)
        {
            yield return LoadBossArena(100, attack: 0);
            yield return HurtBoss(Enemies[0], 298);
            PlaceForField(RouteCell(5, 3));
            var build = Read(Hero, "Build");
            for (int i = (int)Read(build, "ArmorPoints"); i > 0; i--) Damage(Hero, 1);
            build.GetType().GetProperty("Ward").SetValue(build, 0);
            Call(Hero, "RefreshStatus");
            // Start immediately before the first telegraph rather than scripting the rays.
            NextBoss.GetType().GetField("Step").SetValue(NextBoss, System.Enum.Parse(GameType("BossStep"), "Crown"));
            yield return BossResponse();
            if (restore) yield return ResumeWarning();
            Assert.AreEqual("Rays", NextAttack);
            Assert.Contains(Read(Cell(Hero), "Number"), AttackCells);
            Assert.AreEqual(62, Read(Enemies[0], "XP"));
            Assert.IsNotNull(Find("GuardianShield"));
            build = Read(Hero, "Build");
            Assert.AreEqual(0, Read(build, "ArmorPoints"));
            Assert.AreEqual(0, Read(build, "Ward"));
            Assert.AreEqual(2, Read(build, "Reflection"));
            CheckVisibleAttacks();
            var oldTurn = NextBoss;
            int hp = (int)Read(Hero, "XP");
            yield return BossResponse();
            Assert.Less((int)Read(Hero, "XP"), hp);
            Assert.AreEqual(2, Enemies.Count);
            Assert.AreNotSame(oldTurn, NextBoss);
            Assert.AreSame(NextBoss, Read(Enemies[1], "Turn"));
            foreach (var actor in Enemies) Assert.AreEqual(30, Read(actor, "XP"));
            Assert.AreEqual("Start", NextAttack);
            Assert.IsEmpty(AttackCells);
            CheckVisibleAttacks();
            yield return BossResponse();
            Assert.AreEqual("Strip", NextAttack);
            if (restore) yield return ResumeWarning();
            CheckVisibleAttacks();
        }

        [UnityTest]
        public IEnumerator LordSplitFromCompanionGivesOnlyOneWarning()
        {
            yield return LoadBossArena(100);
            yield return HurtBoss(Enemies[0], 299);
            var ally = GameType("AllyUnit").GetMethod("Place",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                .Invoke(null, new object[] { Map, RouteCell(4, 4), 0, false });
            ally.GetType().GetField("_damage", Members).SetValue(ally, 1);
            yield return AwaitBoss(Call(ally, "FightAsync"));
            Assert.AreEqual(2, Enemies.Count);
            Assert.AreEqual(30, Read(Enemies[0], "XP"));
            Assert.AreEqual(30, Read(Enemies[1], "XP"));
            Assert.AreNotSame(Cell(ally), Cell(Enemies[1]));
            yield return BossResponse();
            yield return AwaitBoss(Call(Enemies[1], "Action"));
            Assert.AreEqual("Strip", NextAttack);
        }

        [UnityTest]
        public IEnumerator LordBounceAndCrownDeathPreserveThePendingEcho()
        {
            yield return LoadBossArena(100, "Thrower");
            yield return HurtBoss(Enemies[0], 300);
            Train("Bounce");
            yield return AwaitBoss(Battle("Attack", Hero, Enemies[0], 1, true, false, false, false));
            Assert.AreEqual(29, Read(Enemies[0], "XP"));
            Assert.AreEqual(29, Read(Enemies[1], "XP"));
            yield return BossResponse();
            PlaceForField(RouteCell(1, 4));
            yield return BossResponse();
            yield return BossResponse();
            var echo = (int[])Read(NextBoss, "Echo");
            Assert.IsNotEmpty(echo);
            yield return HurtBoss(Enemies[1], 29);
            Assert.IsEmpty(AttackCells);
            CollectionAssert.AreEqual(echo, (int[])Read(NextBoss, "Echo"));
            yield return ResumeWarning();
            Assert.AreEqual(1, Enemies.Count);
            yield return BossResponse();
            Assert.AreEqual("Start", NextAttack);
        }

        [UnityTest]
        public IEnumerator LordTwoTargetSwingCountsOneVictory()
        {
            yield return LoadBossArena(100, "Berserker");
            PlaceForField(RouteCell(4, 4));
            yield return HurtBoss(Enemies[0], 358);
            Assert.AreEqual(2, Enemies.Count);
            var axe = Enemies[0];
            var crown = Enemies[1];
            Assert.AreEqual(1, HexDistance(Cell(Hero), Cell(crown)));
            Click("Meele attack");
            Tap(Cell(axe));
            yield return Until(() => Enemies.Count == 0, "Both halves die on contact");
            Assert.AreNotEqual(Read(axe, "IsFinalDeath"), Read(crown, "IsFinalDeath"));
            yield return ReadDiscoveries();
            yield return Until(() => CanPress("VictoryNext"), "One campaign reward");
            Assert.AreEqual(280, Read(Read(ExpeditionState(), "Income"), "Enemies"),
                "The two parts grant a single Lord bounty at 80% of 350");
            Assert.AreEqual(101, JourneyValue("NextFloor"));
        }
    }
}
#endif
