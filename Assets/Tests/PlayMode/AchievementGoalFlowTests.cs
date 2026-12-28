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
        public IEnumerator ForgeQuestFoldKeepsTheBoardFreeAndRestoresLiveGoalsAfterReload()
        {
            yield return LoadTempleFloor(0, 21);
            var position = Layout();
            var full = (RectTransform)GameObject.Find("Goals").transform;
            Assert.AreEqual(new Vector2(335, 784), full.sizeDelta);
            Assert.AreEqual(-145, full.anchoredPosition.y + full.rect.yMax, .01f);
            Assert.AreEqual("path_guardian", GameObject.Find("ClassName").GetComponent<Button>().targetGraphic
                .GetComponent<Image>().sprite.name);
            string first = TreeText("Goals/Task1/Objective");
            yield return Snapshot("quest-open");
            PressVisibleButton("ToggleQuests");
            yield return null;
            Assert.AreEqual(new Vector2(335, 112), full.sizeDelta);
            Assert.IsFalse(GameObject.Find("Goals/Task1"));
            Assert.IsFalse(GameObject.Find("Image/Scroll View"));
            Assert.IsTrue((bool)Read(Hero, "CanAction"));
            Assert.AreEqual(position, Layout());
            Assert.IsTrue((bool)Read(ExpeditionState(), "QuestsCollapsed"));
            yield return Snapshot("quest-folded");
            PressVisibleButton("Goals");
            yield return null;
            Assert.IsTrue(GameObject.Find("Image/Scroll View"));
            Click("Image/Close/Button");
            yield return Ready();
            Assert.IsFalse(GameObject.Find("Goals/Task1"));
            yield return ReopenTurn();
            yield return Ready();
            Assert.IsTrue(CanPress("ToggleQuests"));
            Assert.IsFalse(GameObject.Find("Goals/Task1"));
            Assert.AreEqual(position, Layout());
            PressVisibleButton("ToggleQuests");
            yield return null;
            Assert.AreEqual(first, TreeText("Goals/Task1/Objective"));
            Assert.IsFalse((bool)Read(ExpeditionState(), "QuestsCollapsed"));
            Assert.AreEqual(position, Layout());
            yield return Snapshot("quest-restored");
        }

        [UnityTest]
        public IEnumerator GuardianTasksTrackTheChosenTalentAndPersistBetweenRuns()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();
            yield return ClearWave();
            yield return DescendWithoutCards();
            yield return ClearWave();
            yield return DescendWithoutCards();
            yield return ClearWave();

            void Exit()
            {
                var stairs = ((int, int))Read(Model, "StairPosition");
                Tap(Call(Map, "GetCellWithXY", stairs.Item1, stairs.Item2));
            }
            Button Card(string title) => GameObject.Find("Canvas/RewardsPanel/Grid")
                .GetComponentsInChildren<Button>().Single(button =>
                    (string)Read(Read(button.GetComponent(GameType("RewardCard")), "_reward"), "Name") == title);
            Exit();
            yield return AfterThirdFloor();
            GameObject.Find("Canvas/RewardsPanel/Grid").GetComponentsInChildren<Button>()[0].onClick.Invoke();
            yield return Ready();
            yield return ClearWave();
            Exit();
            yield return ReadDiscoveries("Выбор пути");
            yield return Until(() => Find("RewardCard"), "path choice");
            Card("Страж").onClick.Invoke();
            yield return Ready();
            var progress = Find("AchievementsManager");
            object[] Goals() => ((IEnumerable)Call(progress, "GetRecommended", Hero,
                Read(Find("MSManager"), "Floor"))).Cast<object>().ToArray();
            CollectionAssert.AreEqual(new[] { "GuardianBlock", "GuardianShield", "GuardianTalent" },
                Goals().Select(goal => Read(goal, "Id")).ToArray());
            yield return Snapshot("guardian-goals");
            float noticeSpeed = Time.timeScale;
            Time.timeScale = 1;
            Call(progress, "AddProgress", "GuardianBlock", 1f);
            var notice = Find("Notification").transform.Find("Achievement");
            yield return Until(() => notice.GetComponent<CanvasGroup>().alpha > .99f, "quest banner");
            string status = TalentLabel(notice, "QuestNotice");
            var row = GameObject.Find("Goals/Task1").transform;
            StringAssert.Contains($"Квест «{TalentLabel(row, "Objective")}»", status);
            Assert.AreEqual("1/4", TalentLabel(row, "Count"));
            StringAssert.Contains(TalentLabel(row, "Count"), status);
            Assert.AreEqual(1, Read(Goals().Single(goal => (string)Read(goal, "Id") == "GuardianBlock"), "Current"));
            yield return Snapshot("quest-notice");
            Time.timeScale = noticeSpeed;
            PressVisibleButton("Goals");
            yield return null;
            Assert.IsTrue(GameObject.Find("Image/Scroll View"));
            Click("Image/Close/Button");
            yield return Ready();
            Assert.IsFalse(GameObject.Find("Image/Scroll View"));
            PressVisibleButton("ToggleQuests");
            Assert.IsFalse(GameObject.Find("Goals/Task1"));
            yield return ClearWave();
            Exit();
            yield return Until(() => Find("RewardCard"), "first two talents");
            DrawContaining(5, "riposte1", "bastion1");
            Assert.AreEqual("СТРАЖ", TalentLabel(Card("Отпор I").transform, "Category"));
            yield return Snapshot("guardian-talents");
            Card("Оплот I").onClick.Invoke();
            yield return Ready();
            var build = Read(Hero, "Build");
            Assert.AreEqual(2, Read(build, "ArmorPoints"));
            Assert.AreEqual(1, Read(Goals().Single(goal => (string)Read(goal, "Id") == "GuardianTalent"), "Current"));
            Assert.IsFalse(GameObject.Find("Goals/Task1"));
            PressVisibleButton("ToggleQuests");
            yield return null;
            Assert.IsTrue(GameObject.Find("Goals/Task1"));
            Assert.IsTrue(GameObject.Find("Goals").transform.Cast<Transform>().Any(row =>
                row.gameObject.activeSelf && row.Find("Count") && TreeText("Goals/" + row.name + "/Count") == "1/2"));
            yield return Snapshot("guardian-trained");
            var saved = System.IO.File.ReadAllText(System.IO.Path.Combine(_profile, "achievements.json"));
            StringAssert.IsMatch(@"""GuardianTalent""\s*:\s*1", saved);
            StringAssert.IsMatch(@"""GuardianKills""\s*:\s*[1-9]", saved);
            StringAssert.IsMatch(@"""ThrowerKills""\s*:\s*0", saved);
            var manager = Find("MSManager");
            Call(manager, "ReloadLevel");
            yield return Until(() => Find("MSManager") != manager && Map && Hero, "new run");
            Assert.AreEqual("None", Read(Read(Hero, "Build"), "Path").ToString());
            Assert.AreEqual(0, Read(Read(Hero, "Build"), "SupportRank"));
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            Assert.AreEqual(1, Read(Goals().Single(goal => (string)Read(goal, "Id") == "GuardianTalent"), "Current"));
        }

        [UnityTest]
        public IEnumerator GoalsFollowUnlocksAndAllVikingPathsRemainAvailable()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            var progress = Find("AchievementsManager");
            IEnumerable Goals(int floor) => (IEnumerable)Call(progress, "GetRecommended", Hero, floor);
            Assert.IsEmpty(Goals(1));
            Call(Find("TutorManager"), "SkipTutor");
            yield return Loaded("SampleScene");
            yield return Ready();

            var changes = progress.GetType().GetEvent("ProgressChanged");
            int updates = 0;
            Action onChanged = () => updates++;
            changes.AddEventHandler(progress, onChanged);
            try
            {
                var ids = Goals(1).Cast<object>().Select(item => Read(item, "Id")).ToArray();
                CollectionAssert.AreEqual(new[] { "FirstBlood", "Stage4", "Stage5" }, ids);
                Call(progress, "AddProgress", "BreakCrate", 1f);
                Assert.AreEqual(0, updates, "Locked goals do not trigger updates");
                Call(progress, "AddProgress", "FirstBlood", 1f);
                yield return ReadDiscoveries("Пропуск хода");
                CollectionAssert.AreEqual(new[] { "BreakCrate", "Stage4", "Stage5" },
                    Goals(2).Cast<object>().Select(item => Read(item, "Id")).ToArray());
                Call(progress, "AddProgress", "BreakCrate", 1f);
                Assert.AreEqual(true, Call(progress, "CheckReward", "Loot"));
                yield return ReadDiscoveries("Руна удара", "Руна щита");
                Call(progress, "AddProgress", "FirstLoot", 2f);
                Assert.AreEqual(false, Call(progress, "CheckReward", "Rocks"));
                var loot = Goals(3).Cast<object>().Single(item => (string)Read(item, "Id") == "FirstLoot");
                Assert.AreEqual(2, Read(loot, "Current"));
                Assert.AreEqual(3, Read(loot, "Target"));
                Call(progress, "AddProgress", "FirstLoot", 1f);
                yield return ReadDiscoveries("Скалы");
                Assert.AreEqual(true, Call(progress, "CheckReward", "Rocks"));
                Assert.AreEqual(4, updates);

                var cards = (Component)Read(Find("MSManager"), "rewardsManager");
                cards.gameObject.SetActive(true);
                void CheckPaths()
                {
                    Call(cards, "SetRewards", 4);
                    var names = GameObject.Find("Canvas/RewardsPanel/Grid").GetComponentsInChildren<Button>()
                        .Select(button => Read(Read(button.GetComponent(GameType("RewardCard")), "_reward"), "Name"));
                    CollectionAssert.AreEqual(new[] { "Берсерк", "Страж", "Метатель" }, names.ToArray());
                }
                CheckPaths();
                Call(progress, "AddProgress", "Stage4", 1f);
                yield return ReadDiscoveries("Бросок топора");
                Assert.AreEqual(true, Call(progress, "CheckReward", "AxeRangeAttack"));
                Assert.AreEqual(false, Call(progress, "CheckReward", "Health"));
                Assert.AreEqual(false, Call(progress, "CheckReward", "Abbyss"));
                Assert.AreEqual(false, Call(progress, "CheckReward", "EnemyArcher"));
                Call(progress, "AddProgress", "Stage4", 1f);
                Assert.AreEqual(false, Read(progress, "IsRevealing"));
                CheckPaths();
                Call(progress, "ResetProgress");
                Assert.AreEqual(6, updates);
                Assert.AreEqual(false, Call(progress, "CheckReward", "AxeRangeAttack"));
                Assert.AreEqual(false, Call(progress, "CheckAchievement", "Stage4"));
                Assert.AreEqual(false, Call(progress, "CheckReward", "Loot"));
                Assert.AreEqual(false, Call(progress, "CheckAccessAchievement", "FirstLoot"));
                Assert.AreEqual(false, Call(progress, "CheckReward", "Rocks"));
            }
            finally
            {
                changes.RemoveEventHandler(progress, onChanged);
            }
        }
    }
}
#endif
