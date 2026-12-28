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
        private static string TreeText(string key) =>
            (string)Read(GameObject.Find(key).GetComponent("TextMeshProUGUI"), "text");

        private static void PressVisibleButton(string key)
        {
            Canvas.ForceUpdateCanvases();
            var target = GameObject.Find(key);
            Assert.IsNotNull(target, key);
            var button = target.GetComponent<Button>();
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
            var icon = node.transform.Find("Icon") ?? node.transform.Find("ShieldClip/Icon");
            Assert.AreEqual(known, icon != null, id);
            Assert.AreEqual(active, node.transform.Find("TreeActive") != null, id);
            if (known)
            {
                Assert.IsNotNull(icon.GetComponent<Image>().sprite, id);
            }
            else
            {
                Assert.IsNull(node.transform.Find("Name"), id);
            }
        }

        private static ScrollRect CheckTreeMap(int count)
        {
            var scroll = GameObject.Find("TreeWindow/TreeLayout/TreeScroll").GetComponent<ScrollRect>();
            Assert.AreEqual("Branches", scroll.content.name);
            Assert.AreEqual(count, scroll.content.GetComponentsInChildren<Button>().Length);
            Assert.Greater(scroll.content.rect.height, scroll.viewport.rect.height);
            return scroll;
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
                .Find("TalentSeal/TalentOwner").GetComponent<Image>().sprite.name);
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
            PressVisibleButton("TreeTalents");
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
                Assert.IsTrue(option.transform.Find("TalentSeal").gameObject.activeSelf);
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
            var scroll = CheckTreeMap(54);
            Assert.IsTrue((bool)Read(Presenter, "ReadingStory"));
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            Assert.IsFalse(EventSystem.current.sendNavigationEvents);
            Assert.IsEmpty(KnownTalents);
            CheckTreeNode("viking", true, true);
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
            yield return Until(() => scroll.verticalNormalizedPosition < .01f, "scroll to shared upgrades");
            CheckTreeNode("speed1", false, false);
            PressVisibleButton("TreeNode-speed1");
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual("Новое умение", TreeText("TreeEffect"));
            PressVisibleButton("TreePaths");
            yield return Until(() => scroll.verticalNormalizedPosition > .99f, "return to hero paths");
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
            CheckTreeNode("bastion2", false, false);
            CheckTreeNode("riposte1", false, false);
            PressVisibleButton("TreeNode-bastion1");
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(title, TreeText("TreeTitle"));
            Assert.AreEqual(effect, TreeText("TreeEffect"));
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
            yield return null;
            yield return Loaded("SampleScene");
            yield return Ready();
            PressVisibleButton("OpenTree");
            yield return new WaitForSeconds(.35f);
            CheckTreeNode("guardian", true, false);
            CheckTreeNode("bastion1", true, false);
            PressVisibleButton("TreeNode-bastion1");
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(effect, TreeText("TreeEffect"));
            Assert.AreEqual("Открыто ранее", TreeText("TreeStatus"));
            yield return Snapshot("tree-remembered");
            PressVisibleButton("TreeClose");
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
            Assert.AreEqual(63, KnownTalents.Count);
            Assert.AreEqual(strength, Read(build, "DamageUpgrades"));
            Assert.AreEqual("Scout", Read(build, "Path").ToString());
            PressVisibleButton("OpenTree");
            yield return new WaitForSeconds(.4f);
            var scroll = CheckTreeMap(33);
            Assert.IsNull(GameObject.Find("TreeNode-guardian"));
            CheckTreeNode("archer", true, true);
            CheckTreeNode("scout", true, true);
            CheckTreeNode("sniper", true, false);
            PressVisibleButton("TreeNode-movingShot2");
            yield return new WaitForSeconds(.3f);
            yield return Snapshot("tree-archer");
            scroll.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = Vector2.down });
            Assert.Less(scroll.verticalNormalizedPosition, .99f);
            PressVisibleButton("TreeCommon");
            yield return Until(() => scroll.verticalNormalizedPosition < .01f, "archer's shared upgrades");
            CheckTreeNode("speed1", true, true);
            CheckTreeNode("speed2", true, false);
            CheckTreeNode("roger", true, false);
            PressVisibleButton("TreeNode-speed1");
            yield return new WaitForSeconds(.35f);
            yield return Snapshot("tree-common");
            PressVisibleButton("TreeClose");
            yield return Ready();
        }
    }
}
#endif
