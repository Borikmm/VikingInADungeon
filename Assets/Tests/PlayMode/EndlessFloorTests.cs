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
        private IEnumerator LoadEndlessFloor(int floor, int damage, int health, string path = "Guardian")
        {
            yield return LoadAtHall(floor);
            var history = ExpeditionState();
            history.GetType().GetField("HighestBoss").SetValue(history, 100);
            history.GetType().GetField("TempleLevel").SetValue(history, 2);
            var run = Read(history, "Passage");
            run.GetType().GetField("Path").SetValue(run, System.Enum.Parse(GameType("HeroPath"), path));
            run.GetType().GetField("Health").SetValue(run, health);
            run.GetType().GetField("Damage").SetValue(run, damage);
            Click("Canvas/Buttons/Start");
            Click("ResumeRun");
            yield return Loaded("SampleScene");
            if (floor == 120)
            {
                yield return Until(() => CanPress("OpenLock") || CanPress("LessonOK") || CanPress("EncounterOK"),
                    "first endless tutorial");
                yield return ReadDiscoveries();
                if (CanPress("EncounterOK")) yield return ReadEncounters();
                yield return Snapshot("deep-rain-entry");
                yield return Until(() => CanPress("LessonOK") && GameObject.Find("Guide-Deep-Rain"), "first rain");
                Assert.AreEqual(false, Read(Hero, "CanAction"));
                Click("LessonOK");
                yield return Until(() => !GameObject.Find("Guide-Deep-Rain"), "first rain confirmed");
            }
            yield return Ready();
            Assert.AreEqual(floor, JourneyValue("CurrentFloor"));
            Assert.AreEqual(floor.ToString(), TreeText("Canvas/Floor/FloorNumber"));
            Assert.IsFalse(Find("DungeonBoss"));
        }

        [UnityTest]
        public IEnumerator EndlessLegacyOfferRerollsWithoutSkippingItsLessonOrNextSlot()
        {
            yield return LoadEndlessFloor(105, 10, 10);
            yield return OpenRewardChoice();
            string[] Offers() => RewardButtons().Select(b => (string)Read(RewardOf(b), "Id")).ToArray();
            var first = Offers();
            CollectionAssert.AreEqual(new[] { "edge", "heart" }, first.Take(2));
            PressVisibleButton("Reroll");
            var second = Offers();
            Assert.AreNotEqual(first[2], second[2]);
            StringAssert.StartsWith("feat.", second[2]);
            yield return ReopenTurn(true);
            yield return Until(() => CanPress("InspectBoard"), "resume legacy draw");
            CollectionAssert.AreEqual(second, Offers());
            RewardButtons()[2].onClick.Invoke();
            string title = "Guide-Deep-" + second[2].Substring(5);
            yield return Until(() => GameObject.Find(title) && CanPress("LessonOK"), title);
            Assert.AreEqual(false, Read(Hero, "CanAction"));
            Assert.AreEqual(1, Read(Read(Read(Hero, "Build"), "Skills"), "LegacyIndex"));
            yield return Snapshot("deep-lesson");
            Click("LessonOK");
            yield return Ready();
            Assert.AreEqual(106, JourneyValue("CurrentFloor"));
            yield return ReopenTurn();
            yield return Ready();
            Assert.IsFalse(GameObject.Find(title));
            Assert.AreEqual(1, Read(Read(Read(Hero, "Build"), "Skills"), "LegacyIndex"));
        }

        [UnityTest]
        public IEnumerator EndlessRainWaitsOneActionAndKeepsCellsAcrossReload()
        {
            yield return LoadEndlessFloor(120, 10, 30);
            var battle = Read(Map, "Deep");
            var state = Read(battle, "State");
            Assert.AreEqual("Rain", Read(state, "Trial").ToString());
            int[] Rain(object data) => ((IList)Read(data, "Rain")).Cast<int>().ToArray();
            Call(battle, "AfterReply");
            Call(battle, "AfterReply");
            Assert.IsEmpty(Rain(state));
            Call(battle, "AfterReply");
            var cells = Rain(state);
            Assert.AreEqual(3, cells.Distinct().Count());
            Assert.IsTrue(GameObject.Find("TrialBadge"));
            yield return Snapshot("deep-rain");
            yield return ReopenTurn();
            yield return Ready();
            var resumed = Read(Read(Map, "Deep"), "State");
            CollectionAssert.AreEqual(cells, Rain(resumed));
            Assert.IsFalse(GameObject.Find("Guide-Deep-Rain"));
            Click("TrialBadge");
            yield return Until(() => CanPress("LessonOK"), "repeat trial");
            Click("LessonOK");
            yield return Ready();
            CollectionAssert.AreEqual(cells, Rain(resumed));
        }

        [UnityTest]
        public IEnumerator EndlessRewardsSurviveRerollAndReloadAboveCampaignCaps()
        {
            int Cap(string key) => (int)GameType("RunBuild").GetProperty(key).GetValue(null);
            int damage = Cap("MaxDamageUpgrades");
            int health = Cap("MaxHealthUpgrades");
            yield return LoadEndlessFloor(101, damage, health);
            int maximum = (int)Read(Hero, "MaxHealth");
            Assert.AreEqual(maximum, Read(Hero, "XP"));
            var build = Read(Hero, "Build");
            Damage(Hero, maximum - 2 + (int)Read(build, "Ward") + (int)Read(build, "BlockPower"));
            Assert.AreEqual(2, Read(Hero, "XP"));
            int count = Enemies.Count;
            yield return ClearWave();
            Assert.AreEqual(Mathf.Min(maximum, 2 + count), Read(Hero, "XP"), "Each kill restores one red heart");
            int shield = (int)Read(build, "ArmorPoints") > 0 ? (int)Read(build, "BlockPower") : 0;
            Damage(Hero, (int)Read(Hero, "XP") - 2 + shield);
            Assert.AreEqual(2, Read(Hero, "XP"));
            yield return OpenRewardChoice();
            string[] Offers() => RewardButtons().Select(b => (string)Read(RewardOf(b), "Id")).ToArray();
            var before = Offers();
            Assert.AreEqual(5, before.Distinct().Count());
            PressVisibleButton("Reroll");
            var rolled = Offers();
            CollectionAssert.AreEqual(new[] { "edge", "heart" }, before.Intersect(rolled).ToArray());
            yield return Snapshot("endless-reward");
            yield return ReopenTurn(true);
            yield return Until(() => CanPress("InspectBoard"), "resume endless choices");
            CollectionAssert.AreEqual(rolled, Offers());
            Assert.AreEqual(2, Read(Hero, "XP"));
            Assert.IsFalse(CanPress("Reroll"));
            RewardButtons()[0].onClick.Invoke();
            yield return Until(() => (int)JourneyValue("CurrentFloor") == 102, "edge into 102");
            yield return Ready();
            int healed = 2 + (maximum + 1) / 2;
            Assert.AreEqual(healed, Read(Hero, "XP"));
            Assert.AreEqual(damage + 1, Read(Read(Hero, "Build"), "DamageUpgrades"));
            yield return ReopenTurn();
            yield return Ready();
            Assert.AreEqual(healed, Read(Hero, "XP"), "Loading a turn must not pay the descent heal twice");
            yield return OpenRewardChoice();
            Assert.AreEqual("heart", Offers()[1]);
            RewardButtons()[1].onClick.Invoke();
            yield return Until(() => (int)JourneyValue("CurrentFloor") == 103, "heart into 103");
            yield return Ready();
            yield return ReopenTurn();
            yield return Ready();
            Assert.AreEqual(102, Read(ExpeditionState(), "BestFloor"));
            Assert.AreEqual(health + 1, Read(Read(Hero, "Build"), "HealthUpgrades"));
            Assert.AreEqual(damage + 1, Read(Read(Hero, "Build"), "DamageUpgrades"));
            Assert.AreEqual(maximum + 1, Read(Hero, "MaxHealth"));
            Assert.AreEqual(maximum + 1, Read(Hero, "XP"));
        }

        [UnityTest]
        public IEnumerator EndlessSwingHealsForBothKillsAndSkipsRedundantHealing()
        {
            yield return LoadEndlessFloor(141, 26, 32, "Berserker");
            var warriors = Enemies.Cast<Component>().Where(enemy => Read(enemy, "Type").ToString() == "warrior")
                .Take(2).ToArray();
            Assert.AreEqual(2, warriors.Length);
            foreach (var enemy in Enemies.Cast<Component>().Except(warriors).ToArray())
            {
                Damage(enemy, 500);
            }
            yield return Ready();
            for (int i = 0; i < warriors.Length; i++)
            {
                var enemy = warriors[i];
                Call(Map, "MoveToCell", Cell(enemy), RouteCell(2 + 2 * i, 0), enemy.gameObject);
            }
            Damage(Hero, 9);
            yield return Ready();
            int before = (int)Read(Hero, "XP");
            int maximum = (int)Read(Hero, "MaxHealth");
            Assert.That(before, Is.InRange(1, maximum - 11));
            Click("Meele attack");
            Tap(Cell(warriors[0]));
            yield return Ready();
            Assert.IsEmpty(Enemies);
            // Each kill gives 2 x 2 HP on floor 141, plus the original two HP for a double swing.
            Assert.AreEqual(before + 10, Read(Hero, "XP"));
            yield return OpenRewardChoice();
            var rewards = Read(Find("MSManager"), "rewardsManager");
            Assert.AreEqual(false, Read(rewards, "WoundedAtRoll"));
            Assert.IsFalse(CanPress("HealAd"));
            Assert.IsFalse(RewardButtons().Any(card => (string)Read(RewardOf(card), "Id") == "heal4"));
            RewardButtons()[0].onClick.Invoke();
            yield return Until(() => (int)JourneyValue("CurrentFloor") == 142, "leave floor after a double kill");
            yield return Ready();
            Assert.AreEqual(maximum, Read(Hero, "XP"));
        }

        [UnityTest]
        public IEnumerator EndlessDeepFloorUsesScaledStatsBoundedHeartsAndSavedPositions()
        {
            const int floor = 10001;
            yield return LoadEndlessFloor(floor, 3308, 4000);
            Assert.AreEqual(GameType("RunFloors").GetMethod("EnemyCount").Invoke(null, new object[] { floor }),
                Enemies.Count);
            Assert.Greater(Enemies.Count, 1);
            foreach (Component enemy in Enemies)
            {
                var stats = ((int hp, int damage))GameType("EnemyRanks").GetMethod("Stats")
                    .Invoke(null, new[] { Read(enemy, "Type"), Read(enemy, "Rank") });
                int extra = (bool)Read(enemy, "IsRare")
                    ? (int)GameType("DataBook").GetMethod("Int").Invoke(null, new object[] { "rare.health", 2 }) : 0;
                Assert.AreEqual(stats.hp + (int)JourneyValue("BonusHealth") + extra, Read(enemy, "XP"));
                Assert.AreEqual(stats.damage + (int)JourneyValue("BonusDamage"), Read(enemy, "Damage"));
                Assert.AreEqual(Read(enemy, "XP").ToString(), BadgeText(enemy, "Health"));
            }

            var bar = Find("XPBar");
            int maximum = (int)Read(Hero, "MaxHealth");
            Assert.Greater(maximum, 4000);
            Assert.LessOrEqual(bar.GetComponentsInChildren(GameType("Heart")).Length, 20);
            Damage(Hero, 2300);
            var hp = (int)Read(Hero, "XP");
            Assert.That(hp, Is.InRange(1, maximum - 1));
            Assert.AreEqual($"{hp}/{maximum}", Read(Read(bar, "_count"), "text"));
            var layout = Layout();
            yield return Snapshot("endless-deep");
            yield return ReopenTurn();
            yield return Ready();
            Assert.AreEqual(layout, Layout());
            Assert.AreEqual(hp, Read(Hero, "XP"));
            Assert.AreEqual(3308, Read(Read(Hero, "Build"), "DamageUpgrades"));
            Assert.AreEqual(4000, Read(Read(Hero, "Build"), "HealthUpgrades"));
            Call(Hero, "FullHeal");
            Assert.AreEqual(maximum, Read(Hero, "XP"));
            Assert.LessOrEqual(Find("XPBar").GetComponentsInChildren(GameType("Heart")).Length, 20);
        }
    }
}
#endif
