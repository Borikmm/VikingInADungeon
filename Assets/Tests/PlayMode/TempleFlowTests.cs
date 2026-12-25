#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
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
            yield return new WaitForSeconds(.45f);
            yield return Snapshot("temple-defeat");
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
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 1500 });
            Assert.AreEqual(true, JourneyValue("Unlocked"));
            Assert.AreEqual(false, JourneyValue("BossReward"));
            yield return null;
            OpenMarketAfterDeath();
            Click("VikingTemple");
            Assert.IsFalse(CanPress("RaiseTemple"));
            yield return WalkInHub(6, 1);
            PressVisibleButton("VikingTemple");
            yield return Snapshot("temple");
            PressVisibleButton("RaiseTemple");
            yield return null;
            Assert.AreEqual(1, Read(ExpeditionState(), "TempleLevel"));
            Assert.AreEqual(1000, ExpeditionValue("Gold"));
            Assert.IsFalse(GameObject.Find("RaiseTemple").GetComponent<Button>().interactable);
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
