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
            StringAssert.StartsWith("0 ", TalentLabel(next, "Number"));
            Assert.AreEqual(before - 2, Read(Hero, "XP"));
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
            Click("LessonsNext");
            yield return null;
            Assert.IsNotNull(GameObject.Find("LessonsPrevious"));
            yield return Snapshot("talent-book");
            Click("LessonsBack");
            yield return Ready();
            Assert.AreSame(position, Cell(Hero));
            Assert.AreEqual(1, Read(build, "FreeSteps"));

            const BindingFlags statics = BindingFlags.Static | BindingFlags.NonPublic;
            GameType("TalentTree").GetMethod("RevealAll", statics).Invoke(null, null);
            var type = GameType("TalentLesson");
            var all = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type));
            type.GetMethod("Collect", statics).Invoke(null, new object[] { all, null, true });
            Assert.AreEqual(41, all.Count);
            foreach (var lesson in all)
            {
                var sample = Call(lesson, "Example");
                Assert.IsNotNull(Read(sample, "Item1"));
                Assert.IsNotNull(Read(sample, "Item2"));
                var line = (string)Read(sample, "Item3");
                Assert.AreEqual(2, line.Split('\n').Length, line);
                StringAssert.DoesNotContain("{", line);
                StringAssert.DoesNotContain("{", (string)Read(lesson, "Details"));
            }
        }
    }
}
#endif
