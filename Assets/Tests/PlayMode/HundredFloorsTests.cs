#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static object JourneyValue(string key) => GameType("Campaign").GetProperty(key).GetValue(null);
        private static void UnlockHub() => GameType("Campaign").GetMethod("Unlock").Invoke(null, null);
        private static void Rescue(int id)
        {
            UnlockHub();
            GameType("Fellowship").GetMethod("Recruit").Invoke(null, new object[] { id });
            if (Find("MenuManager") is Component menu)
            {
                Call(Read(menu, "_classManager"), "Init");
            }
        }

        private static object ExpeditionState()
        {
            var profile = GameType("BootStrap").GetField("GameInfoManager").GetValue(null);
            return Read(Read(profile, "Pack"), "Journey");
        }

        private IEnumerator LoadAtHall(int floor)
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"),
                @"{""newGame"":false,""guide.HubTour"":true,""guide.ShopLesson"":true,""guide.SkipBasics"":true,""guide.Armor"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Assert.IsFalse(CanPress("OpenHub"));
            Call(Find("MenuManager"), "ShowHub");
            Assert.IsFalse(GameObject.Find("Hub"));
            UnlockHub();
            var data = ExpeditionState();
            var run = JsonUtility.FromJson("{\"Floor\":" + floor +
                ",\"Path\":2,\"Health\":3,\"Damage\":3,\"Attack\":1,\"Support\":2,\"Armor\":2,\"Speed\":2}",
                GameType("Descent"));
            data.GetType().GetField("Passage").SetValue(data, run);
            yield return null;
            Assert.IsTrue(CanPress("OpenHub"));
        }

        [UnityTest]
        public IEnumerator ClearedPortalKeepsTheFourthRewardAndContinuesOnNextFloor()
        {
            yield return LoadAtHall(25);
            Rescue(0);
            Rescue(1);
            var team = GameType("Fellowship");
            var roster = ExpeditionState();
            roster.GetType().GetField("Bone").SetValue(roster, true);
            Rescue(2);
            team.GetMethod("Select").Invoke(null, new object[] { 2 });
            int Attack() => (int)team.GetMethod("Power").Invoke(null, new object[] { 2 });
            int before = Attack();
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(25, JourneyValue("CurrentFloor"));
            Assert.IsFalse(GameObject.Find("HallGate"));
            foreach (var actor in Enemies.Cast<Component>().ToList())
            {
                Damage(actor, 999);
            }
            yield return ReadDiscoveries();
            yield return Until(() => CanPress("HallGate"), "Clear floor to reveal hall gate");
            yield return Snapshot("hall-gate");
            Click("HallGate");
            yield return Until(() => CanPress("InspectBoard"), "reward before hall");
            var offers = RewardButtons();
            Assert.AreEqual(4, offers.Length);
            offers.Single(button => (string)Read(RewardOf(button), "Id") == "roger").onClick.Invoke();
            yield return Loaded("Menu");
            Assert.AreEqual(before + 1, Attack());
            Assert.AreEqual(26, JourneyValue("NextFloor"));
            Assert.IsTrue(GameObject.Find("Hub"));
            Assert.IsFalse(GameObject.Find("BossVictory"));
            Click("HubBack");
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(26, Read(Find("MSManager"), "Floor"));
            Assert.AreEqual(before + 1, Attack());
            Assert.AreEqual("Guardian", Read(Read(Hero, "Build"), "Path").ToString());
            Damage(Hero, 999);
            yield return Until(() => CanPress("VisitHub"), "Roger resets on defeat");
            Assert.AreEqual(before, Attack());
        }

        [UnityTest]
        public IEnumerator HeroRetainsBuildInHallAndLosesItAfterDefeat()
        {
            yield return LoadAtHall(21);
            Rescue(0);
            GameType("Fellowship").GetMethod("Select").Invoke(null, new object[] { 0 });
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(21, Read(Find("MSManager"), "Floor"));
            Assert.GreaterOrEqual(Enemies.Count, 6);
            var build = Read(Hero, "Build");
            Assert.AreEqual("Guardian", Read(build, "Path").ToString());
            Assert.AreEqual(3, Read(build, "DamageUpgrades"));
            Assert.AreEqual(1, Read(build, "AttackRank"));
            Assert.AreEqual(2, Read(build, "SupportRank"));
            Assert.AreEqual(2, Read(build, "Ward"));
            Assert.AreEqual(10, Read(Hero, "XP"));
            yield return Snapshot("campaign-21");
            Damage(Hero, 999);
            yield return Until(() => CanPress("VisitHub"), "Return to unlocked hall after defeat");
            Click("VisitHub");
            yield return Loaded("Menu");
            Assert.AreEqual(1, JourneyValue("NextFloor"));
            Assert.AreEqual(true, JourneyValue("Unlocked"));
            Assert.AreEqual(0, GameType("Fellowship").GetProperty("Selected").GetValue(null));
            Assert.IsTrue(GameObject.Find("Hub"));
        }

        [UnityTest]
        public IEnumerator LaterBossesEndInHallAndOnlyLastResetsTheRun()
        {
            yield return LoadAtHall(50);
            for (int floor = 50; floor <= 100; floor += 50)
            {
                if (floor == 100)
                {
                    var pass = Read(ExpeditionState(), "Passage");
                    pass.GetType().GetField("Floor").SetValue(pass, 100);
                    GameType("BootStrap").GetMethod("LoadScene").Invoke(null, new object[] { 1 });
                }
                else
                {
                    Click("Canvas/Buttons/Start");
                }
                yield return Loaded("SampleScene");
                yield return Ready();
                Assert.AreEqual(1, Enemies.Count);
                var lord = Find("DungeonBoss");
                Assert.IsTrue(lord);
                Assert.AreEqual(floor == 50 ? 86 : 155, Read(lord, "XP"));
                Assert.AreEqual(true, Read(Read(Hero, "Build"), "IsBossFloor"));
                yield return Snapshot("boss-" + floor);
                Damage(lord, 999);
                yield return ReadDiscoveries();
                yield return Loaded("Menu");
                yield return Until(() => CanPress("EnterHall"), "Automatic victory");
                yield return new WaitForSeconds(.38f);
                yield return Snapshot("victory-" + floor);
                Click("EnterHall");
                Assert.AreEqual(floor == 50 ? 51 : 1, JourneyValue("NextFloor"));
            }
        }

        [UnityTest]
        public IEnumerator CompanionSelectionAndUpgradesSpendBothCurrenciesAndPersist()
        {
            yield return LoadAtHall(21);
            Rescue(0);
            Rescue(1);
            var team = GameType("Fellowship");
            object Invoke(string method, int n) => team.GetMethod(method).Invoke(null, new object[] { n });
            Assert.AreEqual(false, Invoke("Upgrade", 0));
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 6000 });
            Assert.AreEqual(false, Invoke("Upgrade", 0));
            Invoke("AddStones", 20);
            var parent = GameObject.Find("Canvas").transform;
            GameType("CompanionPanel").GetMethod("Show").Invoke(null, new object[] { parent, 0, null });
            yield return new WaitForSeconds(.36f);
            Click("TakeCompanion");
            yield return Snapshot("companion-upgrade");
            for (int i = 0; i < 4; i++)
            {
                Click("UpgradeCompanion");
            }
            Assert.IsFalse(CanPress("UpgradeCompanion"));
            Click("LeaveCompanion");
            Assert.AreEqual(5, Invoke("Level", 0));
            Assert.AreEqual(10, team.GetProperty("Stones").GetValue(null));
            Invoke("Select", 1);
            Assert.AreEqual(1, team.GetProperty("Selected").GetValue(null));
            var copy = Activator.CreateInstance(GameType("GameInfoManager"));
            Call(copy, "Init");
            var roster = Read(Read(copy, "Pack"), "Journey");
            Assert.AreEqual(1, Read(roster, "Selected"));
            Assert.AreEqual(5, ((int[])Read(roster, "Levels"))[0]);
            Assert.AreEqual(21, Read(Read(roster, "Passage"), "Floor"));
        }
    }
}
#endif
