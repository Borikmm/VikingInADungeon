#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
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
        private const string Book = "Canvas/Almanac/";
        private static readonly string[] AlmanacEnemies = { "warrior", "tank", "archer", "killer", "mag", "Boss" };

        private static void CheckAlmanac(int known)
        {
            var page = GameObject.Find("Canvas/Almanac");
            Assert.IsTrue(page.GetComponent<Image>().raycastTarget);
            Assert.IsNull(page.GetComponent<Button>());
            Assert.AreEqual("Встречено " + known + "/6",
                Read(GameObject.Find(Book + "Count").GetComponent("TextMeshProUGUI"), "text"));
            for (int i = 0; i < AlmanacEnemies.Length; i++)
            {
                var path = Book + "Entry-" + AlmanacEnemies[i];
                Assert.IsTrue(CanPress(path));
                Assert.AreEqual(i < known, GameObject.Find(path + "/Portrait") != null);
                Assert.AreEqual(i >= known, GameObject.Find(path + "/Locked") != null);
            }

            var back = GameObject.Find(Book + "Back").GetComponent<Button>();
            var pointer = new PointerEventData(EventSystem.current);
            back.OnPointerDown(pointer);
            ExecuteEvents.ExecuteHierarchy(page, pointer, ExecuteEvents.pointerUpHandler);
            back.OnPointerUp(pointer);
            ExecuteEvents.ExecuteHierarchy(page, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(page, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(page, pointer, ExecuteEvents.pointerClickHandler);
            Assert.IsTrue(page.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator AlmanacRemembersEncountersAndResetLocksAllEntries()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Almanac");
            CheckAlmanac(0);
            Click(Book + "Entry-killer");
            yield return new WaitForSeconds(.25f);
            Assert.IsNull(GameObject.Find(Book + "Details/Portrait"));
            Assert.IsNotNull(GameObject.Find(Book + "Details/Locked"));
            Assert.IsNotNull(GameObject.Find(Book + "Details/Hint"));
            yield return Snapshot("almanac-locked");
            Click(Book + "Back");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.IsNull(GameObject.Find("LessonOK"));
            Click("Canvas/Pause");
            Click("Canvas/PausePanel/Almanac");
            CheckAlmanac(1);
            Assert.AreEqual(false, Read(Hero, "CanAction"));
            yield return new WaitForSeconds(.25f);
            yield return Snapshot("almanac-first");
            Click(Book + "Back");
            Assert.AreEqual(false, Read(Hero, "CanAction"));
            Click("Canvas/PausePanel/Continue");
            Assert.AreEqual(true, Read(Hero, "CanAction"));

            for (int floor = 2; floor <= 20; floor++)
            {
                yield return DescendWithoutCards();
                int expected = new[] { 1, 4, 5, 7, 10, 20 }.Count(first => first <= floor);
                var profile = Activator.CreateInstance(GameType("GameInfoManager"));
                Call(profile, "Init");
                for (int i = 0; i < AlmanacEnemies.Length; i++)
                {
                    Assert.AreEqual(i < expected, Call(profile, "HasEncountered",
                        Enum.Parse(GameType("EnemyType"), AlmanacEnemies[i])), AlmanacEnemies[i] + " on " + floor);
                }
            }

            Call(Find("MSManager"), "ExitInMenu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Almanac");
            CheckAlmanac(6);
            foreach (string type in AlmanacEnemies)
            {
                Click(Book + "Entry-" + type);
                yield return new WaitForSeconds(.25f);
                var card = GameObject.Find(Book + "Details");
                Assert.IsNotNull(card.transform.Find("Portrait").GetComponent<Image>().sprite);
                Assert.AreEqual(type == "Boss", card.transform.Find("Phases") != null);
                Assert.AreEqual(type == "tank", card.transform.Find("Portrait/Shield") != null);
                Assert.IsNull(card.transform.Find("Locked"));
                Assert.IsNotNull(card.transform.Find("Behavior"));
                Assert.IsNotNull(card.transform.Find("Tip"));
                yield return Snapshot("almanac-" + type);
                foreach (string name in new[] { "Title", "Behavior", "Tip" })
                {
                    var text = card.transform.Find(name).GetComponent("TextMeshProUGUI");
                    Assert.AreEqual(false, Read(text, "isTextOverflowing"), type + " " + name);
                }
                if (type == "Boss")
                {
                    continue;
                }
                for (int rank = 1; rank <= 3; rank++)
                {
                    var stats = ((int hp, int damage))GameType("EnemyRanks").GetMethod("Stats")
                        .Invoke(null, new object[] { Enum.Parse(GameType("EnemyType"), type), rank });
                    var plate = card.transform.Find("Rank " + rank);
                    Assert.AreEqual(stats.hp.ToString(), Read(plate.Find("Health").GetComponent("TextMeshProUGUI"), "text"));
                    Assert.AreEqual(stats.damage.ToString(), Read(plate.Find("Damage").GetComponent("TextMeshProUGUI"), "text"));
                }
            }

            Click(Book + "Back");
            Call(Find("AchievementsManager"), "ResetProgress");
            Click("Canvas/Buttons/Almanac");
            CheckAlmanac(0);
            Click(Book + "Back");
            Assert.IsTrue(CanPress("Canvas/Buttons/Start"));
        }
    }
}
#endif
