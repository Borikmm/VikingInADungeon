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
            yield return Until(() => CanPress("VisitHub"), "rune income opens the hub");
            Assert.AreEqual(500, ExpeditionValue("Gold"));
            Assert.AreEqual(false, JourneyValue("BossReward"));
            Assert.AreEqual(0, Read(state, "RunesGathered"));
            Assert.IsNull(GameObject.Find("HubUnlock"));
            yield return Until(() => TreeText("LootSummary").EndsWith("+500"), "complete both income rows");
            yield return Snapshot("temple-defeat");
        }

        [UnityTest]
        public IEnumerator RestartOpensTheHubOnlyOnceTheFinalRunePaymentUnlocksIt()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            var first = Find("MSManager");
            Click("Pause");
            yield return null; // The active canvas must register Restart with GraphicRaycaster.
            PressVisibleButton("PausePanel/Restart");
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
            yield return Loaded("Menu");
            Assert.IsTrue(CanPress("SkipTour"));
            Assert.AreEqual(500, ExpeditionValue("Gold"));
            Assert.AreEqual(0, Read(state, "RunesGathered"));
            Assert.AreEqual(0, Read(Read(state, "Income"), "Other"));
            Click("SkipTour");
            Click("ConfirmSkip");
            Click("HubDepart");
            yield return Until(() => CanPress("ConfirmDepart"), "arrive at the gate");
            Click("ConfirmDepart");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(500, ExpeditionValue("Gold"));
            Assert.AreEqual(1, JourneyValue("CurrentFloor"));
        }

        [UnityTest]
        public IEnumerator RestartFromAPassageKeepsGearAndClearsTheCheckpoint()
        {
            yield return LoadAtHall(21);
            PrepareBuiltHub();
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 900 });
            var expedition = GameType("Expedition");
            foreach (var id in new[] { "axe1", "insurance" })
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
            yield return Loaded("Menu");
            Assert.IsTrue(CanPress("HubBack"));
            Assert.AreEqual(1, JourneyValue("NextFloor"));
            Assert.AreEqual(gold, ExpeditionValue("Gold"));
            Assert.AreEqual("axe1", Read(ExpeditionValue("Axe"), "Id"));
            Assert.AreEqual("insurance", Read(((IList)ExpeditionValue("Bag"))[0], "Id"));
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
            Assert.AreEqual(1306, ExpeditionValue("Gold"));
            Assert.AreEqual("Этаж 25    •    Рекорд 0", TreeText("Canvas/GameOverPanel/Score"));
            yield return Until(() => TreeText("LootSummary").EndsWith("+72"), "all six sources included");
            var lines = GameObject.Find("GameOverPanel").GetComponentsInChildren<Transform>()
                .Where(line => line.name == "IncomeAmount")
                .Select(line => Read(line.GetComponent("TextMeshProUGUI"), "text")).ToArray();
            CollectionAssert.AreEqual(new[] { "+9", "+9", "+10", "+25", "+12", "+7" }, lines);
            yield return Snapshot("defeat-all-sources");
            Click("VisitHub");
            yield return Loaded("Menu");
            Assert.AreEqual(1306, ExpeditionValue("Gold"));
            var loaded = System.Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            Assert.AreEqual(1306, Read(Read(loaded, "Pack"), "Gold"));
        }

        [UnityTest]
        public IEnumerator EveryTempleUpgradeTransformsTheSquareAndPersistsTheNewBuilding()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""guide.HubTour"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 9600 });
            GameType("Fellowship").GetMethod("AddStones").Invoke(null, new object[] { 25 });
            OpenMarketAfterDeath();
            yield return null;
            string SpriteName(string path) => GameObject.Find(path).GetComponent<Image>().sprite.name;
            Assert.AreEqual("Construction3", SpriteName("VikingTemple/Stall"));
            PressVisibleButton("VikingTemple");
            yield return Until(() => CanPress("Construct"), "reach the temple");
            PressVisibleButton("Construct");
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
            Assert.IsTrue(GameObject.Find("Wall/ShopBack/Cross"));
            PressVisibleButton("ShopBack");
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
            state.GetType().GetField("TempleLevel").SetValue(state, 1);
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
            Assert.AreEqual(true, JourneyValue("Unlocked"));
            Assert.AreEqual(false, JourneyValue("BossReward"));
            yield return null;
            OpenMarketAfterDeath();
            yield return null;
            PressVisibleButton("VikingTemple");
            Assert.IsFalse(CanPress("RaiseTemple"));
            yield return Until(() => CanPress("Construct"), "automatic approach to the temple");
            PressVisibleButton("Construct");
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
            Assert.GreaterOrEqual(cards.Count(card => card.transform.Find("TalentSeal").gameObject.activeSelf), 3);
            CheckHandFits((Component)Read(Find("MSManager"), "rewardsManager"), cards);
            yield return Snapshot("temple-six-cards");
        }
    }
}
#endif
