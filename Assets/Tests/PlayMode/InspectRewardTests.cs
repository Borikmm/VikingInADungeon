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

            float previousSpeed = Time.timeScale;
            Time.timeScale = 1.5f;
            cards.Single(b => (string)Read(RewardOf(b), "Name") == "Оберег").onClick.Invoke();
            yield return Until(() => CanPress("LessonOK"), "first blue hearts");
            Assert.IsNotNull(GameObject.Find("Guide-Armor"));
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            var plate = GameObject.Find("Guide-Armor/GuideCard/Example/Health").transform;
            var lost = plate.Find("Spent/Blue");
            var red = plate.Cast<Transform>().Where(p => p.name == "Red").ToArray();
            Assert.AreEqual(3, red.Length);
            yield return Until(() => lost.localScale.x < .1f, "blue heart absorbs hit");
            Assert.IsTrue(red.All(icon => icon.gameObject.activeSelf && icon.localScale.x > .95f));
            yield return Snapshot("armor-hit");
            yield return Until(() => lost.localScale.x > .99f, "armor regenerates on descent");
            Assert.AreEqual("Новый этаж", Read(GameObject.Find("GuideCard/Example/Change")
                .GetComponent("TextMeshProUGUI"), "text"));
            yield return Snapshot("armor-refill");
            Click("LessonOK");
            Time.timeScale = previousSpeed;
            yield return Until(() => !GameObject.Find("Guide-Armor"), "armor dismissed");
            yield return Ready();
            var build = Read(Hero, "Build");
            var hp = Read(Hero, "XP");
            Assert.AreEqual(2, Read(build, "Ward"));
            Assert.IsNotNull(GameObject.Find("WardHeart"));
            Click("Help");
            Click("Replay-Armor");
            yield return Until(() => CanPress("LessonOK"), "replay armor");
            yield return ReturnToBook("LessonOK");
            Click("LessonsBack");
            yield return Ready();
            Assert.IsNull(GameObject.Find("Guide-Armor"));
            Assert.AreEqual(2, Read(build, "Ward"));
            Assert.AreEqual(hp, Read(Hero, "XP"));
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
            yield return Until(() => CanPress("GuideContinue"), "class during inspection");
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            Assert.IsNull(GameObject.Find("GuideOK"));
            Click("GuideContinue");
            Click("GuideOK");
            yield return Until(() => !GameObject.Find("InspectPath"), "back to inspection");
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            Click("BackToRewards");
            Assert.AreEqual(3, RewardButtons().Length);
        }

        [UnityTest]
        public IEnumerator EachHealingCardKeepsItsOwnRarityAndRestoresItsListedAmount()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            var panel = (Component)Read(Find("MSManager"), "rewardsManager");
            panel.gameObject.SetActive(true);
            foreach (var (floor, id, amount, rarity) in new[]
            {
                (1, "heal2", 2, "Common"), (6, "heal3", 3, "Unusual"),
                (21, "heal4", 4, "Rare"), (49, "heal4", 4, "Rare"), (14, "heal3", 3, "Unusual")
            })
            {
                int lost = (int)Read(Hero, "XP") - 1;
                Damage(Hero, lost);
                Assert.AreEqual(1, Read(Hero, "XP"));
                Call(panel, "SetRewards", floor);
                var cards = RewardButtons().Select(RewardOf).ToArray();
                Assert.AreEqual(3, cards.Length);
                var healing = cards.Single(option => ((string)Read(option, "Id")).StartsWith("heal"));
                Assert.AreEqual(id, Read(healing, "Id"));
                Assert.AreEqual(rarity, Read(healing, "Rarity").ToString());
                StringAssert.Contains(amount.ToString(), (string)Read(healing, "Effect"));
                Call(healing, "Action");
                Assert.AreEqual(1 + amount, Read(Hero, "XP"));
            }
        }

        [UnityTest]
        public IEnumerator RogerKeepsTheThreeUsualChoicesAndCanBeTrainedOncePerReward()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            var state = ExpeditionState();
            state.GetType().GetField("Bone").SetValue(state, true);
            Rescue(2);
            GameType("Fellowship").GetMethod("Select").Invoke(null, new object[] { 2 });
            yield return OpenRewardChoice();
            var panel = (Component)Read(Find("MSManager"), "rewardsManager");
            Call(panel, "SetRewards", 4);
            Assert.AreEqual(3, RewardButtons().Length);
            Assert.IsTrue(RewardButtons().All(button => (bool)Read(RewardOf(button), "IsPath")));

            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            foreach (int floor in new[] { 22, 23, 24, 26, 99 })
            {
                Call(panel, "SetRewards", floor);
                var ids = RewardButtons().Select(button => (string)Read(RewardOf(button), "Id")).ToArray();
                Assert.AreEqual(4, ids.Distinct().Count());
                Assert.AreEqual("roger", ids[3]);
                if (floor == 22)
                {
                    CollectionAssert.IsSubsetOf(new[] { "riposte1", "bastion1" }, ids);
                }
                if (floor == 26)
                {
                    CollectionAssert.Contains(ids, "speed1");
                }
            }
            yield return null;
            Canvas.ForceUpdateCanvases();
            var cards = RewardButtons();
            var bounds = ((RectTransform)panel.transform).rect;
            float left = bounds.xMin;
            foreach (var card in cards)
            {
                var corners = new Vector3[4];
                ((RectTransform)card.transform).GetWorldCorners(corners);
                var start = panel.transform.InverseTransformPoint(corners[0]);
                var end = panel.transform.InverseTransformPoint(corners[2]);
                Assert.Greater(start.x, left);
                Assert.Less(end.x, bounds.xMax);
                Assert.Greater(start.y, bounds.yMin);
                Assert.Less(end.y, bounds.yMax);
                left = end.x;
            }
            yield return Snapshot("rewards-roger");
            Click("InspectBoard");
            Click("BackToRewards");
            CollectionAssert.AreEqual(cards, RewardButtons());
            cards[3].onClick.Invoke();
            cards[3].onClick.Invoke();
            yield return Ready();
            Assert.AreEqual(1, Read(state, "Roger"));
            Assert.AreEqual(1, Read(state, "RogerPower"));
            Assert.AreEqual(2, Read(Find("MSManager"), "Floor"));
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
