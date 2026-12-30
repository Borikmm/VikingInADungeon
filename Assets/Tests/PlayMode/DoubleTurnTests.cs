#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static string DoubleTurnText() => TreeText("Canvas/DoubleTurn/Action/Label");

        private static void CheckCountdown(int expected)
        {
            const string root = "Canvas/DoubleTurn/Countdown/";
            Assert.AreEqual("Двойной ход", TreeText(root + "Label"));
            Assert.AreEqual("Осталось ходов", TreeText(root + "Remaining"));
            Assert.AreEqual(expected.ToString(), TreeText(root + "TurnLeft"));
            var plate = GameObject.Find("Canvas/DoubleTurn").transform;
            Assert.IsTrue(plate.Find("Countdown").gameObject.activeInHierarchy);
            Assert.IsFalse(plate.Find("Action").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator ForgeHeaderKeepsFloorCenteredDuringReportClockAndNotification()
        {
            yield return PartyBoard();
            RectTransform Panel(string path) => (RectTransform)GameObject.Find("Canvas/" + path).transform;
            var floor = Panel("Floor");
            Assert.IsFalse(GameObject.Find("Canvas/DoubleTurn"));
            Assert.AreEqual(0, floor.anchoredPosition.x);
            Assert.AreEqual(new Vector2(264, 95), floor.sizeDelta);
            var view = Read(Read(Find("MSManager"), "scoreManager"), "_floor");
            for (int number = 1; number <= 100; number++)
            {
                Call(view, "Display", number, false);
                var word = Panel("Floor/FloorLabel");
                var digits = Panel("Floor/FloorNumber");
                Bounds BoundsOf(RectTransform text) => (Bounds)Read(text.GetComponent("TextMeshProUGUI"), "textBounds");
                float left = word.anchoredPosition.x + BoundsOf(word).min.x;
                float right = digits.anchoredPosition.x + BoundsOf(digits).max.x;
                Assert.AreEqual(132, (left + right) / 2, .5f, "floor " + number);
                Assert.AreEqual(12, digits.anchoredPosition.x + BoundsOf(digits).min.x -
                    word.anchoredPosition.x - BoundsOf(word).max.x, .5f);
                Assert.AreEqual(number.ToString(), TreeText("Canvas/Floor/FloorNumber"));
            }
            Call(view, "Display", 1, false);
            yield return Meet(1);
            Call(Hero, "AddSpeed", 1);
            CheckCountdown(4);
            var report = Panel("FieldReport");
            var clock = Panel("DoubleTurn");
            Assert.AreEqual(new Vector2(-257, -59.5f), report.anchoredPosition);
            Assert.AreEqual(new Vector2(355.5f, -63), clock.anchoredPosition);
            Assert.AreEqual(new Vector2(377, 104), clock.sizeDelta);
            Assert.AreEqual(new Vector2(0, -59.5f), floor.anchoredPosition);
            Call(Find("AchievementsManager"), "AddProgress", "Kill20", 1f);
            yield return null;
            Assert.IsNull(Find("Notification").transform.Find("Achievement"));
            Assert.IsTrue(floor.gameObject.activeInHierarchy && clock.gameObject.activeInHierarchy &&
                report.gameObject.activeInHierarchy);
            Assert.AreEqual(0, floor.anchoredPosition.x);
            yield return Snapshot("forge-header-report");
            PressVisibleButton("FieldReport");
            yield return Until(() => CanPress("CloseFieldReport"), "compact report remains clickable");
        }

        [UnityTest]
        public IEnumerator DoubleTurnAllowsHeroToWaitAndEvadeAChargedStrike()
        {
            using var audio = new AudibleSession();
            const string announcement = "Canvas/DoubleTurnAnnouncement";
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            object At(int x, int y) => Call(Map, "GetCellWithXY", x, y);
            var warrior = (Component)Enemies[0];
            Call(Map, "MoveToCell", Cell(warrior), At(10, 7), warrior.gameObject);
            Call(Hero, "AddSpeed", 1);
            Call(Read(Hero, "Build"), "Descend", false, Enum.Parse(GameType("FloorBonus"), "FreeStep"));
            Call(Read(Hero, "Build"), "ToggleDash");
            Tap(Cell(Hero));
            Tap(At(4, 0));
            yield return Ready();
            Assert.AreSame(At(4, 0), Cell(Hero));
            Assert.AreSame(At(10, 7), Cell(warrior));
            CheckCountdown(4); // Free steps do not charge a double turn.
            int step = LastSoundFrame("ExtraAction");
            Assert.GreaterOrEqual(step, 0);
            Assert.IsFalse(GameObject.Find(announcement));
            yield return Snapshot("double-turn-countdown");
            Tap(At(3, 0));
            yield return Ready();
            Assert.AreSame(At(3, 0), Cell(Hero));
            CheckCountdown(3);
            for (int i = 0; i < 2; i++)
            {
                Click("SkipCycle");
                yield return Ready();
            }
            Assert.AreEqual("Ходи дважды!", DoubleTurnText());
            yield return Snapshot("double-turn-ready");
            var types = new[] { GameType("EnemyType"), typeof(int), typeof(int) };
            Map.GetType().GetMethod("SpawnEnemyOnCell", types).Invoke(Map,
                new[] { Enum.Parse(types[0], "brute"), 3, 1 });
            yield return null;
            var brute = Find("Brute");
            yield return AwaitBoss(Call(brute, "Action"));
            Assert.AreEqual(true, Read(brute, "IsCharging"));
            int before = (int)Read(Hero, "XP");
            var previousCell = Cell(warrior);
            float speed = Time.timeScale;
            Time.timeScale = 1;
            Click("SkipCycle");
            yield return Until(() => GameObject.Find(announcement), "double turn announcement");
            int extra = LastSoundFrame("ExtraAction");
            Assert.Greater(extra, step);
            var banner = GameObject.Find(announcement);
            Assert.IsFalse(banner.GetComponent<CanvasGroup>().blocksRaycasts);
            Assert.AreEqual("Двойной ход", TreeText(announcement + "/Label"));
            yield return Until(() => banner.transform.localScale.x >= 1, "full-size announcement");
            yield return Snapshot("extra-action");
            yield return Until(() => !banner.activeInHierarchy, "announcement hidden");
            Assert.AreEqual(extra, LastSoundFrame("ExtraAction"));
            Time.timeScale = speed;
            yield return Ready();
            Assert.AreEqual(false, Read(Map, "Skip"));
            Assert.AreEqual(true, Read(brute, "IsCharging"));
            Assert.AreSame(previousCell, Cell(warrior));
            Assert.AreEqual("Ещё ход!", DoubleTurnText());
            yield return Snapshot("double-turn");
            Tap(At(4, 0));
            yield return Ready();
            Assert.AreSame(At(4, 0), Cell(Hero));
            Assert.AreEqual(false, Read(brute, "IsCharging"));
            Assert.AreNotSame(previousCell, Cell(warrior));
            Assert.AreEqual(before, Read(Hero, "XP"));
            CheckCountdown(4);
        }

        [UnityTest]
        public IEnumerator ThrowerLearnsFourAgilityCardsAndActsTwiceOnTheSecondTurn()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Thrower"));
            var warrior = (Component)Enemies[0];
            Call(Map, "MoveToCell", Cell(warrior), RouteCell(10, 7), warrior.gameObject);
            var panel = (Component)Read(Find("MSManager"), "rewardsManager");
            panel.gameObject.SetActive(true);
            for (int rank = 1; rank <= 4; rank++)
            {
                string key = "agility" + rank;
                DrawContaining(5, key);
                var offer = RewardOf(TreeCard(key));
                StringAssert.Contains((6 - rank).ToString(), (string)Read(offer, "Effect"));
                Call(offer, "Action");
                Assert.AreEqual(rank, Read(Read(Hero, "Build"), "SupportRank"));
            }
            panel.gameObject.SetActive(false);
            Call(Hero, "NextStage", false);
            Assert.IsNotNull(GameObject.Find("Learned-agility4"));
            CheckCountdown(2);
            var previous = Cell(warrior);
            Tap(Cell(Hero));
            Tap(RouteCell(4, 0));
            yield return Ready();
            Assert.AreNotSame(previous, Cell(warrior), "The first step must no longer be free");
            Assert.AreEqual("Ходи дважды!", DoubleTurnText());
            previous = Cell(warrior);
            Click("SkipCycle");
            yield return Ready();
            Assert.AreSame(previous, Cell(warrior));
            Assert.AreEqual("Ещё ход!", DoubleTurnText());
            Click("SkipCycle");
            yield return Ready();
            Assert.AreNotSame(previous, Cell(warrior));
            CheckCountdown(2);
            PressVisibleButton("OpenTree");
            yield return null;
            PressVisibleButton("TreePaths");
            yield return new WaitForSeconds(.45f);
            CheckTreeNode("agility4", true, true);
            Canvas.ForceUpdateCanvases();
            PressVisibleButton("TreeNode-agility4");
            yield return null;
            for (int rank = 1; rank <= 4; rank++)
            {
                PressVisibleButton("TreeRank-agility" + rank);
                yield return null;
                Assert.AreEqual(4, Read(Read(Hero, "Build"), "SupportRank"));
                Assert.IsTrue(GameObject.Find("TreeNode-agility4/TreeActive"));
            }
            StringAssert.Contains("IV", TreeText("TreeTitle"));
            yield return Snapshot("agility-four");
        }

        [UnityTest]
        public IEnumerator ArcherCanDrawDoubleTurnAlongsideHealingAndMaxItTwice()
        {
            yield return LoadDamageHero(@"{""Kill10Range"":10,""FirstBlood"":1,""ArcherKnife"":5}", true);
            Damage(Hero, 1);
            yield return new WaitForSeconds(.3f);
            var cards = (Component)Read(Find("MSManager"), "rewardsManager");
            cards.gameObject.SetActive(true);
            foreach (int floor in new[] { 7, 9, 13, 17 })
            {
                if (floor < 13)
                {
                    DrawContaining(floor, "heal2", floor == 7 ? "speed1" : "speed2");
                }
                else
                {
                    DrawContaining(floor, "heal2");
                }
                var choices = ((IList)Read(cards, "_options")).Cast<object>()
                    .ToDictionary(option => (string)Read(option, "Id"));
                Assert.AreEqual(3, choices.Count);
                Assert.IsTrue(choices.ContainsKey("heal2"));
                Assert.AreEqual(floor == 7, choices.ContainsKey("speed1"));
                Assert.AreEqual(floor == 9, choices.ContainsKey("speed2"));
                if (floor == 7)
                {
                    yield return new WaitForSeconds(.45f);
                    yield return Snapshot("double-turn-cards");
                }
                if (floor < 13)
                {
                    Call(choices[floor == 7 ? "speed1" : "speed2"], "Action");
                    CheckCountdown(floor == 7 ? 4 : 3);
                }
            }
            Assert.AreEqual(2, Read(Read(Hero, "Model"), "Speed"));
        }

        [UnityTest]
        public IEnumerator BerserkerDoesNotHealForASingleKill()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Berserker"));
            var warrior = (Component)Enemies[0];
            Call(Map, "MoveToCell", Cell(warrior), Call(Map, "GetCellWithXY", 2, 0), warrior.gameObject);
            Damage(Hero, 1);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(4, Read(Hero, "XP"));
            Click("Meele attack");
            Tap(Cell(warrior));
            yield return Ready();
            Assert.IsEmpty(Enemies);
            Assert.AreEqual(4, Read(Hero, "XP"));
        }
    }
}
#endif
