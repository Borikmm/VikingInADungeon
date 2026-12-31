#if UNITY_EDITOR
using System;
using System.Collections;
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
        public IEnumerator ReplaysOnlySeenLessonsAndLeavesTheTurnIntact()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();
            var profile = GameType("BootStrap").GetField("GameInfoManager").GetValue(null);
            Time.timeScale = 2;
            var position = Cell(Hero);
            var health = Read(Hero, "XP");
            var build = Read(Hero, "Build");
            var path = Read(build, "Path");
            var mag = Enum.Parse(GameType("EnemyType"), "mag");

            Click("Help");
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            Assert.IsTrue((bool)Read(Presenter, "ReadingStory"));
            Assert.IsNotNull(GameObject.Find("Replay-Arrival"));
            Assert.IsNull(GameObject.Find("Replay-AxeThrow"));
            Click("LessonsTab1");
            Assert.IsNull(GameObject.Find("Replay-Guardian"));
            Click("LessonsTab2");
            Assert.IsNull(GameObject.Find("Replay-mag"));
            Click("LessonsBack");
            yield return Ready();

            foreach (var id in new[] { "Guardian", "Danger", "AxeThrow" })
            {
                Call(profile, "MarkRead", id);
            }
            Call(profile, "RecordEncounter", mag);
            Click("Help");
            yield return Snapshot("lessons-index");
            Click("Replay-Danger");
            yield return Until(() => CanPress("LessonOK"), "range replay");
            var example = GameObject.Find("GuideCard/Example").transform;
            var tiles = example.GetComponentsInChildren<Image>().Where(tile => tile.name == "DangerTile").ToList();
            Assert.AreEqual(6 * (int)GameType("DataBook").GetMethod("Int").Invoke(null, new object[] { "archer.range", 3 }), tiles.Count);
            Assert.IsNotNull(example.Find("Archer"));
            Assert.IsFalse(example.Find("Cursor").GetComponent<Graphic>().raycastTarget);
            yield return Until(() => tiles.All(tile => tile.color.g < .7f), "highlight danger after pointer tap");
            yield return Snapshot("lessons-danger");
            yield return ReturnToBook("LessonOK");

            Click("Replay-AxeThrow");
            yield return Until(() => CanPress("LessonOK"), "throw replay");
            example = GameObject.Find("GuideCard/Example").transform;
            Assert.IsNotNull(example.Find("ThrowButton"));
            Assert.IsNotNull(example.Find("Cursor"));
            Assert.AreEqual(1, example.parent.GetComponentsInChildren<Button>().Length);
            Assert.IsEmpty(example.GetComponentsInChildren<Button>());
            var axe = (RectTransform)example.Find("ThrownAxe");
            var victim = example.Find("Target");
            var pointer = example.Find("Cursor").GetComponent<Image>();
            Assert.IsNotNull(pointer.sprite);
            Assert.IsFalse(pointer.raycastTarget);
            yield return Until(() => pointer.isActiveAndEnabled && pointer.rectTransform.anchoredPosition.x > -280 &&
                pointer.rectTransform.anchoredPosition.x < 140, "cursor moves from throw button to target");
            yield return Snapshot("lessons-throw");
            yield return Until(() => axe.anchoredPosition.x > 150 && victim.localScale.x < .1f, "axe hit");
            yield return ReturnToBook("LessonOK");

            Click("LessonsTab1");
            Assert.IsNull(GameObject.Find("Replay-Thrower"));
            Click("Replay-Guardian");
            yield return Until(() => CanPress("GuideContinue"), "guardian replay");
            Assert.IsNull(GameObject.Find("GuideOK"));
            example = GameObject.Find("GuideCard/Example").transform;
            var shield = example.Find("Block");
            yield return Until(() => shield.gameObject.activeSelf, "shield flies away");
            yield return Until(() => !shield.gameObject.activeSelf, "shield picked up");
            Click("GuideNext");
            var counter = GameObject.Find("GuideCard/Example").transform.Find("Float32");
            Assert.IsNotNull(counter);
            yield return Until(() => counter.gameObject.activeSelf && counter.localScale.x > .8f, "counter example");
            yield return Snapshot("lessons-counter");
            Click("GuidePrevious");
            Assert.IsNotNull(GameObject.Find("GuideCard/Example").transform.Find("Block"));
            Assert.IsNull(GameObject.Find("GuideOK"));
            Click("GuideContinue");
            yield return ReturnToBook("GuideOK");

            Click("LessonsTab2");
            Click("Replay-mag");
            yield return Until(() => CanPress("EncounterOK"), "mage replay");
            Assert.IsNull(GameObject.Find("NewInAlmanac"));
            var shot = GameObject.Find("EncounterCard/EncounterExample").transform.Find("Projectile").GetComponent<Image>();
            yield return Until(() => shot.gameObject.activeSelf && shot.enabled && shot.sprite.name != "MageFlame0",
                "animated fireball");
            StringAssert.StartsWith("MageFlame", shot.sprite.name);
            yield return Snapshot("lessons-mage");
            yield return ReturnToBook("EncounterOK");
            Click("LessonsBack");
            yield return Ready();
            Assert.IsFalse((bool)Read(Presenter, "ReadingStory"));
            Assert.AreSame(position, Cell(Hero));
            Assert.AreEqual(path, Read(build, "Path"));
            Assert.AreEqual(health, Read(Hero, "XP"));
        }

        [UnityTest]
        public IEnumerator HubKeepsTheScrollPositionWhenReturningFromAReplay()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            UnlockHub();
            yield return null;
            OpenMarketAfterDeath();
            yield return CloseHubIntro();
            yield return Until(() => CanPress("HubBack"), "hub lesson closed");
            var profile = GameType("BootStrap").GetField("GameInfoManager").GetValue(null);
            Assert.AreEqual(true, Call(profile, "HasRead", "ShopLesson"));
            var heroes = new[] { "Viking", "Archer", "Guardian", "Berserker", "Thrower", "Scout", "Sniper" };
            foreach (var id in new[] { "Arrival", "Intro-Wake", "EnemyHealth", "Exit", "Reward", "Tasks",
                "Danger", "AxeThrow" }.Concat(heroes))
            {
                Call(profile, "MarkRead", id);
            }
            Click("HubBack");
            yield return null;
            OpenMarketAfterDeath();
            Assert.IsNull(GameObject.Find("HubLessons"));
            yield return null;
            PressVisibleButton("HubHelp");
            var tab = GameObject.Find("LessonsTab0").GetComponent<Button>().image;
            Assert.AreEqual("Banners", tab.sprite.texture.name);
            Assert.AreNotSame(tab.sprite, GameObject.Find("LessonsTab1").GetComponent<Button>().image.sprite);
            Assert.IsNotNull(GameObject.Find("Replay-Arrival"));
            Canvas.ForceUpdateCanvases();
            var scroll = GameObject.Find("LessonsList").GetComponent<ScrollRect>();
            Assert.IsFalse(scroll.horizontal);
            Assert.IsNotNull(scroll.verticalScrollbar);
            Assert.IsNull(GameObject.Find("LessonsNext"));
            Assert.IsNull(GameObject.Find("LessonsPrevious"));
            Assert.Greater(scroll.content.rect.height, scroll.viewport.rect.height);
            scroll.verticalNormalizedPosition = 0;
            yield return null;
            Assert.IsFalse(scroll.viewport.rect.Contains(scroll.viewport.InverseTransformPoint(
                GameObject.Find("Replay-Arrival").transform.position)));
            Assert.IsTrue(scroll.viewport.rect.Contains(scroll.viewport.InverseTransformPoint(
                GameObject.Find("Replay-ShopLesson").transform.position)));
            yield return Snapshot("lessons-scroll");
            PressVisibleButton("Replay-ShopLesson");
            yield return Until(() => CanPress("GuideContinue"), "reopen shopping");
            yield return Snapshot("lessons-shop");
            int visits = 0;
            while (CanPress("GuideNext"))
            {
                Assert.Less(visits++, 10);
                Assert.IsNull(GameObject.Find("LessonOK"));
                Click("GuideNext");
            }
            Assert.AreEqual(1, visits, "Undeveloped plots do not reveal their lessons yet");
            Assert.IsTrue(CanPress("LessonOK"));
            Click("GuidePrevious");
            Assert.IsNull(GameObject.Find("LessonOK"));
            Click("GuideContinue");
            Click("LessonOK");
            yield return Until(() => CanPress("Replay-ShopLesson"), "return to the same entry");
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(0, scroll.verticalNormalizedPosition, .01f);
            scroll.verticalNormalizedPosition = 1;
            yield return null;
            Click("Replay-Prologue");
            yield return Until(() => CanPress("LessonOK"), "reopen first line");
            Assert.IsNull(GameObject.Find("GuideNext"), "unseen lines stay hidden");
            Click("LessonOK");
            yield return Until(() => CanPress("LessonsTab1"), "switch to classes");
            Click("LessonsTab1");
            Assert.IsNull(GameObject.Find("LessonsScrollbar"));
            foreach (string id in new[] { "Archer", "Scout", "Sniper" })
            {
                Assert.IsNull(GameObject.Find("Replay-" + id));
            }
            foreach (string id in new[] { "Viking", "Guardian", "Berserker", "Thrower" })
            {
                Click("Replay-" + id);
                yield return Until(() => CanPress("GuideContinue"), id + " without active run");
                Assert.IsNull(GameObject.Find("GuideOK"));
                var card = GameObject.Find("GuideCard").transform;
                var first = card.Find("Example");
                Click("GuideNext");
                yield return new WaitForSeconds(.35f);
                Assert.IsTrue(first == null || !first.gameObject.activeSelf);
                Assert.IsNotNull(card.Find("Example/Fighter"));
                Assert.IsEmpty(card.Find("Example").GetComponentsInChildren<Button>());
                Assert.IsTrue(CanPress("GuidePrevious"));
                Assert.IsNull(GameObject.Find("GuideNext"));
                foreach (var line in new[] { "GuideTitle", "Action", "Effect", "Tip" })
                {
                    Assert.AreEqual(false, Read(card.Find(line).GetComponent("TextMeshProUGUI"),
                        "isTextOverflowing"), id + " " + line);
                }
                Click("GuideOK");
                yield return Until(() => CanPress("LessonsBack"), "return to classes");
            }
            Click("LessonsBack");
            Assert.IsNull(GameObject.Find("HubLessons"));
            Assert.IsTrue(CanPress("HubHelp"));
        }

        private static IEnumerator ReturnToBook(string button)
        {
            Click(button);
            yield return Until(() => CanPress("LessonsBack"), "lesson index restored");
            Assert.IsFalse((bool)Read(Hero, "CanAction"));
            Assert.IsTrue((bool)Read(Presenter, "ReadingStory"));
        }
    }
}
#endif
