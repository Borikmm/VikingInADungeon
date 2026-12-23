#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static Button[] RewardButtons() =>
            GameObject.Find("Canvas/RewardsPanel/Grid").GetComponentsInChildren<Button>();

        private static object RewardOf(Button button) =>
            Read(button.GetComponent(GameType("RewardCard")), "_reward");

        private static IEnumerator OpenRewardChoice()
        {
            yield return ClearWave();
            var stairs = ((int, int))Read(Model, "StairPosition");
            Tap(Call(Map, "GetCellWithXY", stairs.Item1, stairs.Item2));
            yield return Until(() => CanPress("InspectBoard") && !(bool)Read(Presenter, "ReadingStory"),
                "end of floor rewards");
        }

        [UnityTest]
        public IEnumerator InspectReturnsToTheSameChoicesAndWardCatchesDamageBeforeHealth()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            yield return OpenRewardChoice();
            var cards = RewardButtons();
            var offers = cards.Select(RewardOf).ToArray();
            CollectionAssert.AreEquivalent(new[] { "Common", "Unusual", "Rare" },
                offers.Select(option => Read(option, "Rarity").ToString()));
            Assert.AreEqual(3, cards.Select(button => button.transform.Find("TypeBand")
                .GetComponent<Image>().color).Distinct().Count());

            bool navigation = EventSystem.current.sendNavigationEvents;
            Click("InspectBoard");
            Assert.IsFalse(EventSystem.current.sendNavigationEvents);
            Assert.IsNull(Find("RewardCard"));
            Assert.IsFalse((bool)Read(Hero, "CanUseItem"));
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            var here = Cell(Hero);
            Tap(Cell(Hero));
            Assert.AreSame(here, Cell(Hero));
            cards[0].onClick.Invoke();
            Assert.IsTrue(CanPress("BackToRewards"));
            Click("BackToRewards");
            Assert.AreEqual(navigation, EventSystem.current.sendNavigationEvents);
            CollectionAssert.AreEqual(offers, RewardButtons().Select(RewardOf));

            cards.Single(b => (string)Read(RewardOf(b), "Name") == "Оберег").onClick.Invoke();
            yield return Ready();
            var build = Read(Hero, "Build");
            var hp = Read(Hero, "XP");
            Assert.AreEqual(2, Read(build, "Ward"));
            Assert.IsNotNull(GameObject.Find("WardHeart"));
            yield return Snapshot("blue-hearts");
            Damage(Hero, 1);
            Assert.AreEqual(hp, Read(Hero, "XP"));
            Assert.AreEqual(1, Read(build, "Ward"));

            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            yield return OpenRewardChoice();
            Click("InspectBoard");
            Assert.IsNotNull(GameObject.Find("Goals"));
            yield return Snapshot("inspect-board");
            Click("InspectClass");
            yield return Until(() => CanPress("GuideOK"), "class during inspection");
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            Click("GuideOK");
            yield return Until(() => !GameObject.Find("InspectPath"), "back to inspection");
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            Click("BackToRewards");
            Assert.AreEqual(3, RewardButtons().Length);
        }

        [UnityTest]
        public IEnumerator DashWaitsForActivationAndRareCardsUseTheirOwnGlow()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            yield return OpenRewardChoice();
            RewardButtons().Single(b => (string)Read(RewardOf(b), "Name") == "Рывок").onClick.Invoke();
            yield return Ready();
            var build = Read(Hero, "Build");
            Assert.IsFalse((bool)Read(build, "DashReady"));
            Click("Dash");
            Assert.IsTrue((bool)Read(build, "DashReady"));
            Click("Dash");
            Assert.IsFalse((bool)Read(build, "DashReady"));
            Click("Dash");
            yield return Snapshot("dash-ready");
            Tap(((IList)Read(Presenter, "GreenCells"))[0]);
            yield return Ready();
            Assert.AreEqual("None", Read(build, "Bonus").ToString());
            Assert.IsNull(GameObject.Find("Dash"));

            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            Call(build, "Upgrade", Enum.Parse(GameType("PathTalent"), "Attack"));
            var panel = (Component)Read(Find("MSManager"), "rewardsManager");
            panel.gameObject.SetActive(true);
            foreach (int floor in new[] { 6, 8 })
            {
                Call(panel, "SetRewards", floor);
                string expected = floor == 6 ? "Epic" : "Legendary";
                var card = RewardButtons().First(b => Read(RewardOf(b), "Rarity").ToString() == expected);
                Assert.IsTrue(card.transform.Find("Halo").gameObject.activeInHierarchy);
                Assert.IsTrue(card.transform.Find("Rarity").gameObject.activeInHierarchy);
                yield return Snapshot("rewards-" + expected);
            }
        }
    }
}
#endif
