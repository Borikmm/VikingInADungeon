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
        private static string DoubleTurnText()
        {
            var badge = GameObject.Find("Canvas/DoubleTurn/Label");
            Assert.IsNotNull(badge);
            return (string)Read(badge.GetComponent("TextMeshProUGUI"), "text");
        }

        [UnityTest]
        public IEnumerator DoubleTurnAllowsHeroToWaitAndEvadeAChargedStrike()
        {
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
            StringAssert.Contains("Осталось ходов — 4", DoubleTurnText(), "Free steps do not charge a double turn");
            yield return Snapshot("double-turn-countdown");
            Tap(At(3, 0));
            yield return Ready();
            Assert.AreSame(At(3, 0), Cell(Hero));
            StringAssert.Contains("Осталось ходов — 3", DoubleTurnText());
            for (int i = 0; i < 2; i++)
            {
                Click("SkipCycle");
                yield return Ready();
            }
            Assert.AreEqual("Ходи дважды!", DoubleTurnText());
            var types = new[] { GameType("EnemyType"), typeof(int), typeof(int) };
            Map.GetType().GetMethod("SpawnEnemyOnCell", types).Invoke(Map,
                new[] { Enum.Parse(types[0], "brute"), 3, 1 });
            yield return null;
            var brute = Find("Brute");
            yield return AwaitBoss(Call(brute, "Action"));
            Assert.AreEqual(true, Read(brute, "IsCharging"));
            int before = (int)Read(Hero, "XP");
            var previousCell = Cell(warrior);
            Click("SkipCycle");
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
            StringAssert.Contains("Осталось ходов — 4", DoubleTurnText());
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
            StringAssert.Contains("Осталось ходов — 2", DoubleTurnText());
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
            StringAssert.Contains("Осталось ходов — 2", DoubleTurnText());
            PressVisibleButton("OpenTree");
            yield return null;
            PressVisibleButton("TreeTalents");
            yield return new WaitForSeconds(.45f);
            CheckTreeNode("agility4", true, true);
            Canvas.ForceUpdateCanvases();
            for (int rank = 1; rank <= 4; rank++)
            {
                var ribbon = (RectTransform)GameObject.Find("TreeNode-agility" + rank + "/Name").transform;
                var label = ribbon.Find("Caption").GetComponent("TextMeshProUGUI");
                Assert.LessOrEqual((float)Read(label, "renderedWidth"), ribbon.rect.width - 38,
                    "Leave space for the two ornaments on rank " + rank);
            }
            PressVisibleButton("TreeNode-agility4");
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
                    StringAssert.Contains(floor == 7 ? "Осталось ходов — 4" : "Осталось ходов — 3", DoubleTurnText());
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
