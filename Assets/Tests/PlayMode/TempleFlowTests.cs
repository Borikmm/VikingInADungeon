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
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 497 });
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

            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 497 });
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
            Assert.AreEqual(1300, ExpeditionValue("Gold"));
            Assert.AreEqual("Этаж 25    •    Рекорд 0", TreeText("Canvas/GameOverPanel/Score"));
            yield return Until(() => TreeText("LootSummary").EndsWith("+66"), "all six sources included");
            var lines = GameObject.Find("GameOverPanel").GetComponentsInChildren<Transform>()
                .Where(line => line.name == "IncomeAmount")
                .Select(line => Read(line.GetComponent("TextMeshProUGUI"), "text")).ToArray();
            CollectionAssert.AreEqual(new[] { "+9", "+9", "+10", "+25", "+6", "+7" }, lines);
            yield return Snapshot("defeat-all-sources");
            Click("VisitHub");
            yield return Loaded("Menu");
            Assert.AreEqual(1300, ExpeditionValue("Gold"));
            var loaded = System.Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            Assert.AreEqual(1300, Read(Read(loaded, "Pack"), "Gold"));
        }

        private IEnumerator LoadTempleFloor(int level, int floor)
        {
            yield return LoadAtHall(floor);
            var state = ExpeditionState();
            state.GetType().GetField("TempleLevel").SetValue(state, level);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(floor, JourneyValue("CurrentFloor"));
            Assert.AreEqual(0, ExpeditionValue("ExtraHealth"));
            Assert.AreEqual(0, ExpeditionValue("AxePower"));
        }

        [UnityTest]
        public IEnumerator TempleLeavesTheSecondRuneOnTheFieldAfterSaving()
        {
            yield return LoadTempleFloor(3, 21);
            Component[] Twins() => LandscapeCells().Select(c => (Component)Read(c, "Pickup"))
                .Where(item => item && (bool)Read(item, "Linked")).ToArray();
            if (Twins().Length == 0)
            {
                // A fresh test profile need not have the crate quest yet.
                var layout = System.Activator.CreateInstance(GameType("FieldLayout"), Members, null, new object[] { Map }, null);
                Call(layout, "Pair");
            }
            var runes = Twins();
            Assert.AreEqual(2, runes.Length);
            var secondCell = Read(Read(runes[1], "_cell"), "Number");
            Assert.AreEqual(true, Call(runes[0], "Collect", true));
            Assert.AreEqual(false, Read(runes[1], "Linked"));
            Assert.AreEqual(true, Read(runes[1], "Available"));
            yield return null;
            Assert.IsFalse(runes[1].transform.Find("Linked fire"));
            yield return ReopenTurn();
            var cell = Call(Map, "GetCellWithNumber", secondCell);
            var other = Read(cell, "Pickup");
            Assert.AreEqual(false, Read(other, "Linked"));
            Assert.AreEqual(1, Read(ExpeditionState(), "RunesGathered"));
            Assert.AreEqual(true, Call(other, "Collect", true));
            Assert.AreEqual(2, Read(ExpeditionState(), "RunesGathered"));
            Assert.AreEqual(1, Read(Read(Hero, "Build"), "StrikeRunes"));
            Assert.AreEqual(1, Read(Read(Hero, "Build"), "ShieldRunes"));
        }

        [UnityTest]
        public IEnumerator TempleKeeperReturnsInTheSameCellAndAlwaysDropsOneStone()
        {
            yield return LoadTempleFloor(4, 25);
            Component Keeper() => Enemies.Cast<Component>().Single(actor => (bool)Read(actor, "IsKeeper"));
            var keeper = Keeper();
            Assert.IsTrue((bool)Read(keeper, "IsRare"));
            Assert.AreEqual("TempleMarks1", keeper.transform.Find("Rare").GetComponent<SpriteRenderer>().sprite.name);
            var number = Read(Cell(keeper), "Number");
            var health = Read(keeper, "XP");
            yield return Snapshot("temple-keeper");
            yield return ReopenTurn();
            keeper = Keeper();
            Assert.AreEqual(number, Read(Cell(keeper), "Number"));
            Assert.AreEqual(health, Read(keeper, "XP"));
            Assert.AreEqual("TempleMarks1", keeper.transform.Find("Rare").GetComponent<SpriteRenderer>().sprite.name);
            var book = GameType("DataBook");
            var values = (IDictionary)book.GetField("_data", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            try
            {
                values["rare.stoneChance"] = "0";
                values["rare.stones"] = "1";
                int stones = (int)TeamValue("Stones");
                Damage(keeper, 999);
                Damage(keeper, 999);
                Assert.AreEqual(stones + 1, TeamValue("Stones"));
            }
            finally
            {
                book.GetMethod("Reload").Invoke(null, null);
            }
        }

        [UnityTest]
        public IEnumerator TempleSavesTheLastRedHeartOnlyOnceAcrossReloads()
        {
            yield return LoadTempleFloor(5, 27);
            Assert.IsFalse(Enemies.Cast<Component>().Any(actor => (bool)Read(actor, "IsKeeper")));
            Damage(Hero, 1);
            Assert.AreEqual(false, Read(ExpeditionState(), "ValhallaUsed"));
            Damage(Hero, 999);
            Assert.AreEqual(true, Read(ExpeditionState(), "ValhallaUsed"));
            Assert.AreEqual(1, Read(Hero, "XP"));
            Assert.AreEqual(true, Read(Hero, "IsAlife"));
            Assert.AreEqual(false, Read(ExpeditionState(), "Revived"));
            yield return Snapshot("temple-saved");
            yield return ReadDiscoveries();
            yield return ReopenTurn();
            Assert.AreEqual(true, Read(ExpeditionState(), "ValhallaUsed"));
            Assert.AreEqual(1, Read(Hero, "XP"));
            Damage(Hero, 999);
            yield return Until(() => CanPress("VisitHub"), "the second fatal attack ends the run without SDK");
            Assert.AreEqual(false, Read(ExpeditionState(), "ValhallaUsed"));
        }

        [UnityTest]
        public IEnumerator EveryTempleUpgradeTransformsTheSquareAndPersistsTheNewBuilding()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""guide.HubTour"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            UnlockHub();
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 9600 });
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
                PressVisibleButton("RaiseTemple");
                Assert.IsTrue(GameObject.Find("TempleUpgrade"));
                Assert.AreEqual("TempleStages" + (level - 1), SpriteName("VikingTemple/Stall"));
                if (level == 5)
                {
                    yield return Until(() => SpriteName("VikingTemple/Stall") == "TempleStages5", "the new roof");
                    yield return Snapshot("temple-changing");
                }
                yield return Until(() => CanPress("ShopBack"), "reopen after the transformation");
                Assert.AreEqual("TempleStages" + level, SpriteName("Counter/Temple"));
                Assert.AreEqual(level, Read(ExpeditionState(), "TempleLevel"));
            }
            Assert.AreEqual(0, ExpeditionValue("Gold"));
            Assert.IsFalse(GameObject.Find("RaiseTemple"));
            yield return Snapshot("temple-max");
            Assert.AreEqual("TempleMarks0", SpriteName("Wall/ShopBack/Cross"));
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
            Assert.AreEqual(false, Read(state, "RerollUsed"));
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
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 1800 });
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
            Assert.AreEqual("Construction4", GameObject.Find("Gift-2/PriceFrame").GetComponent<Image>().sprite.name);
            Assert.AreEqual("Construction5", GameObject.Find("Gift-2/GemFrame").GetComponent<Image>().sprite.name);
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
