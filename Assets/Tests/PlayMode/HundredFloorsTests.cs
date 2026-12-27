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
        private static void OpenMarketAfterDeath()
        {
            Assert.IsFalse(CanPress("OpenHub"));
            GameType("MenuManager").GetField("ReturnToHub", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, true);
            Call(Find("MenuManager"), "ShowHub");
        }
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
            Assert.IsFalse(CanPress("OpenHub"));
            Call(Find("MenuManager"), "ShowHub");
            Assert.IsFalse(GameObject.Find("Hub"));
        }

        [UnityTest]
        public IEnumerator ClearedFloorKeepsTheFourthRewardWithoutOpeningAGate()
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
            yield return OpenRewardChoice();
            Assert.IsFalse(GameObject.Find("HallGate"));
            var offers = RewardButtons();
            Assert.AreEqual(4, offers.Length);
            offers.Single(button => (string)Read(RewardOf(button), "Id") == "roger").onClick.Invoke();
            yield return Until(() => (int)JourneyValue("CurrentFloor") == 26, "next floor without the hub");
            Assert.IsFalse(GameObject.Find("Hub"));
            Assert.IsFalse(GameObject.Find("BossVictory"));
            yield return Ready();
            Assert.AreEqual(26, Read(Find("MSManager"), "Floor"));
            Assert.AreEqual(before + 1, Attack());
            Assert.AreEqual("Guardian", Read(Read(Hero, "Build"), "Path").ToString());
            Damage(Hero, 999);
            yield return Until(() => CanPress("VisitHub"), "Roger resets on defeat");
            Assert.AreEqual(before, Attack());
        }

        private IEnumerator PlayDraft(int floor, string path, int count, bool reroll = false)
        {
            yield return Until(() => CanPress("InspectBoard"), "first preparation draw");
            int total = floor == 21 ? 10 : 25;
            Assert.AreEqual(floor, JourneyValue("CurrentFloor"));
            Assert.IsFalse(Find("DungeonBoss"));
            var initial = Read(Hero, "Build");
            Assert.AreEqual(path, Read(initial, "Path").ToString());
            foreach (string field in new[] { "HealthUpgrades", "DamageUpgrades", "WardCapacity", "AttackRank", "SupportRank" })
            {
                Assert.AreEqual(0, Read(initial, field), field);
            }
            Assert.AreEqual(0, Read(Read(Hero, "Model"), "Speed"));
            string[] Ids() => RewardButtons().Select(b => (string)Read(RewardOf(b), "Id")).ToArray();
            var gold = ExpeditionValue("Gold");
            var best = Read(ExpeditionState(), "BestFloor");
            var board = Layout();
            for (int step = 2; step <= total; step++)
            {
                yield return null;
                var state = ExpeditionState();
                Assert.AreEqual(step - 1, Read(state, "DraftStep"));
                Assert.IsFalse((bool)Read(Hero, "CanAction"));
                Assert.AreEqual(count, Ids().Distinct().Count());
                if (step == 2) yield return Snapshot("prepare-" + path);
                if (reroll && step == 4)
                {
                    var previous = Ids();
                    Assert.IsTrue(CanPress("Reroll"));
                    PressVisibleButton("Reroll");
                    yield return null;
                    var changed = Ids();
                    CollectionAssert.AreNotEquivalent(previous, changed);
                    Assert.IsFalse(CanPress("Reroll"));
                    yield return ReopenTurn(true);
                    yield return Until(() => CanPress("InspectBoard"), "restore rerolled preparation");
                    CollectionAssert.AreEqual(changed, Ids());
                    Assert.IsTrue((bool)Read(ExpeditionState(), "RerollUsed"));
                    Assert.AreEqual(step - 1, Read(ExpeditionState(), "DraftStep"));
                    Assert.AreEqual(board, Layout());
                    yield return Snapshot("prepare-restored");
                }
                Assert.AreEqual(reroll && step < 4, CanPress("Reroll"));
                foreach (var button in RewardButtons())
                {
                    var card = RewardOf(button);
                    var owner = Read(card, "TalentOwner");
                    Assert.IsTrue(owner == null || owner.ToString() == path || owner.ToString() == "None");
                    if (step != total)
                    {
                        Assert.IsFalse((string)Read(card, "Id") is "dash" or "ward" or "strike" or "power" or "gold");
                    }
                }
                if (step == total) yield return Snapshot("prepare-last-" + path);
                RewardButtons()[0].onClick.Invoke();
            }
            yield return Ready();
            Assert.AreEqual(0, Read(ExpeditionState(), "DraftStep"));
            Assert.AreEqual(floor, JourneyValue("CurrentFloor"));
            Assert.AreEqual(gold, ExpeditionValue("Gold"));
            Assert.AreEqual(best, Read(ExpeditionState(), "BestFloor"));
            Assert.AreEqual(board, Layout());
            Assert.IsFalse(CanPress("InspectBoard"));
            Assert.AreEqual(path, Read(Read(Hero, "Build"), "Path").ToString());
            yield return Snapshot("prepared-" + path);
        }

        [UnityTest]
        public IEnumerator HeroRetainsBuildInHallAndLosesItAfterDefeat()
        {
            yield return LoadAtHall(21);
            PrepareBuiltHub();
            Rescue(0);
            GameType("Fellowship").GetMethod("Select").Invoke(null, new object[] { 0 });
            var heroState = ExpeditionState();
            heroState.GetType().GetField("HighestBoss").SetValue(heroState, 20);
            Call(heroState, "Restore");
            Click("Canvas/Buttons/Start");
            Click("ResumeRun");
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
            Assert.AreEqual(8, Read(Hero, "XP"));
            yield return Snapshot("campaign-21");
            Damage(Hero, 999);
            yield return Until(() => CanPress("VisitHub"), "Return to unlocked hall after defeat");
            Click("VisitHub");
            yield return Loaded("Menu");
            Assert.AreEqual(1, JourneyValue("NextFloor"));
            Assert.AreEqual(true, JourneyValue("Unlocked"));
            Assert.AreEqual(0, GameType("Fellowship").GetProperty("Selected").GetValue(null));
            Assert.IsTrue(GameObject.Find("Hub"));
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 1000 });
            yield return ApproachShop("Axe");
            Click("Buy-axe1");
            Click("ShopBack");
            yield return ApproachShop("Depart");
            Assert.IsFalse(CanPress("ResumeRun"));
            Assert.IsTrue(CanPress("StartAt1"));
            Assert.IsFalse(CanPress("StartAt51"));
            Click("StartAt21");
            yield return null;
            PressVisibleButton("ArenaGuardian");
            yield return Loaded("SampleScene");
            yield return PlayDraft(21, "Guardian", 4);
            var axe = ExpeditionValue("Axe");
            Assert.AreEqual(Read(axe, "Life"), GameType("Expedition").GetMethod("Durability").Invoke(null, new[] { axe }),
                "Leaving the hub with no previous run is free");
            Assert.Greater((int)ExpeditionValue("AxePower"), 0);
            Assert.AreEqual(ExpeditionValue("AxePower"), Read(Read(Hero, "Build"), "WeaponPower"));
        }

        [UnityTest]
        public IEnumerator ArenaPathsAllowArcherAfterRescueAndKeepContinuationOnCancel()
        {
            yield return LoadAtHall(51);
            Rescue(1);
            var record = ExpeditionState();
            record.GetType().GetField("HighestBoss").SetValue(record, 50);
            Call(record, "Restore");
            Assert.AreEqual(50, Read(record, "HighestBoss"));
            record.GetType().GetField("TempleLevel").SetValue(record, 2);
            PrepareBuiltHub();
            var expedition = GameType("Expedition");
            expedition.GetMethod("Collect").Invoke(null, new object[] { 600 });
            var skin = expedition.GetMethod("Item").Invoke(null, new object[] { "skin1" });
            Assert.IsTrue((bool)expedition.GetMethod("Buy").Invoke(null, new[] { skin }));
            int Life() => (int)expedition.GetMethod("Durability").Invoke(null, new[] { skin });
            int initial = Life();
            string before = JsonUtility.ToJson(Read(record, "Passage"));
            Click("Canvas/Buttons/Start");
            yield return null;
            Assert.IsFalse(CanPress("StartAt100"));
            PressVisibleButton("StartAt51");
            yield return null;
            foreach (string path in new[] { "Guardian", "Berserker", "Thrower", "Sniper", "Scout" })
            {
                Assert.IsTrue(CanPress("Arena" + path), path);
            }
            yield return Snapshot("arena-paths");
            PressVisibleButton("ArenaBack");
            yield return null;
            Assert.AreEqual(51, JourneyValue("NextFloor"));
            Assert.AreEqual(before, JsonUtility.ToJson(Read(record, "Passage")));
            Assert.AreEqual(initial, Life(), "Previewing the path must not wear equipped gear");
            Assert.IsTrue(CanPress("ResumeRun"));
            Assert.IsFalse(CanPress("StartAt100"));
            PressVisibleButton("StartAt51");
            yield return null;
            PressVisibleButton("ArenaSniper");
            yield return Loaded("SampleScene");
            yield return PlayDraft(51, "Sniper", 5, true);
            Assert.AreEqual(initial - 1, Life(), "Confirmed replacement costs one use, even after reloading");
            Assert.AreEqual(true, Read(Read(Hero, "Build"), "IsArcher"));
        }

        [UnityTest]
        public IEnumerator LaterBossesSkipHallAndOnlyLastResetsTheRun()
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
                if (floor == 100)
                {
                    yield return Until(() => CanPress("Canvas/GameOverPanel/Return"), "Final results");
                    Assert.IsTrue(GameObject.Find("VictoryViking"));
                    Assert.IsFalse(GameObject.Find("DefeatSkull"));
                    Assert.AreEqual("Победа!", TreeText("ResultTitle"));
                    Assert.AreEqual(100, Read(ExpeditionState(), "BestFloor"));
                    yield return new WaitForSeconds(1.7f);
                    yield return Snapshot("victory-100");
                    Click("Canvas/GameOverPanel/Return");
                }
                yield return Loaded("Menu");
                Assert.IsFalse(GameObject.Find("Hub"));
                if (floor == 50)
                {
                    yield return Until(() => CanPress("NewRun"), "Victory without visiting the hub");
                    yield return new WaitForSeconds(.38f);
                    yield return Snapshot("victory-50");
                    Click("NewRun");
                }
                Assert.AreEqual(floor == 50 ? 51 : 1, JourneyValue("NextFloor"));
                if (floor == 100)
                {
                    Click("Canvas/Buttons/Start");
                }
                Assert.IsFalse(CanPress("StartAt100"));
                Assert.IsTrue(CanPress("StartAt51"));
                Assert.IsTrue(CanPress("StartAt21"));
                Assert.IsTrue(CanPress("StartAt1"));
                Assert.AreEqual(floor == 50, CanPress("ResumeRun"));
                yield return Snapshot("choose-after-" + floor);
                Click("FloorBack");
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
