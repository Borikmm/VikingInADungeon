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

        // Generate deterministic slates through the real weighted draw. Independent of the once-per-run temple reroll.
        private static Button[] DrawContaining(int floor, params string[] required)
        {
            var rng = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(517 + floor);
                for (int i = 0; i < 500; i++)
                {
                    OfferTreeCards(floor);
                    var cards = RewardButtons();
                    var ids = cards.Select(card => (string)Read(RewardOf(card), "Id")).ToArray();
                    Assert.AreEqual(ids.Length, ids.Distinct().Count());
                    if (required.All(ids.Contains))
                    {
                        return cards;
                    }
                }
                Assert.Fail($"Не предложены карты {string.Join(", ", required)} за этаж {floor}.");
                return null;
            }
            finally
            {
                UnityEngine.Random.state = rng;
            }
        }

        private static string RenderedRewardText(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var label = Read(button.GetComponent(GameType("RewardCard")), "_description");
            string text = (string)Read(label, "text");
            Assert.AreEqual(false, Read(label, "isTextOverflowing"), text);
            return text;
        }

        private static IEnumerator OpenRewardChoice()
        {
            yield return ClearWave();
            var stairs = ((int, int))Read(Model, "StairPosition");
            Tap(Call(Map, "GetCellWithXY", stairs.Item1, stairs.Item2));
            yield return Until(() => CanPress("InspectBoard") && !(bool)Read(Presenter, "ReadingStory"),
                "end of floor rewards");
        }

        [UnityTest]
        public IEnumerator TempleRerollReplacesAnOrdinaryDrawOnceAcrossFloors()
        {
            yield return LoadTempleFloor(2, 26);
            yield return OpenRewardChoice();
            string[] Ids() => RewardButtons().Select(b => (string)Read(RewardOf(b), "Id")).ToArray();
            var old = Ids();
            Click("InspectBoard");
            Assert.IsFalse(CanPress("Reroll"));
            Click("BackToRewards");
            yield return null;
            PressVisibleButton("Reroll");
            var current = Ids();
            Assert.IsEmpty(old.Intersect(current));
            Assert.IsFalse(CanPress("Reroll"));
            yield return ReopenTurn(true);
            yield return Until(() => CanPress("InspectBoard"), "resume rerolled rewards");
            CollectionAssert.AreEqual(current, Ids());
            Assert.IsFalse(CanPress("Reroll"));
            RewardButtons()[0].onClick.Invoke();
            yield return Until(() => (int)JourneyValue("CurrentFloor") == 27, "descend after reroll");
            yield return Ready();
            yield return OpenRewardChoice();
            Assert.IsFalse(CanPress("Reroll"));
        }

        [UnityTest]
        public IEnumerator InspectReturnsToTheSameChoicesAndWardCatchesDamageBeforeHealth()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            yield return OpenRewardChoice();
            var split = DrawContaining(1, "feat.Split").Single(b => (string)Read(RewardOf(b), "Id") == "feat.Split");
            yield return null;
            StringAssert.Contains("лишний урон", RenderedRewardText(split));
            StringAssert.Contains("урона</nobr>", RenderedRewardText(split));
            yield return Snapshot("rewards-split");

            var cards = DrawContaining(1, "ward", "dash", "strike");
            var offers = cards.Select(RewardOf).ToArray();
            Assert.IsTrue(offers.All(option => Read(option, "Rarity").ToString() == "Common"));
            yield return null;
            foreach (var card in cards)
            {
                Assert.IsTrue(card.transform.Find("Visual/TalentLabel").gameObject.activeInHierarchy);
                Assert.IsFalse(card.transform.Find("Visual/TalentSeal").gameObject.activeSelf);
                Assert.AreEqual("Разовая", TalentLabel(card.transform, "Visual/TalentLabel/Caption"));
                string text = RenderedRewardText(card);
                if ((string)Read(RewardOf(card), "Id") == "strike")
                {
                    StringAssert.Contains("Первое убийство врага", text);
                    StringAssert.Contains("ед. здоровья</nobr>", text);
                    StringAssert.Contains("<color=", text);
                }
            }
            yield return Snapshot("rewards-one-floor");
            Assert.AreEqual(3, cards.Select(button => button.transform.Find("Visual/TypeBand")
                .GetComponent<Image>().sprite).Distinct().Count());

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
            Call(Hero, "PlusMaxXP", 2);
            foreach (var (floor, id, amount, rarity) in new[]
            {
                (1, "heal2", 2, "Common"), (6, "heal3", 3, "Unusual"),
                (21, "heal4", 4, "Rare"), (49, "heal4", 4, "Rare"), (14, "heal3", 3, "Unusual")
            })
            {
                int lost = (int)Read(Hero, "XP") - 1;
                Damage(Hero, lost);
                Assert.AreEqual(1, Read(Hero, "XP"));
                var cards = DrawContaining(floor, id).Select(RewardOf).ToArray();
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
        public IEnumerator ForgeShowsBothBonusesAndKeepsTheHitBoxFixedAcrossInspection()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            yield return OpenRewardChoice();
            var panel = (Component)Read(Find("MSManager"), "rewardsManager");
            Call(panel, "SetRewards", 4);
            var cards = RewardButtons();
            var offers = cards.Select(RewardOf).ToArray();
            var berserker = TreeCard("berserker");
            var target = (RectTransform)berserker.transform;
            var visual = (RectTransform)target.Find("Visual");
            var home = target.anchoredPosition;
            var opacity = visual.GetComponent<CanvasGroup>();
            Assert.AreEqual(0, opacity.alpha);
            Assert.IsFalse(opacity.blocksRaycasts);
            Assert.IsFalse(panel.transform.Find("Heading/Subtitle").gameObject.activeSelf);
            Assert.IsNotNull(panel.transform.Find("Heading/LeftAxe"));
            Assert.IsNotNull(panel.transform.Find("Heading/RightAxe"));
            yield return Until(() => cards.All(button => button.GetComponent<Image>().raycastTarget),
                "all banners arriving");
            yield return new WaitForSeconds(.9f);
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(1, opacity.alpha);
            Assert.AreEqual(home, target.anchoredPosition);
            var effect = visual.Find("Effect").GetComponent("TextMeshProUGUI");
            var visible = StripMarkup((string)Read(effect, "text"));
            StringAssert.Contains("+3", visible);
            StringAssert.Contains("+1 к урону", visible);
            Assert.IsFalse((bool)Read(effect, "isTextOverflowing"));
            StringAssert.Contains("УДВОЕН", TalentLabel(visual, "Duration"));
            Assert.AreEqual("glyph_warn", visual.Find("Clock").GetComponent<Image>().sprite.name);
            foreach (var card in cards.Where(card => card != berserker))
            {
                Assert.IsFalse(card.transform.Find("Visual/Duration").gameObject.activeSelf);
                Assert.IsFalse(card.transform.Find("Visual/Clock").gameObject.activeSelf);
            }
            var fire = GameType("RewardFire");
            var effects = panel.GetComponentsInChildren<Graphic>().Where(g => g.GetType() == fire).ToArray();
            Assert.IsNotEmpty(effects);
            Assert.IsTrue(effects.All(g => !g.raycastTarget && g.mainTexture && g.canvasRenderer));
            yield return Snapshot("forge-viking");

            berserker.Select();
            yield return Until(() => visual.anchoredPosition.y > 7 && visual.localScale.x > 1.019f, "focus lifted");
            Assert.AreEqual(home, target.anchoredPosition);
            Assert.IsTrue(visual.Find("FocusFrame").GetComponent<Graphic>().enabled);
            yield return Snapshot("forge-focus");
            Click("InspectBoard");
            Assert.IsFalse(panel.transform.Find("ForgeBack").GetComponent<Graphic>().enabled);
            Assert.IsFalse(panel.transform.Find("ForgeFront").GetComponent<Graphic>().enabled);
            Assert.AreEqual(Vector3.one, visual.localScale);
            Click("BackToRewards");
            CollectionAssert.AreEqual(offers, RewardButtons().Select(RewardOf));
            Assert.AreEqual(1, opacity.alpha);
            Assert.IsTrue(panel.transform.Find("ForgeFront").GetComponent<Graphic>().enabled);
            Assert.IsFalse(visual.Find("FocusFrame").GetComponent<Graphic>().enabled);
            Assert.AreEqual(home, target.anchoredPosition);
            Time.timeScale = .2f;
            PressVisibleButton(berserker);
            cards[1].onClick.Invoke();
            Assert.IsTrue(cards.All(b => !b.IsInteractable()));
            Assert.IsTrue(visual.Find("Select/Taken").gameObject.activeInHierarchy);
            Assert.AreEqual("Выбрано", TalentLabel(visual, "Select/Choose"));
            yield return new WaitForSeconds(.055f);
            yield return Snapshot("forge-chosen");
            Time.timeScale = 8;
            yield return Until(() => !panel.gameObject.activeSelf, "one confirmation");
            yield return Ready();
            Assert.AreEqual("Berserker", Read(Read(Hero, "Build"), "Path").ToString());
        }

        [UnityTest]
        public IEnumerator ForgeArcherPathsHaveNoDurationOrClock()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", true);
            yield return OpenRewardChoice();
            var panel = (Component)Read(Find("MSManager"), "rewardsManager");
            Call(panel, "SetRewards", 4);
            var cards = RewardButtons();
            Assert.AreEqual(2, cards.Length);
            foreach (var card in cards)
            {
                Assert.IsFalse(card.transform.Find("Visual/Duration").gameObject.activeSelf);
                Assert.IsFalse(card.transform.Find("Visual/Clock").gameObject.activeSelf);
            }
            yield return new WaitForSeconds(1.6f);
            yield return Snapshot("forge-archer");
        }

        [UnityTest]
        public IEnumerator RogerKeepsTheThreeUsualChoicesAndCanBeTrainedOncePerReward()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            var state = ExpeditionState();
            state.GetType().GetField("Bone").SetValue(state, true);
            Rescue(2);
            ((int[])Read(state, "Levels"))[2] = 3;
            var fellowship = GameType("Fellowship");
            fellowship.GetMethod("Select").Invoke(null, new object[] { 2 });
            for (int i = 0; i < 4; i++) fellowship.GetMethod("TrainRoger").Invoke(null, null);
            yield return OpenRewardChoice();
            var panel = (Component)Read(Find("MSManager"), "rewardsManager");
            Call(panel, "SetRewards", 4);
            Assert.AreEqual(3, RewardButtons().Length);
            Assert.IsTrue(RewardButtons().All(button => (bool)Read(RewardOf(button), "IsPath")));
            Canvas.ForceUpdateCanvases();
            StringAssert.Contains("к урону броска", StripMarkup(TalentLabel(TreeCard("thrower").transform, "Visual/Effect")));
            yield return new WaitForSeconds(1.6f);
            yield return Snapshot("thrower-bonus");

            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            foreach (int floor in new[] { 22, 23, 24, 26, 99 })
            {
                Call(panel, "SetRewards", floor);
                var ids = RewardButtons().Select(button => (string)Read(RewardOf(button), "Id")).ToArray();
                Assert.AreEqual(4, ids.Distinct().Count());
                Assert.AreEqual("roger", ids[3]);
                Assert.IsFalse(ids.Contains("trio"));
                Assert.IsFalse(CanPress("OpenPathTalents"));
                Assert.IsFalse(CanPress("OpenCommonTalents"));
            }
            yield return null;
            Canvas.ForceUpdateCanvases();
            var cards = RewardButtons();
            CheckHandFits(panel, cards);
            string effect = StripMarkup(TalentLabel(cards[3].transform, "Visual/Effect"));
            StringAssert.Contains("Здоровье 7 → 8 (+1)", effect);
            StringAssert.Contains("Атака 7 → 8 (+1)", effect);
            Assert.AreEqual(4, Read(state, "RogerUpgrades"));
            yield return Snapshot("rewards-roger");
            Click("InspectBoard");
            Click("BackToRewards");
            CollectionAssert.AreEqual(cards, RewardButtons());
            Assert.AreEqual(4, Read(state, "Roger"));
            Assert.AreEqual(4, Read(state, "RogerPower"));
            Assert.AreEqual(4, Read(state, "RogerUpgrades"));
            cards[3].onClick.Invoke();
            Assert.IsTrue(cards.All(card => !card.IsInteractable()));
            Assert.AreEqual("Выбрано", TalentLabel(cards[3].transform, "Visual/Select/Choose"));
            Assert.IsTrue(cards[3].transform.Find("Visual/Select/Taken").gameObject.activeInHierarchy);
            cards[3].onClick.Invoke();
            yield return Ready();
            Assert.AreEqual(5, Read(state, "Roger"));
            Assert.AreEqual(5, Read(state, "RogerPower"));
            Assert.AreEqual(5, Read(state, "RogerUpgrades"));
            Assert.AreEqual(8, fellowship.GetMethod("Health").Invoke(null, new object[] { 2 }));
            Assert.AreEqual(8, fellowship.GetMethod("Power").Invoke(null, new object[] { 2 }));
            Assert.AreEqual(2, Read(Find("MSManager"), "Floor"));
        }

        private static void CheckHandFits(Component panel, Button[] cards)
        {
            var bounds = ((RectTransform)panel.transform).rect;
            float left = bounds.xMin;
            float upperRow = bounds.yMax;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                if (cards.Length > 4 && i == 3)
                {
                    left = bounds.xMin;
                }
                var corners = new Vector3[4];
                ((RectTransform)card.transform).GetWorldCorners(corners);
                var start = panel.transform.InverseTransformPoint(corners[0]);
                var end = panel.transform.InverseTransformPoint(corners[2]);
                Assert.Greater(start.x, left);
                Assert.Less(end.x, bounds.xMax);
                Assert.Greater(start.y, bounds.yMin);
                Assert.Less(end.y, bounds.yMax);
                if (i < 3)
                {
                    upperRow = Mathf.Min(start.y, upperRow);
                }
                else if (cards.Length > 4)
                {
                    Assert.Less(end.y, upperRow, "Space between rows");
                }
                Assert.AreEqual(cards.Length > 4 ? 320 : 670, ((RectTransform)card.transform).rect.height);
                left = end.x;
            }
        }

        [UnityTest]
        public IEnumerator DashWaitsForActivationAndRareCardsUseTheirOwnGlow()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            yield return OpenRewardChoice();
            DrawContaining(1, "dash").Single(b => (string)Read(RewardOf(b), "Id") == "dash").onClick.Invoke();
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
            var stats = DrawContaining(6, "edge", "heart", "armor");
            foreach (var choice in stats)
            {
                var reward = RewardOf(choice);
                Assert.AreEqual((string)Read(reward, "Id") == "armor" ? "Epic" : "Unusual", Read(reward, "Rarity").ToString());
                Assert.AreEqual("Усиление", TalentLabel(choice.transform, "Visual/TalentLabel/Caption"));
            }
            foreach (int floor in new[] { 6, 8 })
            {
                DrawContaining(floor == 6 ? 6 : 10, floor == 6 ? "armor" : "riposte2");
                string expected = floor == 6 ? "Epic" : "Legendary";
                var card = RewardButtons().First(b => Read(RewardOf(b), "Rarity").ToString() == expected);
                Assert.IsTrue(card.transform.Find("Visual/Halo").gameObject.activeInHierarchy);
                Assert.IsTrue(card.transform.Find("Visual/Rarity").gameObject.activeInHierarchy);
                if (floor == 8)
                {
                    card.Select();
                    var frame = card.transform.Find("Visual/FocusFrame");
                    Assert.IsTrue(frame.GetComponent<Graphic>().enabled);
                    Assert.Greater(card.transform.Find("Visual/TalentSeal").GetSiblingIndex(), frame.GetSiblingIndex());
                    Assert.AreEqual("Талант", TalentLabel(card.transform, "Visual/TalentLabel/Caption"));
                    Assert.IsTrue(card.transform.Find("Visual/TalentLabel").gameObject.activeInHierarchy);
                }
                yield return Snapshot("rewards-" + expected);
            }
        }
    }
}
#endif
