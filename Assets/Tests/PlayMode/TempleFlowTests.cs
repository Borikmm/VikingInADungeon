#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator RuneSettlementAtDefeatOpensHubOnTheSameScreen()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 622 });
            var state = ExpeditionState();
            state.GetType().GetField("RunesGathered").SetValue(state, 1);
            Assert.AreEqual(false, JourneyValue("Unlocked"));
            Damage(Hero, 999);
            yield return Until(() => GameObject.Find("LootSummary"), "first tally");
            Assert.IsFalse(CanPress("VisitHub") || CanPress("GameOverPanel/Return") || CanPress("GameOverPanel/Button"));
            Assert.IsFalse((bool)JourneyValue("Unlocked"));
            yield return Until(() => CanPress("HubContinue"), "rune income opens the hub");
            Assert.AreEqual(500, ExpeditionValue("Gold"));
            Assert.AreEqual(false, JourneyValue("BossReward"));
            Assert.AreEqual(0, Read(state, "RunesGathered"));
            Assert.IsTrue((bool)JourneyValue("Unlocked"));
            Assert.IsTrue((bool)Call(Find("AchievementsManager"), "CheckAchievement", "HubGold"));
            Assert.IsFalse(CanPress("VisitHub") || CanPress("DoubleLoot"));
            StringAssert.EndsWith("+500", TreeText("LootSummary"));
            yield return Snapshot("temple-defeat");
            PressVisibleButton("HubContinue");
            yield return null;
            Assert.IsFalse(CanPress("GameOverPanel/Button") || CanPress("GameOverPanel/Return"));
            Assert.IsTrue(CanPress("VisitHub"));
            yield return Snapshot("hub-first-visit");
            PressVisibleButton("VisitHub");
            yield return Loaded("Menu");
            yield return Until(() => CanPress("GuideContinue"), "hub arrival");
            Assert.IsFalse((bool)Read(ExpeditionState(), "HubIntroduction"));
        }

        [UnityTest]
        public IEnumerator RestartShowsTheTallyAndOpensTheHubWhenRunesReachTheThreshold()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            var first = Find("MSManager");
            Click("Pause");
            yield return null; // The active canvas must register Restart with GraphicRaycaster.
            PressVisibleButton("PausePanel/Restart");
            yield return Until(() => CanPress("GameOverPanel/Button"), "first tally");
            Assert.IsNotNull(GameObject.Find("LootSummary"));
            Click("GameOverPanel/Button");
            yield return Until(() => Find("MSManager") != first && Map && Hero, "restart with hub locked");
            yield return Ready();
            Assert.AreEqual(1, JourneyValue("CurrentFloor"));
            Assert.IsFalse((bool)JourneyValue("Unlocked"));

            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 622 });
            var state = ExpeditionState();
            state.GetType().GetField("RunesGathered").SetValue(state, 1);
            Click("Pause");
            yield return null;
            PressVisibleButton("PausePanel/Restart");
            yield return Until(() => CanPress("HubContinue"), "earned hub after restart");
            Assert.AreEqual(500, ExpeditionValue("Gold"));
            StringAssert.EndsWith("+500", TreeText("LootSummary"));
            Assert.IsTrue((bool)JourneyValue("Unlocked"));
            Assert.AreEqual(0, Read(state, "RunesGathered"));
            Assert.AreEqual(0, Read(Read(state, "Income"), "Other"));
            Assert.AreEqual(2, Read(Read(HubPack, "Stats"), "Restarts"));
            Assert.AreEqual(0, Read(Read(HubPack, "Stats"), "Defeats"));
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            yield return Until(() => CanPress("GuideContinue"), "interrupted introduction resumes");
        }

        [UnityTest]
        public IEnumerator RestartFromAPassageWarnsBeforeLosingSuppliesAndWearsEquippedItemsOnce()
        {
            yield return LoadAtHall(21);
            PrepareBuiltHub();
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 900 });
            var expedition = GameType("Expedition");
            foreach (var id in new[] { "axe1", "skin1", "bomb" })
            {
                var item = expedition.GetMethod("Item").Invoke(null, new object[] { id });
                Assert.IsTrue((bool)expedition.GetMethod("Buy").Invoke(null, new[] { item }));
            }
            int gold = (int)ExpeditionValue("Gold");
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(21, JourneyValue("CurrentFloor"));
            Click("Pause");
            Click("PausePanel/Restart");
            yield return Until(() => CanPress("ConfirmRestart"), "restart warning");
            StringAssert.Contains("Припасы", TreeText("RestartPrompt/Panel/Warning"));
            yield return new WaitForSeconds(.3f);
            yield return Snapshot("restart-prompt");
            DragOutOfHubDialog("ConfirmRestart", "RestartPrompt");
            Click("CancelRestart");
            yield return null;
            Assert.IsTrue(CanPress("PausePanel/Restart"));
            Assert.AreEqual(0, Read(Read(HubPack, "Stats"), "Restarts"));
            Assert.AreEqual("bomb", Read(((IList)ExpeditionValue("Bag"))[0], "Id"));
            Click("PausePanel/Restart");
            Click("ConfirmRestart");
            yield return Until(() => CanPress("VisitHub"), "settle restart");
            StringAssert.Contains("Припасы", TreeText("GameOverPanel/GearOutcome"));
            Assert.IsNull(Read(ExpeditionState(), "Passage"));
            Click("VisitHub");
            yield return Loaded("Menu");
            Assert.IsTrue(CanPress("HubBack"));
            Assert.AreEqual(1, JourneyValue("NextFloor"));
            Assert.AreEqual(gold, ExpeditionValue("Gold"));
            Assert.AreEqual("axe1", Read(ExpeditionValue("Axe"), "Id"));
            foreach (var slot in new[] { "Axe", "Skin" })
            {
                var item = ExpeditionValue(slot);
                Assert.AreEqual((int)Read(item, "Life") - 1, expedition.GetMethod("Durability").Invoke(null, new[] { item }));
            }
            Assert.IsEmpty((IList)ExpeditionValue("Bag"));
            CollectionAssert.DoesNotContain((IList)Read(HubPack, "Stock"), "bomb");
            Assert.AreEqual(1, Read(Read(HubPack, "Stats"), "Restarts"));
            Click("HubBack");
            yield return null;
            Assert.IsFalse(CanPress("OpenHub"));
            Assert.IsTrue(CanPress("Canvas/Buttons/Start"));
        }

        [UnityTest]
        public IEnumerator QuestLinesSurviveReloadAndScrollIndependentlyOfTotal()
        {
            yield return LoadAtHall(25);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            var profile = GameType("BootStrap").GetField("GameInfoManager").GetValue(null);
            var ids = new[] { "Kill20", "Kill50", "Kill100", "Get50Damage", "Get100Damage", "BerserkerBoss", "GuardianBoss" };
            foreach (var id in ids) Call(profile, "SaveQuestGold", id, 50);
            var manager = Find("AchievementsManager");
            Call(manager, "AddProgress", "Kill10Range", 10f);
            Call(manager, "AddProgress", "Kill10Range", 1f);
            Assert.AreEqual(0, Call(profile, "SaveQuestGold", ids[0], 50));
            var treasure = GameType("Expedition").GetMethod("Collect");
            treasure.Invoke(null, new object[] { 10 });
            treasure.Invoke(null, new object[] { 15 });
            // Treasure is part of the end-of-turn snapshot. Let MSManager.LateUpdate flush it.
            yield return null;
            yield return null;
            var loaded = System.Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            var income = Read(Read(Read(loaded, "Pack"), "Journey"), "Income");
            Assert.AreEqual(360, Read(income, "QuestGold"));
            Assert.AreEqual(20, Read(income, "Treasures"));
            Assert.AreEqual(0, Read(income, "Other"));
            Damage(Hero, 999);
            yield return Until(() => CanPress("VisitHub"), "settle quest and treasure income");
            var view = GameObject.Find("GameOverPanel/Income").GetComponent<ScrollRect>();
            Assert.IsTrue(view && view.vertical && !view.horizontal);
            var rows = view.content.GetComponentsInChildren<Transform>().Where(row => row.name == "Source").ToArray();
            Assert.AreEqual(9, rows.Length);
            Assert.AreEqual(1, rows.Count(row =>
                ((string)Read(row.GetComponent("TextMeshProUGUI"), "text")).Contains("броском топора")));
            Assert.AreEqual("Карта „Сокровища“", Read(rows[0].GetComponent("TextMeshProUGUI"), "text"));
            Assert.IsTrue(rows.Skip(1).All(row => ((string)Read(row.GetComponent("TextMeshProUGUI"), "text")).StartsWith("За квест «")));
            foreach (var pos in new[] { 0f, 1f })
            {
                view.verticalNormalizedPosition = pos;
                yield return null;
                Assert.AreEqual(pos, view.verticalNormalizedPosition, .01f);
                Assert.IsTrue(TreeText("LootSummary").EndsWith("+380"));
                yield return Snapshot(pos == 0 ? "quests-bottom" : "quests-top");
            }
        }

        [UnityTest]
        public IEnumerator IncomeCountsSixSourcesWithoutAddingThePreviousWalletOrPayingTwice()
        {
            yield return LoadAtHall(25);
            var profile = GameType("BootStrap").GetField("GameInfoManager").GetValue(null);
            var pack = Read(profile, "Pack");
            Call(pack, "Credit", 1234);
            var state = Read(pack, "Journey");
            state.GetType().GetField("TempleLevel").SetValue(state, 4);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(1234, ExpeditionValue("Gold"));
            Call(pack, "CreditEnemy", 9, true, true);
            GameType("Expedition").GetMethod("LastHeart", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { 25 });
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 7 });
            state.GetType().GetField("RunesGathered").SetValue(state, 2);
            Damage(Hero, 999);
            yield return Until(() => CanPress("VisitHub"), "show six income rows");
            Assert.AreEqual(1286, ExpeditionValue("Gold"));
            Assert.AreEqual("Этаж 25    •    Рекорд 0", TreeText("Canvas/GameOverPanel/Score"));
            yield return Until(() => TreeText("LootSummary").EndsWith("+52"), "all six sources included");
            var lines = GameObject.Find("GameOverPanel").GetComponentsInChildren<Transform>()
                .Where(line => line.name == "IncomeAmount")
                .Select(line => Read(line.GetComponent("TextMeshProUGUI"), "text")).ToArray();
            CollectionAssert.AreEqual(new[] { "+7", "+7", "+8", "+20", "+4", "+6" }, lines);
            yield return Snapshot("defeat-all-sources");
            Click("VisitHub");
            yield return Loaded("Menu");
            Assert.AreEqual(1286, ExpeditionValue("Gold"));
            var loaded = System.Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            Assert.AreEqual(1286, Read(Read(loaded, "Pack"), "Gold"));
        }

        private IEnumerator LoadTempleFloor(int level, int floor)
        {
            yield return LoadAtHall(floor);
            var state = ExpeditionState();
            state.GetType().GetField("TempleLevel").SetValue(state, level);
            // LoadAtHall creates an artificial passage. Give it the same initial talents a new run gets.
            var run = Read(state, "Passage");
            var skills = Read(run, "Skills") ?? System.Activator.CreateInstance(GameType("RunSkills"));
            run.GetType().GetField("Skills").SetValue(run, skills);
            GameType("Temple").GetMethod("Bless", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new[] { skills, state });
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(floor, JourneyValue("CurrentFloor"));
            Assert.AreEqual(0, ExpeditionValue("ExtraHealth"));
            Assert.AreEqual(0, ExpeditionValue("AxePower"));
        }

        [UnityTest]
        public IEnumerator TemplePairRejectsFullInventoryAndLeavesOnlyTheSelectedRuneAfterReload()
        {
            yield return LoadTempleFloor(3, 21);
            Component[] Twins() => LandscapeCells().Select(c => (Component)Read(c, "Pickup"))
                .Where(item => item && (bool)Read(item, "Linked")).ToArray();
            if (Twins().Length == 0)
            {
                var layout = System.Activator.CreateInstance(GameType("FieldLayout"), Members, null, new object[] { Map }, null);
                Call(layout, "Pair");
            }
            var runes = Twins();
            Assert.AreEqual(2, runes.Length);
            var build = Read(Hero, "Build");
            var power = runes.Single(item => Read(item, "Kind").ToString() == "Power");
            var kind = Read(power, "Kind");
            Assert.AreEqual(true, Call(build, "TryStoreRune", kind));
            Assert.AreEqual(true, Call(build, "TryStoreRune", kind));
            Assert.AreEqual(false, Call(power, "Collect", false));
            Assert.AreEqual(2, Twins().Length);
            yield return ReopenTurn();
            var restored = Twins();
            Assert.AreEqual(2, restored.Length);
            var blue = restored.Single(item => Read(item, "Kind").ToString() == "Shield");
            Assert.AreEqual(true, Call(blue, "Collect", false));
            Assert.IsEmpty(Twins());
            yield return ReopenTurn();
            Assert.IsEmpty(Twins());
            Assert.AreEqual(1, Read(ExpeditionState(), "RunesGathered"));
            Assert.AreEqual(2, Read(Read(Hero, "Build"), "StrikeRunes"));
            Assert.AreEqual(1, Read(Read(Hero, "Build"), "ShieldRunes"));
        }

        [UnityTest]
        public IEnumerator TempleRemoteGatherCanDeclineAndHookTakesOnlyOneLinkedRune()
        {
            yield return OpenRouteBoard();
            var state = ExpeditionState();
            state.GetType().GetField("TempleLevel").SetValue(state, 5);
            Call(Hero, "ChoosePath", System.Enum.Parse(GameType("HeroPath"), "Thrower"));
            var skills = Train("Gather", 2);
            Train("Hook");
            var first = RouteCell(3, 1);
            var second = RouteCell(3, 2);
            Component Drop(object cell, string kind)
            {
                var rune = new GameObject(kind).AddComponent(GameType("FloorPickup"));
                rune.transform.SetParent(((Component)cell).transform, false);
                Call(rune, "Init", cell, Hero, System.Enum.Parse(GameType("FloorObject"), kind));
                Call(cell, "SetObjectInside", rune.gameObject);
                return rune;
            }
            void Pair() => Call(Drop(first, "Power"), "Link", Drop(second, "Shield"), true);
            Pair();
            var gather = System.Enum.Parse(GameType("Feat"), "Gather");
            var before = (int)Call(skills, "Remaining", gather);
            FieldCall("AfterStepAsync", Hero);
            yield return Until(() => CanPress("RuneChoice/Cancel"), "choose between two linked runes");
            PressVisibleButton("RuneChoice/Cancel");
            yield return Until(() => !GameObject.Find("RuneChoice"), "decline gather");
            Assert.AreEqual(true, Read(Read(first, "Pickup"), "Linked"));
            Assert.AreEqual(true, Read(Read(second, "Pickup"), "Linked"));
            Assert.AreEqual(before, Call(skills, "Remaining", gather));
            FieldCall("AfterStepAsync", Hero);
            yield return Until(() => CanPress("RuneChoice/Rune 1"), "select linked rune");
            PressVisibleButton("RuneChoice/Rune 1");
            yield return Until(() => !GameObject.Find("RuneChoice"), "accept gather");
            Assert.IsNull(Read(first, "Pickup"));
            Assert.IsNull(Read(second, "Pickup"));
            Assert.AreEqual(before - 1, Call(skills, "Remaining", gather));
            Assert.AreEqual(1, Read(state, "RunesGathered"));
            Pair();
            Battle("Returning", Hero, first);
            Assert.IsNull(Read(first, "Pickup"));
            Assert.IsNull(Read(second, "Pickup"));
            Assert.AreEqual(2, Read(state, "RunesGathered"));
        }

        [UnityTest]
        public IEnumerator TempleRestoresLegacyMarkedEnemiesWithOrdinaryRareDropChance()
        {
            yield return LoadTempleFloor(4, 5);
            yield return null;
            Assert.IsFalse(Enemies.Cast<Component>().Any(enemy => (bool)Read(enemy, "IsRare")));
            var cell = Read(Cell(Enemies[0]), "Number");
            var health = Read(Enemies[0], "XP");
            var pack = JsonUtility.ToJson(Read(ProfileForParty(), "Pack"));
            pack = pack.Replace("\\\"Rare\\\":false", "\\\"Rare\\\":true,\\\"Keeper\\\":true");
            StringAssert.Contains("\\\"Keeper\\\":true", pack);
            Call(ProfileForParty(), "ChangeProperty", "pack", pack);
            yield return ReopenTurn(true);
            yield return Ready();
            var restored = Enemies.Cast<Component>().Single(actor => cell.Equals(Read(Cell(actor), "Number")));
            Assert.AreEqual(health, Read(restored, "XP"));
            Assert.AreEqual(true, Read(restored, "IsRare"));
            Assert.IsTrue(restored.transform.Find("Rare"));
            var book = GameType("DataBook");
            var values = (IDictionary)book.GetField("_data", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            try
            {
                values["rare.stoneChance"] = "0";
                var stones = TeamValue("Stones");
                Damage(restored, 999);
                Damage(restored, 999);
                Assert.AreEqual(stones, TeamValue("Stones"));
            }
            finally
            {
                book.GetMethod("Reload").Invoke(null, null);
            }
        }

        [UnityTest]
        public IEnumerator VikingStartsWithBothFinalTempleTalents() => StartWithTempleGifts(false);

        [UnityTest]
        public IEnumerator ArcherStartsWithBothFinalTempleTalents() => StartWithTempleGifts(true);

        private IEnumerator StartWithTempleGifts(bool archer)
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", archer, 5);
            var skills = Read(Read(Hero, "Build"), "Skills");
            Assert.AreEqual(5, Read(skills, "ThorLeft"));
            foreach (string name in new[] { "Thor", "CheatDeath" })
            {
                Assert.AreEqual(1, Call(skills, "Rank", System.Enum.Parse(GameType("Feat"), name)));
                CollectionAssert.Contains(KnownTalents, "feat." + name);
                Assert.IsTrue(GameObject.Find("Learned-feat." + name));
            }
            Assert.IsTrue(CanPress("Thor"));
            Assert.IsFalse(CanPress("Reroll"));
            Assert.AreEqual(0, Read(ExpeditionState(), "RerollsSpent"));
            yield return Snapshot(archer ? "temple-start-archer" : "temple-start-viking");
        }

        [UnityTest]
        public IEnumerator ThunderHitsAtRangeWithoutAdvancingTheTurnAndKeepsChargesOnReload()
        {
            yield return LoadTempleFloor(4, 19);
            var foe = Enemies.Cast<Component>().OrderByDescending(enemy => HexDistance(Cell(Hero), Cell(enemy))).First();
            Assert.Greater(HexDistance(Cell(Hero), Cell(foe)), 1);
            foe.GetType().GetField("_xp", Members).SetValue(foe, 54);
            var build = Read(Hero, "Build");
            var skills = Read(build, "Skills");
            var feat = System.Enum.Parse(GameType("Feat"), "Thor");
            Assert.AreEqual(3, Read(skills, "ThorLeft"));
            Call(build, "Empower", 3, 10);
            var health = Read(Hero, "XP");
            var location = Cell(foe);
            var speed = Read(Call(Hero, "CaptureTurn"), "SpeedRemaining");
            PressVisibleButton("Thor");
            Tap(location);
            yield return Ready();
            Assert.AreSame(location, Cell(foe));
            Assert.AreEqual(29, Read(foe, "XP"));
            Assert.AreEqual(health, Read(Hero, "XP"));
            Assert.AreEqual(3, Read(build, "EmpoweredTurns"));
            Assert.AreEqual(speed, Read(Call(Hero, "CaptureTurn"), "SpeedRemaining"));
            Assert.AreEqual(2, Read(skills, "ThorLeft"));
            Assert.AreEqual(0, Call(skills, "Remaining", feat));
            yield return ReopenTurn();
            yield return Ready();
            var loaded = Read(Read(Hero, "Build"), "Skills");
            Assert.AreEqual(2, Read(loaded, "ThorLeft"));
            Assert.AreEqual(0, Call(loaded, "Remaining", feat));
            Assert.IsFalse(CanPress("Thor"));
        }

        [UnityTest]
        public IEnumerator TempleCannotSpendThunderOnGuardian() => CheckThunderBoss(20);

        [UnityTest]
        public IEnumerator TempleCannotSpendThunderOnJarl() => CheckThunderBoss(50);

        [UnityTest]
        public IEnumerator TempleCannotSpendThunderOnLord() => CheckThunderBoss(100);

        private IEnumerator CheckThunderBoss(int floor)
        {
            yield return LoadTempleFloor(4, floor);
            var boss = Enemies.Cast<Component>().First(actor => actor.GetType().Name == "DungeonBoss");
            var health = Read(boss, "XP");
            var skills = Read(Read(Hero, "Build"), "Skills");
            PressVisibleButton("Thor");
            Assert.IsFalse((bool)FieldCall("ThunderTarget", Cell(boss)));
            Assert.AreEqual(3, Read(skills, "ThorLeft"));
            Assert.AreEqual(health, Read(boss, "XP"));
        }

        [UnityTest]
        public IEnumerator FinalTempleRerollsTwiceAndRestoresTheExactEpicHand()
        {
            yield return LoadTempleFloor(5, 26);
            yield return OpenRewardChoice();
            string[] Ids() => RewardButtons().Select(b => (string)Read(RewardOf(b), "Id")).ToArray();
            for (int roll = 0; roll <= 2; roll++)
            {
                Assert.IsTrue(RewardButtons().Any(b => Read(RewardOf(b), "Rarity").ToString() == "Epic"));
                Assert.AreEqual(roll, Read(ExpeditionState(), "RerollsSpent"));
                Assert.AreEqual(roll < 2, CanPress("Reroll"));
                CollectionAssert.DoesNotContain(Ids(), "feat.Thor");
                if (roll == 2) break;
                PressVisibleButton("Reroll");
                var choices = Ids();
                yield return ReopenTurn(true);
                yield return Until(() => CanPress("InspectBoard"), "resume the rerolled cards");
                CollectionAssert.AreEqual(choices, Ids());
            }
        }

        [UnityTest]
        public IEnumerator TempleRescueBlocksFollowUpHitsEvenAcrossReloadsAndEndsOnTheNextTurn()
        {
            yield return LoadTempleFloor(5, 27);
            Damage(Hero, 1);
            Assert.AreEqual(0, Read(Read(Read(Hero, "Build"), "Skills"), "RescueFloor"));
            Damage(Hero, 999);
            Assert.AreEqual(32, Read(Read(Read(Hero, "Build"), "Skills"), "RescueFloor"));
            Damage(Hero, 999);
            Assert.AreEqual(1, Read(Hero, "XP"));
            Assert.AreEqual(true, Read(Hero, "IsAlife"));
            Assert.AreEqual(false, Read(ExpeditionState(), "Revived"));
            yield return Snapshot("temple-saved");
            yield return ReadDiscoveries();
            yield return ReopenTurn();
            var build = Read(Hero, "Build");
            Assert.AreEqual(32, Read(Read(build, "Skills"), "RescueFloor"));
            Damage(Hero, 999);
            Assert.AreEqual(1, Read(Hero, "XP"));
            Call(build, "EndTurn");
            Assert.AreEqual(false, Read(Read(build, "Skills"), "Rescued"));
            Damage(Hero, 999);
            yield return Until(() => CanPress("VisitHub"), "the second fatal attack ends the run without SDK");
        }

        private static int TempleConstructionCost => (int)GameType("HubConstruction")
            .GetMethod("Cost", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { 4 });

        [UnityTest]
        public IEnumerator EveryTempleUpgradeTransformsTheSquareAndPersistsTheNewBuilding()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""guide.HubTour"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            UnlockHub();
            FundHub(TempleConstructionCost + 9300);
            GameType("Fellowship").GetMethod("AddStones").Invoke(null, new object[] { 25 });
            OpenMarketAfterDeath();
            yield return null;
            string SpriteName(string path) => GameObject.Find(path).GetComponent<Image>().sprite.name;
            Assert.AreEqual("Construction3", SpriteName("VikingTemple/Stall"));
            PressVisibleButton("VikingTemple");
            yield return Until(() => CanPress("Construct"), "reach the temple");
            PressVisibleButton("Construct");
            yield return CloseBuildingLesson("Храм викингов");
            Assert.AreEqual("TempleStages0", SpriteName("Counter/Temple"));
            Assert.AreEqual(9300, ExpeditionValue("Gold"));
            yield return null;
            PressVisibleButton("Gift-2");
            Assert.IsFalse(GameObject.Find("RaiseTemple"));
            Click("Dismiss");
            yield return null;
            var row = GameObject.Find("Gift-1");
            var hover = row.transform.Find("FocusFrame").GetComponent<Image>();
            var pointer = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(row, pointer, ExecuteEvents.pointerEnterHandler);
            Assert.IsTrue(hover.enabled);
            yield return Snapshot("temple-hover");
            ExecuteEvents.Execute(row, pointer, ExecuteEvents.pointerExitHandler);
            Assert.IsFalse(hover.enabled);
            PressVisibleButton("Gift-1");
            DragOutOfHubDialog("RaiseTemple", "ConfirmGift");
            Assert.AreEqual(9300, ExpeditionValue("Gold"));
            Click("CancelGift");
            for (int level = 1; level <= 5; level++)
            {
                if (level == 5)
                {
                    Time.timeScale = 1;
                }
                yield return null;
                PressVisibleButton("Gift-" + level);
                yield return null;
                if (level == 3) yield return Snapshot("temple-confirm");
                PressVisibleButton("RaiseTemple");
                Assert.IsTrue(GameObject.Find("TempleUpgrade"));
                Assert.AreEqual("TempleStages" + (level - 1), SpriteName("VikingTemple/Stall"));
                if (level == 5)
                {
                    yield return Until(() => SpriteName("VikingTemple/Stall") == "TempleStages5", "the new roof");
                    yield return new WaitForSeconds(.37f);
                    Assert.AreEqual(12, GameObject.Find("Sparks").transform.childCount);
                    yield return Snapshot("temple-changing");
                }
                yield return Until(() => CanPress("ShopBack"), "reopen after the transformation");
                Assert.AreEqual("TempleStages" + level, SpriteName("Counter/Temple"));
                Assert.AreEqual(level, Read(ExpeditionState(), "TempleLevel"));
                if (level != 2) continue;
                yield return null;
                var icon = GameObject.Find("Gift-3/TalentInfo");
                ExecuteEvents.ExecuteHierarchy(icon, pointer, ExecuteEvents.pointerDownHandler);
                Assert.IsTrue(GameObject.Find("Counter/CheatDeath"));
                yield return Snapshot("temple-talent");
                ExecuteEvents.ExecuteHierarchy(icon, pointer, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.ExecuteHierarchy(icon, pointer, ExecuteEvents.pointerClickHandler);
                Assert.IsFalse(GameObject.Find("ConfirmGift") || GameObject.Find("Counter/CheatDeath"));
                var stone = GameObject.Find("Stone-1");
                string wallet = TreeText("Wallet/Gold");
                ExecuteEvents.Execute(stone, pointer, ExecuteEvents.pointerEnterHandler);
                Assert.AreEqual("TempleStages1", SpriteName("Counter/Temple"));
                Assert.AreEqual(2, Read(ExpeditionState(), "TempleLevel"));
                Assert.AreEqual(wallet, TreeText("Wallet/Gold"));
                yield return Snapshot("temple-preview");
                ExecuteEvents.Execute(stone, pointer, ExecuteEvents.pointerExitHandler);
                Assert.AreEqual("TempleStages2", SpriteName("Counter/Temple"));
                EventSystem.current.SetSelectedGameObject(stone);
                Assert.AreEqual("TempleStages1", SpriteName("Counter/Temple"));
                ExecuteEvents.Execute(stone, pointer, ExecuteEvents.cancelHandler);
                Assert.AreEqual("TempleStages2", SpriteName("Counter/Temple"));
                EventSystem.current.SetSelectedGameObject(null);
                ExecuteEvents.Execute(GameObject.Find("Stone-4"), pointer, ExecuteEvents.pointerDownHandler);
                Assert.AreEqual("TempleStages2", SpriteName("Counter/Temple"));
            }
            Assert.AreEqual(0, ExpeditionValue("Gold"));
            Assert.IsFalse(GameObject.Find("RaiseTemple"));
            yield return Snapshot("temple-max");
            Assert.AreEqual("TempleParts20", SpriteName("Wall/ShopBack/Cross"));
            PressVisibleButton("ShopBack");
            yield return Snapshot("temple-square");
            Click("HubBack");
            yield return null;
            var loaded = System.Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            Assert.AreEqual(5, Read(Read(Read(loaded, "Pack"), "Journey"), "TempleLevel"));
            OpenMarketAfterDeath();
            Assert.AreEqual("TempleStages5", SpriteName("VikingTemple/Stall"));
            Assert.IsFalse(GameObject.Find("TempleUpgrade"));
        }

        [UnityTest]
        public IEnumerator FullyTrainedHeroStillGetsFiveDifferentRewards()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            var state = ExpeditionState();
            state.GetType().GetField("HighestBoss").SetValue(state, 20);
            state.GetType().GetField("TempleLevel").SetValue(state, 2);
            Call(Hero, "ChoosePath", System.Enum.Parse(GameType("HeroPath"), "Guardian"));
            var build = Read(Hero, "Build");
            var skills = Read(build, "Skills");
            foreach (var feat in System.Enum.GetValues(GameType("Feat")))
            {
                for (int i = 0; i < 4 && (bool)Call(skills, "CanLearn", feat); i++)
                {
                    Assert.AreEqual(true, Call(skills, "Learn", feat));
                }
            }
            foreach (string key in new[] { "Attack", "Support" })
            {
                var slot = System.Enum.Parse(GameType("PathTalent"), key);
                Call(build, "Upgrade", slot);
                Call(build, "Upgrade", slot);
                if (key == "Support") Call(build, "Upgrade", slot);
            }
            Call(Hero, "PlusMaxXP", 10);
            Call(Hero, "AddSpeed", 2);
            for (int i = 0; i < 10; i++)
            {
                Call(build, "UpgradeDamage");
                Call(build, "UpgradeHealth");
                Call(build, "UpgradeArmor");
            }
            yield return OpenRewardChoice();
            Call(Hero, "FullHeal");
            OfferTreeCards(99);
            yield return new WaitForSeconds(.65f);
            var cards = RewardButtons();
            CollectionAssert.AreEquivalent(new[] { "dash", "strike", "ward", "gold", "power" },
                cards.Select(b => (string)Read(RewardOf(b), "Id")).ToArray());
            CheckHandFits((Component)Read(Find("MSManager"), "rewardsManager"), cards);
            Assert.AreEqual(-252, ((RectTransform)cards[3].transform).anchoredPosition.x);
            Assert.AreEqual(252, ((RectTransform)cards[4].transform).anchoredPosition.x);
            foreach (var card in cards)
            {
                Assert.AreEqual("Разовая", TalentLabel(card.transform, "Visual/TalentLabel/Caption"));
                Assert.IsNotEmpty(RenderedRewardText(card));
            }
            Assert.IsFalse(CanPress("Reroll"), "An exhausted deck cannot offer another reward");
            Assert.AreEqual(0, Read(state, "RerollsSpent"));
            yield return Snapshot("temple-full-build");
            TreeCard("power").onClick.Invoke();
            yield return Ready();
            Assert.AreEqual(3, Read(build, "EmpoweredTurns"));
            Assert.AreEqual(2, Read(build, "ExtraDamage"));
        }

        [UnityTest]
        public IEnumerator TempleAndBossAddTwoCardsBeforeRogersSeparateChoice()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"),
                @"{""newGame"":false,""guide.HubTour"":true,""guide.ShopLesson"":true,""guide.SkipBasics"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Assert.AreEqual(false, JourneyValue("Unlocked"));
            FundHub(TempleConstructionCost + 1500);
            Assert.AreEqual(false, JourneyValue("Unlocked"));
            UnlockHub();
            Assert.AreEqual(true, JourneyValue("Unlocked"));
            Assert.AreEqual(false, JourneyValue("BossReward"));
            yield return null;
            OpenMarketAfterDeath();
            yield return null;
            PressVisibleButton("VikingTemple");
            Assert.IsFalse(CanPress("RaiseTemple"));
            yield return Until(() => CanPress("Construct"), "automatic approach to the temple");
            PressVisibleButton("Construct");
            yield return CloseBuildingLesson("Храм викингов");
            yield return null;
            yield return Snapshot("temple");
            PressVisibleButton("Gift-1");
            yield return null;
            PressVisibleButton("RaiseTemple");
            yield return Until(() => CanPress("ShopBack"), "return from the refreshed square");
            Assert.AreEqual(1, Read(ExpeditionState(), "TempleLevel"));
            Assert.AreEqual(1000, ExpeditionValue("Gold"));
            Assert.Greater(GameObject.Find("Gift-2/Price").GetComponent<Graphic>().color.g, .8f);
            Assert.Less(GameObject.Find("Gift-2/Stones").GetComponent<Graphic>().color.g, .6f);
            PressVisibleButton("Gift-2");
            Assert.IsFalse(GameObject.Find("RaiseTemple"));
            Assert.IsTrue(GameObject.Find("Alert"));
            yield return new WaitForSeconds(.25f);
            yield return Snapshot("temple-shortage");
            DragOutOfHubDialog("Dismiss", "Alert");
            Click("Dismiss");
            Assert.IsFalse(GameObject.Find("TempleUpgrade"));
            Assert.AreEqual(1, Read(ExpeditionState(), "TempleLevel"));
            Click("ShopBack");
            yield return ApproachShop("Depart");
            yield return Loaded("SampleScene");
            yield return Ready();
            yield return OpenRewardChoice();
            Assert.AreEqual(4, RewardButtons().Length);
            var state = ExpeditionState();
            state.GetType().GetField("HighestBoss").SetValue(state, 20);
            state.GetType().GetField("Bone").SetValue(state, true);
            Rescue(2);
            GameType("Fellowship").GetMethod("Select").Invoke(null, new object[] { 2 });
            OfferTreeCards(10);
            yield return new WaitForSeconds(.65f);
            var cards = RewardButtons();
            Assert.AreEqual(6, cards.Length);
            Assert.AreEqual("roger", Read(RewardOf(cards[5]), "Id"));
            Assert.AreEqual("Усиление", TalentLabel(cards[5].transform, "Visual/TalentLabel/Caption"));
            Assert.AreSame(cards[5], cards[2].navigation.selectOnDown);
            Assert.AreSame(cards[1], cards[4].navigation.selectOnUp);
            foreach (var card in cards)
            {
                Assert.IsNotEmpty(RenderedRewardText(card));
            }
            Assert.GreaterOrEqual(cards.Count(card => card.transform.Find("Visual/TalentSeal").gameObject.activeSelf), 3);
            CheckHandFits((Component)Read(Find("MSManager"), "rewardsManager"), cards);
            yield return Snapshot("temple-six-cards");
        }
    }
}
#endif
