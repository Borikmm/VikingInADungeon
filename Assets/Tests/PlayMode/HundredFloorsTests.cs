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
        private static void CheckCoronationSize()
        {
            Canvas.ForceUpdateCanvases();
            var root = GameObject.Find("Coronation").GetComponent<RectTransform>();
            var corners = new Vector3[4];
            root.GetWorldCorners(corners);
            var canvas = root.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var size = RectTransformUtility.WorldToScreenPoint(camera, corners[2]) -
                RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            Assert.AreEqual(1920 * scale, size.x, 3f);
            Assert.AreEqual(1080 * scale, size.y, 3f);

            var panel = (RectTransform)root.parent;
            var original = panel.sizeDelta;
            var mainScale = root.localScale.x;
            panel.sizeDelta -= panel.rect.size * .5f;
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(mainScale / 2f, root.localScale.x, .001f);
            panel.sizeDelta = original;
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(mainScale, root.localScale.x, .001f);
        }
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
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(1, JourneyValue("CurrentFloor"));
            Assert.AreEqual("None", Read(Read(Hero, "Build"), "Path").ToString());
            var axe = ExpeditionValue("Axe");
            Assert.AreEqual(Read(axe, "Life"), GameType("Expedition").GetMethod("Durability").Invoke(null, new[] { axe }),
                "Leaving the hub with no previous run is free");
            Assert.Greater((int)ExpeditionValue("AxePower"), 0);
            Assert.AreEqual(ExpeditionValue("AxePower"), Read(Read(Hero, "Build"), "WeaponPower"));
        }

        [UnityTest]
        public IEnumerator ReplacementAfterRescueKeepsContinuationUntilRestartConfirmed()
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
            expedition.GetMethod("Collect").Invoke(null, new object[] { 750 });
            var skin = expedition.GetMethod("Item").Invoke(null, new object[] { "skin1" });
            Assert.IsTrue((bool)expedition.GetMethod("Buy").Invoke(null, new[] { skin }));
            int Life() => (int)expedition.GetMethod("Durability").Invoke(null, new[] { skin });
            int initial = Life();
            var supply = expedition.GetMethod("Item").Invoke(null, new object[] { "bomb" });
            Assert.IsTrue((bool)expedition.GetMethod("Buy").Invoke(null, new[] { supply }));
            int balance = (int)ExpeditionValue("Gold");
            record.GetType().GetField("RunesGathered").SetValue(record, 1);
            string before = JsonUtility.ToJson(Read(record, "Passage"));
            Click("Canvas/Buttons/Start");
            yield return null;
            Assert.IsTrue(CanPress("ResumeRun"));
            Assert.IsFalse(CanPress("StartAt51"));
            PressVisibleButton("RunBack");
            yield return null;
            Assert.AreEqual(51, JourneyValue("NextFloor"));
            Assert.AreEqual(before, JsonUtility.ToJson(Read(record, "Passage")));
            Assert.AreEqual(initial, Life());
            Click("Canvas/Buttons/Start");
            yield return null;
            yield return Snapshot("saved-run");
            PressVisibleButton("NewRun");
            yield return null;
            Assert.AreEqual(initial, Life());
            Assert.IsFalse(GameObject.Find("Canvas/SelectPlayerPanel"));
            yield return Until(() => CanPress("CancelRestart"), "confirm replacement");
            StringAssert.Contains("Припасы", TreeText("RestartPrompt/Panel/Warning"));
            Click("CancelRestart");
            yield return null;
            Assert.AreEqual(before, JsonUtility.ToJson(Read(record, "Passage")));
            Assert.AreEqual(initial, Life());
            Assert.AreEqual(1, ((IList)ExpeditionValue("Bag")).Count);
            Assert.AreEqual(1, Read(record, "RunesGathered"));
            Assert.AreEqual(balance, ExpeditionValue("Gold"));
            Click("Canvas/Buttons/Start");
            yield return Until(() => CanPress("NewRun"), "replace saved run again");
            Click("NewRun");
            yield return Until(() => CanPress("ConfirmRestart"), "confirm replacement");
            Click("ConfirmRestart");
            yield return Until(() => CanPress("GameOverPanel/Button"), "previous expedition tally");
            Assert.IsNull(Read(record, "Passage"));
            StringAssert.StartsWith("Этаж 50", TreeText("GameOverPanel/Score"));
            StringAssert.EndsWith("+602", TreeText("LootSummary"));
            Assert.AreEqual(0, Read(record, "RunesGathered"));
            Assert.AreEqual(balance + 2, ExpeditionValue("Gold"));
            Assert.AreEqual(initial - 1, Life());
            Assert.IsEmpty((IList)ExpeditionValue("Bag"));
            yield return Snapshot("restart-tally");
            PressVisibleButton("GameOverPanel/Button");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(1, JourneyValue("CurrentFloor"));
            Assert.AreEqual(initial - 1, Life(), "Confirmed replacement costs one use, even after reloading");
            Assert.AreEqual(balance + 2, ExpeditionValue("Gold"), "Retry must not pay runes twice");
            Assert.AreEqual(false, Read(Read(Hero, "Build"), "IsArcher"));
        }

        [UnityTest]
        public IEnumerator LaterBossesContinueSameHeroAndUnlockTheHallOfLegends()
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
                Assert.AreEqual(floor == 50 ? 135 : 360, Read(lord, "XP"));
                CheckArena(floor);
                Assert.AreEqual(true, Read(Read(Hero, "Build"), "IsBossFloor"));
                yield return Snapshot("boss-" + floor);
                yield return HurtBoss(lord, 999);
                yield return ReadDiscoveries();
                if (floor == 100)
                {
                    yield return Until(() => CanPress("VictoryNext"), "Curse of the Lord");
                    Assert.IsFalse(GameObject.Find("ContinueEndless"));
                    Assert.IsTrue(GameObject.Find("VictoryViking"));
                    Assert.IsFalse(GameObject.Find("DefeatSkull"));
                    Assert.AreEqual("Да здравствует новый Владыка!", TreeText("ResultTitle"));
                    CheckCoronationSize();
                    yield return new WaitForSeconds(2.7f);
                    yield return Snapshot("victory-crown");
                    Click("VictoryNext");
                    yield return Until(() => CanPress("ContinueEndless"), "Final results");
                    Assert.AreEqual("Бездонное подземелье", TreeText("ResultTitle"));
                    Assert.AreEqual(100, Read(ExpeditionState(), "BestFloor"));
                    yield return new WaitForSeconds(1.7f);
                    yield return Snapshot("victory-100");
                    Click("ContinueEndless");
                    yield return Until(() => (int)JourneyValue("CurrentFloor") == 101, "start endless");
                    yield return Ready();
                    Assert.AreEqual("Guardian", Read(Read(Hero, "Build"), "Path").ToString());
                    Assert.AreEqual(3, Read(Read(Hero, "Build"), "DamageUpgrades"));
                    Assert.AreEqual(100, Read(ExpeditionState(), "HighestBoss"));
                    Assert.IsFalse(Find("DungeonBoss"));
                    yield return Snapshot("first-endless");
                    yield return OpenRewardChoice();
                    Assert.AreEqual(101, Read(ExpeditionState(), "BestFloor"));
                    yield break;
                }
                yield return Loaded("Menu");
                yield return Until(() => CanPress("ContinueRun"), "Jarl victory");
                yield return Snapshot("victory-50");
                Click("ContinueRun");
                yield return Loaded("SampleScene");
                yield return Ready();
                Assert.AreEqual(51, JourneyValue("CurrentFloor"));
                Assert.AreEqual("Guardian", Read(Read(Hero, "Build"), "Path").ToString());
            }
        }

        [UnityTest]
        public IEnumerator RetryAfterRescueStartsWithVikingWithoutHeroSelection()
        {
            yield return LoadAtHall(21);
            Rescue(1);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Damage(Hero, 999);
            yield return Until(() => CanPress("Canvas/GameOverPanel/Button"), "retry after rescue");
            var previous = Find("MSManager");
            Click("Canvas/GameOverPanel/Button");
            yield return Until(() => Find("MSManager") != previous && Map && Hero, "retry with Viking");
            Assert.IsFalse(GameObject.Find("Canvas/SelectPlayerPanel"));
            yield return Ready();
            Assert.AreEqual(1, JourneyValue("CurrentFloor"));
            Assert.AreEqual(false, Read(Read(Hero, "Build"), "IsArcher"));
        }

        [UnityTest]
        public IEnumerator VictoryReloadDefersRunePaymentAndWearUntilFinishing()
        {
            yield return LoadAtHall(100);
            PrepareBuiltHub();
            var expedition = GameType("Expedition");
            expedition.GetMethod("Collect").Invoke(null, new object[] { 900 });
            var axe = expedition.GetMethod("Item").Invoke(null, new object[] { "axe1" });
            Assert.IsTrue((bool)expedition.GetMethod("Buy").Invoke(null, new[] { axe }));
            int Life() => (int)expedition.GetMethod("Durability").Invoke(null, new[] { axe });
            int before = Life();
            ExpeditionState().GetType().GetField("RunesGathered").SetValue(ExpeditionState(), 3);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            yield return HurtBoss(Find("DungeonBoss"), 999);
            yield return ReadDiscoveries();
            yield return Until(() => CanPress("VictoryNext"), "Victory with pending settlement");
            Click("VictoryNext");
            yield return Until(() => CanPress("FinishInHub"), "Endless decision");
            Click("VictoryGuide");
            yield return Until(() => CanPress("Deep-HuntSeal"), "Guide after campaign");
            Click("Deep-HuntSeal");
            yield return Until(() => CanPress("LessonOK"), "Legacy example");
            Click("LessonOK");
            yield return Until(() => CanPress("DeepBack"), "Back to endless lessons");
            Click("DeepBack");
            yield return null;
            int balance = (int)ExpeditionValue("Gold");
            Assert.AreEqual(before, Life());
            Assert.AreEqual(3, Read(ExpeditionState(), "RunesGathered"));
            var fresh = Activator.CreateInstance(GameType("GameInfoManager"));
            Call(fresh, "Init");
            GameType("BootStrap").GetField("GameInfoManager").SetValue(null, fresh);
            GameType("BootStrap").GetMethod("LoadScene").Invoke(null, new object[] { 0 });
            yield return Loaded("Menu");
            yield return Until(() => CanPress("FinishInHub") && CanPress("ContinueEndless"), "Restored victory");
            CheckCoronationSize();
            Assert.AreEqual(101, JourneyValue("NextFloor"));
            Assert.AreEqual(balance, ExpeditionValue("Gold"));
            Assert.AreEqual(before, Life());
            yield return Snapshot("victory-restored");
            Click("FinishInHub");
            yield return Until(() => CanPress("HubBack"), "Final return to the hub");
            Assert.AreEqual(before - 1, Life());
            Assert.AreEqual(3, Read(ExpeditionState(), "LastRuneCount"));
            Assert.Greater((int)Read(ExpeditionState(), "LastRuneGold"), 0);
            Assert.AreEqual(balance + (int)Read(ExpeditionState(), "LastRuneGold"), ExpeditionValue("Gold"));
            Assert.AreEqual(1, JourneyValue("NextFloor"));
            Assert.AreEqual(1L, Read(Read(Read(ProfileForParty(), "Pack"), "Stats"), "Victories"));
        }

        [UnityTest]
        public IEnumerator LegendsAndStatsKeepPersonalHistoryAfterFinishingInHub()
        {
            yield return LoadAtHall(100);
            OpenMarketAfterDeath();
            yield return null;
            yield return Snapshot("locked-entry");
            PressVisibleButton("Legends");
            yield return new WaitForSeconds(.3f);
            Assert.IsTrue(GameObject.Find("HowToUnlock"));
            Assert.IsTrue(GameObject.Find("LegendsHall/Panel/Aurora"));
            StringAssert.Contains("Владыку подземелья", TreeText("HowToUnlock"));
            Assert.AreEqual(false, Read(GameObject.Find("HowToUnlock").GetComponent("TextMeshProUGUI"), "isTextOverflowing"));
            Assert.IsFalse(CanPress("Tab0"));
            yield return Snapshot("locked-temple");
            PressVisibleButton("CloseLegendsHall");
            yield return null;
            Click("HubBack");
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            yield return HurtBoss(Find("DungeonBoss"), 999);
            yield return ReadDiscoveries();
            yield return Until(() => CanPress("VictoryNext"), "Victory first page");
            GameType("BootStrap").GetMethod("LoadScene").Invoke(null, new object[] { 0 });
            yield return Loaded("Menu");
            yield return Until(() => CanPress("VictoryNext"), "Restored first page");
            CheckCoronationSize();
            Assert.IsFalse(GameObject.Find("FinishInHub"));
            Click("VictoryNext");
            yield return Until(() => CanPress("FinishInHub"), "Finish in hub");
            int gold = (int)ExpeditionValue("Gold");
            Click("FinishInHub");
            yield return Loaded("Menu");
            yield return Until(() => CanPress("Legends"), "Temple after victory");
            Assert.AreEqual(1, JourneyValue("NextFloor"));
            PressVisibleButton("Legends");
            yield return new WaitForSeconds(.3f);
            Assert.IsTrue(CanPress("Tab0"));
            Assert.IsTrue(GameObject.Find("PersonalBest/BestFloor"));
            Assert.IsTrue(GameObject.Find("PersonalBest/Earned"));
            PressVisibleButton("ByGold");
            yield return null;
            Assert.IsTrue(CanPress("ByFloor"));
            PressVisibleButton("Tab2");
            yield return null;
            Assert.IsFalse(GameObject.Find("HowToUnlock"));
            yield return Snapshot("legends-offline");
            PressVisibleButton("CloseLegendsHall");
            yield return null;
            Assert.AreEqual(gold, ExpeditionValue("Gold"));
            Click("HubBack");
            yield return null;
            var stats = Read(Read(ProfileForParty(), "Pack"), "Stats");
            Call(stats, "Choose", System.Enum.Parse(GameType("HeroPath"), "Guardian"));
            for (int i = 0; i < 3; i++)
            {
                Call(stats, "Choose", System.Enum.Parse(GameType("HeroPath"), "Scout"));
            }
            PressVisibleButton("Statistics");
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual("Страж", TreeText("Chronicle/Panel/Hero/Favorite"));
            Assert.IsNull(GameObject.Find("Chronicle/Panel/Group2/Value7"));
            Assert.IsNotNull(GameObject.Find("Chronicle/Panel/Group1/Value2"));
            Assert.AreEqual(1L, Read(stats, "Bosses"));
            Assert.AreEqual(1L, Read(stats, "Victories"));
            Assert.AreEqual(1L, Read(stats, "Floors"));
            Assert.AreEqual((long)gold, Read(stats, "Gold"));
            yield return Snapshot("personal-history");
            PressVisibleButton("CloseChronicle");
            yield return null;
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(1, JourneyValue("CurrentFloor"));
            Assert.AreEqual(1L, Read(stats, "Vikings"));
            yield return ReopenTurn();
            yield return Ready();
            Assert.AreEqual(1L, Read(Read(Read(ProfileForParty(), "Pack"), "Stats"), "Vikings"));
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
            Assert.AreEqual(6, team.GetProperty("Stones").GetValue(null));
            Invoke("Select", 1);
            Assert.AreEqual(1, team.GetProperty("Selected").GetValue(null));
            var copy = Activator.CreateInstance(GameType("GameInfoManager"));
            Call(copy, "Init");
            var roster = Read(Read(copy, "Pack"), "Journey");
            Assert.AreEqual(1, Read(roster, "Selected"));
            Assert.AreEqual(5, ((int[])Read(roster, "Levels"))[0]);
            Assert.AreEqual(6, Read(roster, "Gems"));
            Assert.AreEqual(21, Read(Read(roster, "Passage"), "Floor"));
        }
    }
}
#endif
