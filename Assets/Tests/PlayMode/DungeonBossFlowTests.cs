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
        // Keep this test assembly independent from both Assembly-CSharp and UniTask.
        private static IEnumerator AwaitBoss(object operation)
        {
            yield return Until(() => Read(operation, "Status").ToString() != "Pending", "boss action");
            Call(Call(operation, "GetAwaiter"), "GetResult");
        }

        private static IEnumerator EnterPhase(object boss, string phase)
        {
            Assert.AreEqual(phase, Read(Read(boss, "_manager"), "CurrentStage").GetType().Name);
            var position = Cell(boss);
            var health = Read(Hero, "XP");
            yield return AwaitBoss(Call(boss, "Action"));
            Assert.AreSame(position, Cell(boss), "Unexpected movement on entering " + phase);
            Assert.AreEqual(health, Read(Hero, "XP"), "Unexpected damage on entering " + phase);
        }

        private static IEnumerator CheckThreatPreview(string enemyType)
        {
            var enemy = Enemies.Cast<object>().First(actor => actor.GetType().Name == enemyType);
            var origin = Cell(enemy);
            int range = (int)Read(enemy, "attackRange");
            int x = (int)Read(origin, "X");
            int y = (int)Read(origin, "Y");
            Tap(origin);
            Assert.AreEqual(true, Read(Presenter, "SeeEnemysMove"));
            var previews = (IList)Read(Presenter, "GreenCells");
            var cells = ((IList)Read(Map, "MapCells")).Cast<IList>().SelectMany(row => row.Cast<object>());
            foreach (var cell in cells)
            {
                int targetX = (int)Read(cell, "X");
                int targetY = (int)Read(cell, "Y");
                int dx = Math.Abs(targetX - x);
                int dy = Math.Abs(2 * (targetY - y) + (targetX & 1) - (x & 1));
                bool vertical = dx == 0 && dy > 0 && dy <= 2 * range;
                bool expected = vertical || (enemyType == "Archer"
                    ? dx == dy && dx > 0 && dx <= range
                    : (dx == 1 && dy == 1) || (dy == 0 && dx > 0 && dx <= range));
                expected &= !(bool)Read(cell, "IsBlocked");
                string where = $"{enemyType} ({x}, {y}) → ({targetX}, {targetY})";
                Assert.AreEqual(expected, previews.Contains(cell), where);
                Assert.AreEqual(expected, Call(enemy, "CanShootPlayer", origin, cell), where);
            }
            yield return Snapshot("threat-" + enemyType);
            var empty = previews.Cast<object>().FirstOrDefault(cell => (bool)Read(cell, "Hollow"));
            if (empty != null)
            {
                var before = Cell(Hero);
                Tap(empty);
                Assert.AreSame(before, Cell(Hero));
                Assert.AreEqual(true, Read(Hero, "CanAction"));
                Assert.AreEqual(false, Read(Presenter, "SeeEnemysMove"));
                Assert.IsEmpty(previews);
            }
            Tap(Cell(Hero));
            Assert.AreEqual(false, Read(Presenter, "SeeEnemysMove"));
        }

        private static IEnumerator DodgeAtBoardEdge(object boss)
        {
            var killer = Read(Read(boss, "_manager"), "CurrentStage");
            var afterThrow = (int)Read(Hero, "XP");
            Assert.AreSame(Cell(Hero), Read(killer, "_targetCell"));
            for (int step = 0; step < 5 && Read(killer, "_targetCell") != null; step++)
            {
                yield return AwaitBoss(Call(boss, "Action"));
            }
            Assert.IsNull(Read(killer, "_targetCell"));
            Assert.AreEqual(afterThrow - 1, Read(Hero, "XP"), "Axe recovery at occupied cell");

            // A vertical swing at the lower edge normally covers all four available diagonals.
            var above = Call(Map, "GetCellWithXY", 3, 1);
            if (Cell(boss) != above)
            {
                Call(Map, "MoveToCell", Cell(boss), above, ((Component)boss).gameObject);
            }
            var countdown = killer.GetType().GetField("_dashCountdown", Members);
            countdown.SetValue(killer, 0);
            yield return AwaitBoss(Call(boss, "Action"));
            var warned = (IList)Read(killer, "_recoloredCells");
            Assert.IsTrue(warned.Contains(Cell(Hero)));
            Tap(Cell(Hero));
            var moves = ((IList)Read(Presenter, "GreenCells")).Cast<object>();
            var escape = moves.FirstOrDefault(move => !warned.Contains(move));
            Assert.IsNotNull(escape, "Every exit at the lower edge was marked unsafe");
            yield return Snapshot("boss-warning");
            Tap(escape);
            yield return Ready();
            Assert.AreSame(escape, Cell(Hero));
            Assert.IsEmpty(warned);
            Assert.AreEqual(afterThrow - 1, Read(Hero, "XP"), "Dodging consumed the swing");

            countdown.SetValue(killer, 0);
            yield return AwaitBoss(Call(boss, "Action"));
            Assert.IsTrue(warned.Contains(Cell(Hero)));
            yield return AwaitBoss(Call(boss, "Action"));
            Assert.IsEmpty(warned);
            Assert.AreEqual(afterThrow - 2, Read(Hero, "XP"), "Staying on the warning took one hit");
        }

        [UnityTest]
        public IEnumerator FloorMilestonesUnlockBossAndVictoryContinuesToNextFloor()
        {
            using var audio = new AudibleSession();
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();

            var progress = Find("AchievementsManager");
            var manager = Find("MSManager");
            bool Earned(string id) => (bool)Call(progress, "CheckAchievement", id);
            Assert.IsTrue(Earned("Training"));
            Assert.IsFalse(Earned("Stage5"));

            // Skip ordinary encounters, keeping the real level transitions and unlock events.
            var bus = GameType("BootStrap").GetField("EventBus").GetValue(null);
            var next = GameType("NextLevel");
            var advance = bus.GetType().GetMethod("Raise").MakeGenericMethod(next);
            for (int floor = 2; floor <= 20; floor++)
            {
                Assert.IsFalse(Earned("Stage20"));
                Assert.AreEqual(true, Call(progress, "CheckAccessAchievement", "Finall"));
                Assert.IsFalse(Earned("Finall"));
                advance.Invoke(bus, new[] { Activator.CreateInstance(next) });
                yield return Ready();
                Assert.AreEqual(floor, Read(manager, "_stage"));
                Assert.IsNotEmpty(Enemies);
                Assert.AreEqual(Enemies.Count, Enemies.Cast<object>().Select(Cell).Distinct().Count());
                if (floor % 5 == 0)
                {
                    Assert.IsTrue(Earned("Stage" + floor));
                    var cells = ((IList)Read(Map, "MapCells")).Cast<IList>().SelectMany(row => row.Cast<object>());
                    Assert.AreEqual(floor != 20, cells.Any(cell => (bool)Read(cell, "IsAbyss")));
                    if (floor == 20) CheckArena(floor);
                    yield return Snapshot("floor" + floor);
                    if (floor == 5 || floor == 10)
                    {
                        yield return CheckThreatPreview(floor == 5 ? "Archer" : "Mag");
                    }
                }
            }

            Assert.AreEqual(true, Call(progress, "CheckAccessAchievement", "Finall"));
            Assert.IsFalse(Earned("Finall"));
            Assert.AreEqual(1, Enemies.Count);
            var boss = Enemies[0];
            Assert.AreEqual("DungeonBoss", boss.GetType().Name);
            Assert.AreEqual(40, Read(boss, "XP"));
            PlayingTheme("Siege");
            var heading = Read(Read(manager, "scoreManager"), "_stageScoreMain");
            Assert.AreEqual("Победи босса", Read(heading, "text"));
            var bar = (GameObject)Read(boss, "_healthPanel");
            Assert.IsTrue(bar.activeInHierarchy);
            var damage = boss.GetType().GetMethod("GetDamage", new[] { typeof(int) });
            IEnumerator Hit(int amount) => AwaitBoss(damage.Invoke(boss, new object[] { amount }));

            // The test skips all reward screens. Give the hero the extra heart needed to survive three hits.
            Call(Hero, "PlusMaxXP", 1);
            var spawn = Cell(boss);
            yield return EnterPhase(boss, "StandartStage");
            yield return AwaitBoss(Call(boss, "Action"));
            Assert.AreNotSame(spawn, Cell(boss));
            Assert.GreaterOrEqual(LastSoundFrame("BossStep"), 0);

            yield return Hit(14);
            var cry = LastSoundFrame("BossCry");
            Assert.GreaterOrEqual(cry, 0);
            Assert.AreEqual(cry, LastSoundFrame("BossArmor"));
            Assert.AreEqual(-1, LastSoundFrame("BossPain"));
            Assert.AreEqual(26, Read(boss, "XP"));
            yield return EnterPhase(boss, "TankStage");
            yield return Snapshot("boss-shields");
            var shield = Read(Read(boss, "_manager"), "CurrentStage");
            Assert.AreEqual(2, Read(shield, "_armorRemain"));
            for (int remaining = 1; remaining >= 0; remaining--)
            {
                yield return Hit(7);
                Assert.AreEqual(remaining, Read(shield, "_armorRemain"));
                Assert.AreEqual(26, Read(boss, "XP"));
                Assert.AreEqual(cry, LastSoundFrame("BossArmor"), "The shields took the hit");
            }

            yield return Hit(13);
            var pain = LastSoundFrame("BossPain");
            Assert.Greater(pain, cry);
            Assert.AreEqual(pain, LastSoundFrame("BossArmor"));
            Assert.AreEqual(cry, LastSoundFrame("BossCry"));
            Assert.AreEqual(13, Read(boss, "XP"));
            yield return EnterPhase(boss, "KillerStage");
            var health = (int)Read(Hero, "XP");
            yield return AwaitBoss(Call(boss, "Action"));
            Assert.AreEqual(health - 1, Read(Hero, "XP"), "Axe throw");
            yield return DodgeAtBoardEdge(boss);
            Assert.IsFalse(Earned("Finall"));

            Assert.AreEqual(1, Read(Hero, "XP"));
            int beforeVictory = (int)ExpeditionValue("Gold");
            yield return Hit(13);
            Assert.Greater(LastSoundFrame("BossFall"), pain);
            Assert.AreEqual(pain, LastSoundFrame("BossArmor"));
            Assert.AreEqual(pain, LastSoundFrame("BossPain"));
            Assert.AreEqual(cry, LastSoundFrame("BossCry"));
            PlayingTheme("Runelight");
            Assert.IsEmpty(Enemies);
            Assert.IsFalse(bar);
            Assert.IsTrue(Earned("Finall"));
            yield return ReadDiscoveries();
            yield return Loaded("Menu");
            yield return Until(() => CanPress("ContinueRun"), "Boss victory");
            Assert.AreEqual(21, JourneyValue("NextFloor"));
            Assert.IsTrue(Earned("Finall"));
            Assert.IsNull(Find("DungeonBoss"));
            yield return new WaitForSeconds(.4f);
            yield return Snapshot("first-boss-victory");
            Assert.IsFalse(GameObject.Find("Hub"));
            int gold = (int)ExpeditionValue("Gold");
            Assert.AreEqual(beforeVictory + 65 + 20 + 40, gold, "Boss, last heart and record");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Assert.AreEqual(gold, ExpeditionValue("Gold"));
            Click("ContinueRun");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(21, JourneyValue("CurrentFloor"));
            Damage(Hero, 999);
            yield return Until(() => CanPress("Canvas/GameOverPanel/Button"), "defeat after the first boss");
            Assert.IsTrue((bool)JourneyValue("BossReward"));
            Assert.AreEqual(gold >= 500, CanPress("VisitHub"), "Hub follows the gold threshold");
            Assert.IsNull(GameObject.Find("HubUnlock"));
            Click("Canvas/GameOverPanel/Button");
            yield return Until(() => (int)JourneyValue("CurrentFloor") == 1 && Find("MSManager"), "retry starts at one");
            yield return Ready();
            Assert.IsFalse(GameObject.Find("Hub"));
            Assert.IsFalse(CanPress("StartAt21"));
            Assert.IsFalse(CanPress("ResumeRun"));
        }
    }
}
#endif
