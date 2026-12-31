#if UNITY_EDITOR
using System;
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
        [UnityTest]
        public IEnumerator UpgradedLessonsShowTwoTargetsAndKeepThePlayerOnTheBoard()
        {
            yield return OpenRouteBoard();
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Thrower"));
            Train("Roll", 3);
            Train("Pin", 2);
            Call(Hero, "NextStage", false);
            var position = Cell(Hero);
            foreach (var skill in new[] { "Roll", "Pin" })
            {
                Click("Learned-feat." + skill);
                yield return Until(() => CanPress("LessonOK"), skill);
                var board = GameObject.Find("GuideCard/Example").transform;
                Assert.AreEqual(2, board.Cast<Transform>().Count(child => child.name == "Target"));
                if (skill == "Roll")
                {
                    var landing = (RectTransform)board.Find("Landing");
                    var fighter = (RectTransform)board.Find("Fighter");
                    yield return Until(() => fighter.anchoredPosition.x >= landing.anchoredPosition.x - 1, "landing");
                    Assert.Greater(landing.anchoredPosition.x, board.Cast<RectTransform>()
                        .Where(child => child.name == "Target").Max(child => child.anchoredPosition.x));
                }
                else
                {
                    yield return Until(() => board.Cast<Transform>().Count(child =>
                        child.name == "Result" && child.localScale.x > .95f) == 2, "both targets pinned");
                }
                yield return Snapshot("lesson-upgraded-" + skill);
                Click("LessonOK");
                yield return Ready();
                Assert.AreSame(position, Cell(Hero));
            }
        }

        private static string TalentLabel(Transform parent, string path)
        {
            var label = parent.Find(path);
            var text = label.GetComponent("TextMeshProUGUI") ?? label.GetComponent("TextMeshPro");
            Assert.IsNotNull(text, path);
            return (string)Read(text, "text");
        }

        [UnityTest]
        public IEnumerator FirstHitAfterDoublingShowsGuardAndBlueLossAndRecordsOnlyTheSpentCharge()
        {
            yield return OpenRouteBoard();
            Assert.AreEqual(3, Read(Hero, "XP"));
            var build = Read(Hero, "Build");
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Berserker"));
            Call(build, "Upgrade", Enum.Parse(GameType("PathTalent"), "Support"));
            Call(Hero, "NextStage", false);
            var position = Cell(Hero);
            var badge = GameObject.Find("Learned-guard1");
            Assert.IsNotNull(badge);
            Assert.AreEqual("1", TalentLabel(badge.transform, "Remaining/Label"));
            ExecuteEvents.Execute(badge, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
            Assert.IsNotNull(GameObject.Find("TalentPreview"));
            Click("Learned-guard1");
            yield return Until(() => CanPress("LessonOK"), "direct talent card");
            Assert.IsTrue((bool)Read(Presenter, "ReadingStory"));
            Assert.IsNull(GameObject.Find("TalentPreview"));
            var card = GameObject.Find("GuideCard").transform;
            StringAssert.Contains("Стойкость", TalentLabel(card, "GuideTitle"));
            StringAssert.Contains("2", TalentLabel(card, "Example/ConditionLabel"));
            StringAssert.Contains("1", TalentLabel(card, "Example/OutcomeLabel"));
            var backdrop = card.parent.GetChild(0).gameObject;
            var input = new PointerEventData(EventSystem.current) { pointerId = 12 };
            ExecuteEvents.Execute(card.gameObject, input, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(backdrop, input, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(backdrop, input, ExecuteEvents.pointerClickHandler);
            Assert.IsTrue(CanPress("LessonOK"));
            yield return Snapshot("talent-guard");
            Click("LessonOK");
            yield return Ready();
            Assert.AreSame(position, Cell(Hero));
            Assert.AreEqual(1, Read(build, "Guard"));

            int before = (int)Read(Hero, "XP");
            Call(build, "AddArmor", 1);
            Call(Hero, "RefreshStatus");
            Damage(Hero, 1);
            Assert.AreEqual(before, Read(Hero, "XP"));
            Assert.AreEqual(0, Read(build, "Ward"));
            Assert.AreEqual("0", TalentLabel(badge.transform, "Remaining/Label"));
            var hit = ((Component)position).transform.Find("ReceivedHit");
            Assert.IsNotNull(hit.Find("Guard"));
            StringAssert.Contains("−1", TalentLabel(hit, "Number"));
            StringAssert.Contains("(2)", TalentLabel(hit, "Number"));
            float speed = Time.timeScale;
            Time.timeScale = 1;
            yield return new WaitForSeconds(.16f);
            yield return Snapshot("guard-blue-loss");
            Time.timeScale = speed;

            Damage(Hero, 1);
            Assert.AreEqual(before - 2, Read(Hero, "XP"));
            Call(build, "Upgrade", Enum.Parse(GameType("PathTalent"), "Support"));
            Call(Hero, "NextStage", false);
            Assert.IsNotNull(GameObject.Find("Learned-guard2"));
            Damage(Hero, 1);
            var next = ((Component)position).GetComponentsInChildren<Transform>().Last(t => t.name == "ReceivedHit");
            StringAssert.Contains("−1", TalentLabel(next, "Number"));
            Assert.AreEqual(before - 3, Read(Hero, "XP"));
            Assert.AreEqual(1, Read(build, "Guard"));
        }

        [UnityTest]
        public IEnumerator ForgeTalentSlotsRetainTheirLessonsAndShowTheCorrectChargesAfterDamage()
        {
            yield return OpenRouteBoard();
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Berserker"));
            var build = Read(Hero, "Build");
            var attack = Enum.Parse(GameType("PathTalent"), "Attack");
            Call(build, "Upgrade", attack);
            Call(build, "Upgrade", attack);
            Call(Hero, "NextStage", false);
            var plate = (RectTransform)GameObject.Find("TalentBar").transform;
            Assert.AreEqual(new Vector2(312, 170), plate.sizeDelta);
            Assert.AreEqual("Боевой клич II", TalentLabel(plate, "Label"));
            var fury = plate.Find("Learned-fury2");
            Assert.AreEqual("Saga/Detail UI", fury.Find("Symbol").GetComponent<Image>().material.shader.name);
            Assert.AreEqual("1", TalentLabel(fury, "Remaining/Label"));
            Assert.IsNotNull(GameObject.Find("BattleCry"));
            yield return Snapshot("forge-single");

            Call(build, "Upgrade", Enum.Parse(GameType("PathTalent"), "Support"));
            foreach (var feat in new[] { "Split", "Stock", "Charge", "Grit", "Press" })
            {
                Train(feat);
            }
            Call(Hero, "AddSpeed", 1);
            Call(Hero, "NextStage", false);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(new Vector2(312, 354), plate.sizeDelta);
            Assert.AreEqual("Таланты", TalentLabel(plate, "Label"));
            Assert.AreSame(fury, plate.Find("Learned-fury2"));
            string[] keys = { "fury2", "guard1", "feat.Charge", "feat.Split", "feat.Stock", "feat.Grit", "feat.Press", "speed1" };
            int[] x = { 64, 156, 248, 64, 156, 248, 110, 202 };
            for (int i = 0; i < keys.Length; i++)
            {
                var cell = (RectTransform)plate.Find("Learned-" + keys[i]);
                Assert.IsNotNull(cell, keys[i]);
                Assert.AreEqual(new Vector2(x[i], -108 - i / 3 * 92), cell.anchoredPosition, keys[i]);
                var targets = cell.GetComponentsInChildren<Graphic>().Where(g => g.raycastTarget).ToArray();
                Assert.AreEqual(1, targets.Length, keys[i]);
                Assert.AreSame(cell, targets[0].transform);
                Assert.AreEqual("Talents", cell.Find("Symbol").GetComponent<Image>().sprite.texture.name);
            }
            Assert.AreEqual("1", TalentLabel(plate, "Learned-guard1/Remaining/Label"));
            Assert.IsFalse(plate.Find("Learned-speed1/Remaining").gameObject.activeSelf);
            yield return Snapshot("forge-eight");
            Call(build, "AddArmor", 1);
            Damage(Hero, 2);
            foreach (var id in new[] { "feat.Charge", "feat.Grit" })
            {
                var cell = plate.Find("Learned-" + id);
                Assert.IsTrue(cell.Find("Remaining/Plus").gameObject.activeInHierarchy);
                Assert.AreEqual("slot_rim_ready", cell.Find("Rim").GetComponent<Image>().sprite.name);
            }
            var guard = plate.Find("Learned-guard1");
            Assert.AreEqual("0", TalentLabel(guard, "Remaining/Label"));
            Assert.AreEqual("slot_rim_spent", guard.Find("Rim").GetComponent<Image>().sprite.name);
            Assert.AreEqual(.54f, guard.Find("Symbol").GetComponent<Image>().color.a, .001f);
            yield return Ready();
            yield return Snapshot("forge-eight-wounded");
            var pointer = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(guard.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
            Assert.AreEqual("slot_rim_hover", guard.Find("Rim").GetComponent<Image>().sprite.name);
            Assert.AreEqual("0", TalentLabel(guard, "Remaining/Label"));
            Assert.AreEqual("slot_rim_normal", fury.Find("Rim").GetComponent<Image>().sprite.name);
            var sheet = GameObject.Find("TalentPreview");
            Assert.IsNotNull(sheet);
            StringAssert.Contains("Стойкость", TalentLabel(sheet.transform, "Name"));
            ExecuteEvents.Execute(guard.gameObject, pointer, ExecuteEvents.pointerExitHandler);
            Assert.IsNull(GameObject.Find("TalentPreview"));
            Assert.AreEqual("slot_rim_spent", guard.Find("Rim").GetComponent<Image>().sprite.name);
        }

        [UnityTest]
        public IEnumerator ManyTalentsFitAndOpenTheSameCardFromBookWithoutChangingTheTurn()
        {
            yield return OpenRouteBoard();
            Assert.IsNull(GameObject.Find("TalentBar"));
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Thrower"));
            var build = Read(Hero, "Build");
            foreach (var slot in new[] { "Attack", "Support" })
            {
                Call(build, "Upgrade", Enum.Parse(GameType("PathTalent"), slot));
            }
            foreach (var feat in new[] { "Pierce", "Cover", "Intercept", "Split", "Stock", "Charge", "Roll",
                "Wall", "Chase", "Disarm", "Pin", "Rest", "Chips", "Bounce", "Push", "Barrel", "Hook" })
            {
                Train(feat);
            }
            Call(Hero, "AddSpeed", 1);
            Call(Hero, "NextStage", false);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var plate = (RectTransform)GameObject.Find("TalentBar").transform;
            var badges = plate.GetComponentsInChildren<Button>();
            Assert.AreEqual(20, badges.Length);
            Vector2 Position(int id) => ((RectTransform)badges[id - 1].transform).anchoredPosition;
            Assert.Greater(Position(2).x, Position(1).x);
            Assert.AreEqual(Position(1).y, Position(2).y);
            Assert.AreEqual(Position(1).x, Position(3).x);
            Assert.AreEqual(Position(2).x, Position(4).x);
            Assert.Less(Position(3).y, Position(1).y);
            Assert.AreEqual(Position(3).y, Position(4).y);
            Assert.AreEqual(Position(1).y, Position(5).y);
            Assert.AreEqual(Position(3).y, Position(6).y);
            Assert.AreEqual(Position(5).x, Position(6).x);
            Assert.Less(Position(7).y, Position(6).y);
            Assert.AreEqual(Position(7).y, Position(9).y);
            Assert.AreEqual(Position(1).y, Position(10).y);
            Assert.AreEqual(Position(3).y, Position(11).y);
            Assert.AreEqual(Position(7).y, Position(12).y);
            Assert.Greater(Position(10).x, Position(9).x);
            Assert.AreEqual(Position(10).x, Position(12).x);
            Assert.Less(Position(13).y, Position(12).y);
            foreach (var button in badges)
            {
                var rect = (RectTransform)button.transform;
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                foreach (var point in corners)
                {
                    Assert.IsTrue(plate.rect.Contains(plate.InverseTransformPoint(point)), rect.name);
                }
            }
            yield return Snapshot("talent-many");
            var position = Cell(Hero);
            Click("Help");
            Click("LessonsTab4");
            Assert.IsNull(GameObject.Find("Replay-guard1"));
            Click("Replay-agility1");
            yield return Until(() => CanPress("LessonOK"), "thrower talent replay");
            yield return ReturnToBook("LessonOK");
            Assert.IsNotNull(GameObject.Find("Replay-agility1"));
            Canvas.ForceUpdateCanvases();
            var book = GameObject.Find("LessonsList").GetComponent<ScrollRect>();
            Assert.Greater(book.content.childCount, 8);
            Assert.IsNotNull(book.verticalScrollbar);
            book.verticalNormalizedPosition = 0;
            yield return null;
            Assert.AreEqual(0, book.verticalNormalizedPosition, .01f);
            Assert.IsTrue(book.viewport.rect.Contains(book.viewport.InverseTransformPoint(
                book.content.GetChild(book.content.childCount - 1).position)));
            Assert.IsNull(GameObject.Find("LessonsPrevious"));
            yield return Snapshot("talent-book");
            Click("LessonsBack");
            yield return Ready();
            Assert.AreSame(position, Cell(Hero));
            Assert.AreEqual(0, Read(build, "FreeSteps"));

            const BindingFlags statics = BindingFlags.Static | BindingFlags.NonPublic;
            GameType("TalentTree").GetMethod("RevealAll", statics).Invoke(null, null);
            var type = GameType("TalentLesson");
            var all = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type));
            type.GetMethod("Collect", statics).Invoke(null, new object[] { all, null, true });
            Assert.AreEqual(43, all.Count, "Four future Archer lessons stay hidden");
            foreach (var lesson in all)
            {
                var line = (string)Call(lesson, "Example");
                Assert.AreEqual(2, line.Split('\n').Length, line);
                StringAssert.DoesNotContain("{", line);
                StringAssert.DoesNotContain("{", (string)Read(lesson, "Details"));
                var page = new GameObject("Sample", typeof(RectTransform)).GetComponent<RectTransform>();
                page.SetParent(plate.root, false);
                Call(lesson, "Show", page, (Action)(() => { }));
                var board = page.Find("GuideCard/Example");
                Assert.NotNull(board.Find("Hex"), line);
                Assert.NotNull(board.Find("Fighter"), line);
                Assert.IsEmpty(board.GetComponentsInChildren<Button>(), line);
                string id = (string)Read(Read(lesson, "Card"), "Id");
                if (id == "feat.Roll" || id == "feat.Wall")
                {
                    var hero = (RectTransform)board.Find("Fighter");
                    var from = hero.anchoredPosition;
                    Assert.NotNull(board.Find("Target"));
                    Assert.NotNull(board.Find("Command"));
                    if (id == "feat.Roll")
                    {
                        var destination = board.Find("Landing").GetComponent<Image>();
                        yield return Until(() => destination.color != Color.white, "roll landing highlighted");
                        yield return Snapshot("roll-choice");
                        yield return Until(() => hero.anchoredPosition.x > from.x + 190, "roll across the enemy");
                    }
                    else
                    {
                        Assert.NotNull(board.Find("Wall"));
                        yield return Until(() => board.Find("Result").localScale.x > .95f, "added damage");
                    }
                    yield return Snapshot("example-" + id);
                }
                page.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(page.gameObject);
            }
        }
    }
}
#endif
