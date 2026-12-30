#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static IList KnownTalents => (IList)Read(ExpeditionState(), "Talents");
        private static string StripMarkup(string text) => System.Text.RegularExpressions.Regex.Replace(text, "<[^>]*>", "");
        private static string TreeText(string key) =>
            (string)Read(GameObject.Find(key).GetComponent("TextMeshProUGUI"), "text");

        private static void PressVisibleButton(string key)
        {
            var target = GameObject.Find(key);
            Assert.IsNotNull(target, key);
            PressVisibleButton(target.GetComponent<Button>());
        }

        private static void PressVisibleButton(Button button)
        {
            Canvas.ForceUpdateCanvases();
            string key = button.name;
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var rect = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, key);
            Assert.AreSame(button, hits[0].gameObject.GetComponentInParent<Button>(), key + " behind " + hits[0].gameObject.name);
            button.OnPointerClick(pointer);
        }

        private static void CheckTreeNode(string id, bool known, bool active)
        {
            var node = GameObject.Find("TreeNode-" + id);
            Assert.IsNotNull(node, id);
            Assert.AreEqual(!known, node.transform.Find("Unknown") != null, id);
            var icon = node.transform.Find("Icon") ?? node.transform.Find("portrait_underlay/Icon");
            Assert.AreEqual(known, icon != null, id);
            Assert.AreEqual(active, node.transform.Find("TreeActive") != null, id);
            if (known)
            {
                Assert.IsNotNull(icon.GetComponent<Image>().sprite, id);
            }
            else
            {
                Assert.AreEqual("Закрыто", TalentLabel(node.transform, node.transform.Find("Name/Caption") ? "Name/Caption" : "Name"));
            }
        }

        private static void CheckTreeMap(int open, int count, int visible)
        {
            var panel = GameObject.Find("TreeWindow/TreeLayout").transform;
            Assert.AreEqual($"Открыто {open} / {count}", TalentLabel(panel, "TreeProgress/Counter"));
            var map = panel.Find("Page/Branches");
            Assert.IsNotNull(map.Find("tree_wood"));
            Assert.AreEqual(visible, map.GetComponentsInChildren<Button>().Length - 1);
            Assert.AreEqual(visible, map.Cast<Transform>().Count(t => t.name.EndsWith("-wood")));
            Assert.IsNull(map.GetComponentInChildren<ScrollRect>());
        }

        private static void OfferTreeCards(int floor)
        {
            var panel = (Component)Read(Find("MSManager"), "rewardsManager");
            Call(panel, "SetRewards", floor);
        }

        private static Button TreeCard(string id) =>
            RewardButtons().Single(card => (string)Read(RewardOf(card), "Id") == id);

        [UnityTest]
        public IEnumerator SingleRowKeepsRogerAndPreviewUntilOneAbilityIsChosen()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            var state = ExpeditionState();
            state.GetType().GetField("Bone").SetValue(state, true);
            Rescue(2);
            GameType("Fellowship").GetMethod("Select").Invoke(null, new object[] { 2 });
            yield return OpenRewardChoice();
            Damage(Hero, 1);
            var offers = DrawContaining(9, "feat.Pierce", "heal2").Select(RewardOf).ToArray();
            Assert.AreEqual(4, offers.Length);
            Assert.AreEqual("roger", Read(offers[3], "Id"));
            Assert.IsFalse(CanPress("MoreTalents"));
            Assert.IsFalse(CanPress("OpenCommonTalents"));
            Assert.AreEqual("CommonTalent0", TreeCard("feat.Pierce").transform
                .Find("Visual/TalentSeal/TalentOwner").GetComponent<Image>().sprite.name);
            yield return Snapshot("talent-row");
            PressVisibleButton("InspectBoard");
            yield return null;
            Assert.AreEqual("1", TalentLabel(InspectDamage("InspectDamage"), "TotalValue"));
            PressVisibleButton("BackToRewards");
            yield return null;
            Assert.IsNull(GameObject.Find("DamageBreakdown"));
            CollectionAssert.AreEqual(offers, RewardButtons().Select(RewardOf));
            Assert.IsEmpty(KnownTalents);
            var pick = TreeCard("feat.Pierce");
            pick.onClick.Invoke();
            pick.onClick.Invoke();
            yield return Ready();
            CollectionAssert.AreEqual(new[] { "feat.Pierce" }, KnownTalents);
            var skills = Read(Read(Hero, "Build"), "Skills");
            var pierce = System.Enum.Parse(GameType("Feat"), "Pierce");
            Assert.AreEqual(1, Call(skills, "Rank", pierce));

            yield return OpenRewardChoice();
            var second = DrawContaining(13, "feat.Pierce");
            foreach (var card in second)
            {
                string id = (string)Read(RewardOf(card), "Id");
                Assert.IsFalse(id is "feat.Gather" or "feat.Breath" or "trio");
            }
            TreeCard("feat.Pierce").onClick.Invoke();
            yield return Ready();
            Assert.AreEqual(2, Call(skills, "Rank", pierce));
            CollectionAssert.AreEqual(new[] { "feat.Pierce" }, KnownTalents);
            PressVisibleButton("OpenTree");
            yield return null;
            PressVisibleButton("TreeShared");
            yield return new WaitForSeconds(.45f);
            CheckTreeNode("feat.Pierce", true, true);
            CheckTreeNode("feat.Gather", false, false);
            PressVisibleButton("TreeNode-feat.Pierce");
            StringAssert.Contains("2/3", TreeText("TreeStatus"));
            yield return Snapshot("tree-new-common");
            PressVisibleButton("TreeClose");
            yield return Ready();
        }

        [UnityTest]
        public IEnumerator DeveloperCanCombinePathAndSharedAbilitiesAndReplaceExclusiveChoices()
        {
            yield return OpenDeveloperPanel();
            foreach (string key in new[] { "DevFloor5", "DevPathThrower", "DevTalents",
                "DevFeat-swing", "DevRank2", "DevFeat-agility", "DevRank4", "DevFeat-speed",
                "DevFeat-Split", "DevFeat-Pin", "DevFeat-Pin",
                "DevFeat-ReturnHit", "DevFeat-Hook", "DevFeat-Pierce" })
            {
                PressVisibleButton(key);
                yield return null;
                if (key == "DevFeat-Split") StringAssert.Contains("Метателя", TreeText("DevRequirement"));
                if (key == "DevRank4")
                {
                    StringAssert.Contains("agility4", TreeText("DevCode"));
                    StringAssert.Contains("Период", TreeText("DevFormula"));
                    StringAssert.DoesNotContain("{", TreeText("DevDescription"));
                }
            }
            yield return Snapshot("dev-talent-ranks");
            PressVisibleButton("DevFeatDone");
            yield return null;
            PressVisibleButton("DevStart");
            yield return Loaded("SampleScene");
            yield return Ready();
            var skills = Read(Read(Hero, "Build"), "Skills");
            int Rank(string name) => (int)Call(skills, "Rank", System.Enum.Parse(GameType("Feat"), name));
            Assert.AreEqual(2, Read(Read(Hero, "Build"), "AttackRank"));
            Assert.AreEqual(4, Read(Read(Hero, "Build"), "SupportRank"));
            Assert.AreEqual(1, Read(Read(Hero, "Model"), "Speed"));
            Assert.AreEqual(1, Rank("Split"));
            Assert.AreEqual(2, Rank("Pin"));
            Assert.AreEqual(1, Rank("Hook"));
            Assert.AreEqual(0, Rank("ReturnHit"));
            Assert.AreEqual(1, Rank("Pierce"));
            CollectionAssert.IsSubsetOf(new[] { "feat.Pin", "feat.Hook", "feat.Pierce" }, KnownTalents);
            PressVisibleButton("OpenTree");
            yield return null;
            PressVisibleButton("TreePaths");
            yield return new WaitForSeconds(.45f);
            PressVisibleButton("TreeNode-feat.Pin");
            StringAssert.Contains("2/2", TreeText("TreeStatus"));
            yield return Snapshot("tree-thrower-path");
            PressVisibleButton("TreeClose");
            yield return Ready();
            yield return OpenRewardChoice();
            yield return null;
            var options = DrawContaining(5, "feat.Chips");
            Assert.AreEqual(3, options.Length);
            foreach (var option in options)
            {
                string id = (string)Read(RewardOf(option), "Id");
                Assert.IsFalse(id is "feat.ReturnHit" or "feat.Hook" or "feat.Pin" or "feat.Gather" or "feat.Breath");
                Assert.IsTrue(option.transform.Find("Visual/TalentSeal").gameObject.activeSelf);
            }
            Assert.AreEqual("Thrower", Read(RewardOf(TreeCard("feat.Chips")), "TalentOwner").ToString());
            yield return Snapshot("thrower-talents");
        }

        [UnityTest]
        public IEnumerator TalentTreeBlocksBoardUntilClosedAndKeepsUnknownCardsSecret()
        {
            yield return LoadDamageHero(@"{""Stage5"":1,""FirstBlood"":1}", false);
            var here = Cell(Hero);
            bool navigation = EventSystem.current.sendNavigationEvents;
            yield return Snapshot("tree-hud");
            PressVisibleButton("OpenTree");
            yield return new WaitForSeconds(.4f);
            CheckTreeMap(0, 69, 8);
            Assert.IsTrue((bool)Read(Presenter, "ReadingStory"));
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            Assert.IsFalse(EventSystem.current.sendNavigationEvents);
            Assert.IsEmpty(KnownTalents);
            PressVisibleButton("TreeProgress");
            Assert.AreEqual("Викинг", TreeText("TreeTitle"));
            PressVisibleButton("TreeRun");
            yield return null;
            Assert.AreEqual("Пока нет талантов", TreeText("Empty"));
            PressVisibleButton("TreeToPaths");
            yield return null;
            CheckTreeNode("guardian", false, false);
            yield return Snapshot("tree-viking");
            PressVisibleButton("TreeNode-guardian");
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual("Ещё закрыто", TreeText("TreeTitle"));
            Assert.AreEqual("Неизвестно", TreeText("TreeStatus"));
            Assert.AreEqual("Путь героя", TreeText("TreeEffect"));
            CheckTreeNode("guardian", false, false);
            yield return Snapshot("tree-unknown");
            PressVisibleButton("TreeCommon");
            yield return null;
            Assert.AreEqual(5, GameObject.Find("TreeScroll").GetComponentsInChildren<Button>().Length);
            CheckTreeNode("speed1", false, false);
            PressVisibleButton("TreeNode-speed1");
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual("Новое умение", TreeText("TreeEffect"));
            PressVisibleButton("TreePaths");
            yield return null;
            CheckTreeMap(0, 69, 8);
            Assert.IsEmpty(KnownTalents);
            PressVisibleButton("TreeClose");
            yield return Ready();
            Assert.IsNull(GameObject.Find("TreeWindow"));
            Assert.AreEqual(navigation, EventSystem.current.sendNavigationEvents);
            Assert.AreSame(here, Cell(Hero));
            Assert.IsFalse((bool)Read(Presenter, "ReadingStory"));
        }

        [UnityTest]
        public IEnumerator TalentTreeLearnsOnlyThePickedCardsAndKeepsThemAcrossRuns()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            yield return OpenRewardChoice();
            OfferTreeCards(4);
            var before = RewardButtons().Select(RewardOf).ToArray();
            Assert.IsEmpty(KnownTalents);
            Click("InspectBoard");
            yield return Snapshot("tree-inspect");
            yield return null;
            PressVisibleButton("InspectTree");
            yield return new WaitForSeconds(.3f);
            CheckTreeNode("guardian", false, false);
            PressVisibleButton("TreeNode-guardian");
            yield return null;
            Click("BackToRewards");
            Assert.IsNotNull(GameObject.Find("InspectTalentTree"));
            Assert.IsNull(Find("RewardCard"));
            Assert.IsEmpty(KnownTalents);
            PressVisibleButton("TreeClose");
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            Click("BackToRewards");
            CollectionAssert.AreEqual(before, RewardButtons().Select(RewardOf));
            TreeCard("guardian").onClick.Invoke();
            yield return Ready();
            CollectionAssert.AreEquivalent(new[] { "guardian" }, KnownTalents);

            yield return OpenRewardChoice();
            DrawContaining(5, "bastion1");
            var card = TreeCard("bastion1");
            string effect = (string)Read(RewardOf(card), "Effect");
            string title = (string)Read(RewardOf(card), "Name");
            card.onClick.Invoke();
            yield return Ready();
            CollectionAssert.AreEquivalent(new[] { "guardian", "bastion1" }, KnownTalents);
            PressVisibleButton("OpenTree");
            yield return new WaitForSeconds(.35f);
            CheckTreeNode("guardian", true, true);
            CheckTreeNode("bastion1", true, true);
            Assert.IsNull(GameObject.Find("TreeNode-bastion2"));
            CheckTreeNode("riposte1", false, false);
            PressVisibleButton("TreeNode-bastion1");
            yield return null;
            Assert.IsFalse(CanPress("TreeRank-bastion2"));
            Assert.IsFalse(CanPress("TreeRank-bastion3"));
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(title, TreeText("TreeTitle"));
            Assert.AreEqual(StripMarkup(effect), StripMarkup(TreeText("TreeEffect")));
            Assert.AreEqual("В этой вылазке", TreeText("TreeStatus"));
            yield return Snapshot("tree-guardian");
            PressVisibleButton("TreeClose");
            yield return Ready();

            var reloaded = System.Activator.CreateInstance(GameType("GameInfoManager"));
            Call(reloaded, "Init");
            var record = Read(Read(reloaded, "Pack"), "Journey");
            CollectionAssert.AreEquivalent(new[] { "guardian", "bastion1" }, (IList)Read(record, "Talents"));
            Call(Find("MSManager"), "ExitInMenu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            yield return Ready();
            PressVisibleButton("OpenTree");
            yield return new WaitForSeconds(.35f);
            CheckTreeNode("guardian", true, true);
            CheckTreeNode("bastion1", true, true);
            PressVisibleButton("TreeClose");
            yield return Ready();
            Call(Find("MSManager"), "ReloadLevel");
            yield return Until(() => CanPress("GameOverPanel/Button"), "restart tally");
            Click("GameOverPanel/Button");
            yield return null;
            yield return Loaded("SampleScene");
            yield return Ready();
            PressVisibleButton("OpenTree");
            yield return new WaitForSeconds(.35f);
            CheckTreeNode("guardian", true, false);
            CheckTreeNode("bastion1", true, false);
            PressVisibleButton("TreeNode-bastion1");
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(StripMarkup(effect), StripMarkup(TreeText("TreeEffect")));
            Assert.AreEqual("Открыто ранее", TreeText("TreeStatus"));
            yield return Snapshot("tree-remembered");
            PressVisibleButton("TreeClose");
        }

        [UnityTest]
        public IEnumerator TalentTreeKeepsLongRunScrolledAndGroupsTakenRanks()
        {
            yield return OpenRouteBoard();
            Call(Hero, "ChoosePath", System.Enum.Parse(GameType("HeroPath"), "Thrower"));
            var build = Read(Hero, "Build");
            foreach (var slot in new[] { "Attack", "Support" })
            {
                Call(build, "Upgrade", System.Enum.Parse(GameType("PathTalent"), slot));
            }
            foreach (var feat in new[] { "Pierce", "Cover", "Intercept", "Split", "Stock", "Charge", "Roll",
                "Wall", "Chase", "Disarm", "Pin", "Rest", "Chips", "Bounce", "Push", "Barrel", "Hook" })
            {
                Train(feat);
            }
            Call(Hero, "AddSpeed", 1);
            Call(Hero, "AddSpeed", 1);
            Call(Hero, "NextStage", false);
            yield return null;
            PressVisibleButton("OpenTree");
            yield return null;
            PressVisibleButton("TreeRun");
            yield return null;
            var scroll = GameObject.Find("TreeScroll").GetComponent<ScrollRect>();
            Assert.AreEqual(20, scroll.content.GetComponentsInChildren<Button>().Length);
            Assert.AreEqual("20", TalentLabel(GameObject.Find("TreeRun").transform, "Count"));
            scroll.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = Vector2.down * 5 });
            yield return null;
            Assert.Less(scroll.verticalNormalizedPosition, .01f);
            var end = scroll.content.GetComponentsInChildren<Button>().Last();
            var position = scroll.content.anchoredPosition;
            PressVisibleButton(end.name);
            yield return null;
            Assert.AreEqual(position, scroll.content.anchoredPosition);
            Assert.IsNotEmpty(TreeText("TreeDescription"));
            yield return Snapshot("tree-active-scroll");
            PressVisibleButton("TreeClose");
            yield return Ready();
        }

        [UnityTest]
        public IEnumerator TalentTreeShowsTwoArcherPathsAndDistinguishesDiscoveryFromCurrentPower()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", true);
            yield return OpenRewardChoice();
            OfferTreeCards(4);
            TreeCard("scout").onClick.Invoke();
            yield return Ready();
            yield return OpenRewardChoice();
            DrawContaining(7, "speed1");
            TreeCard("speed1").onClick.Invoke();
            yield return Ready();
            CollectionAssert.AreEquivalent(new[] { "scout", "speed1" }, KnownTalents);
            var build = Read(Hero, "Build");
            var strength = Read(build, "DamageUpgrades");
            GameType("TalentTree").GetMethod("RevealAll", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            Assert.AreEqual(79, KnownTalents.Count);
            Assert.AreEqual(strength, Read(build, "DamageUpgrades"));
            Assert.AreEqual("Scout", Read(build, "Path").ToString());
            PressVisibleButton("OpenTree");
            yield return new WaitForSeconds(.4f);
            CheckTreeMap(39, 39, 2);
            Assert.IsNull(GameObject.Find("TreeNode-guardian"));
            PressVisibleButton("TreeProgress");
            Assert.AreEqual("Лучник", TreeText("TreeTitle"));
            CheckTreeNode("scout", true, true);
            CheckTreeNode("sniper", true, false);
            PressVisibleButton("TreeNode-movingShot1");
            yield return null;
            PressVisibleButton("TreeRank-movingShot2");
            yield return new WaitForSeconds(.3f);
            yield return Snapshot("tree-archer");
            PressVisibleButton("TreeShared");
            yield return null;
            Assert.AreEqual(23, GameObject.Find("TreeScroll").GetComponentsInChildren<Button>().Length);
            PressVisibleButton("TreeRun");
            yield return null;
            Assert.AreEqual(1, GameObject.Find("TreeScroll").GetComponentsInChildren<Button>().Length);
            CheckTreeNode("speed1", true, true);
            PressVisibleButton("TreeCommon");
            yield return null;
            CheckTreeNode("speed1", true, true);
            Assert.IsNull(GameObject.Find("TreeNode-speed2"));
            CheckTreeNode("roger", true, false);
            PressVisibleButton("TreeNode-speed1");
            yield return null;
            PressVisibleButton("TreeRank-speed2");
            yield return null;
            Assert.AreEqual("Открыто ранее", TreeText("TreeStatus"));
            Assert.AreEqual(1, Read(Read(Hero, "Model"), "Speed"));
            PressVisibleButton("TreeRank-speed1");
            yield return new WaitForSeconds(.35f);
            yield return Snapshot("tree-common");
            PressVisibleButton("TreeClose");
            yield return Ready();
        }
    }
}
#endif
