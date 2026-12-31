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
        public IEnumerator ThrowQuestPaysOnceAndNeverUnlocksTheArcherOrKnife()
        {
            System.IO.Directory.CreateDirectory(_profile);
            System.IO.File.WriteAllText(System.IO.Path.Combine(_profile, "achievements.json"),
                @"{""BerserkerBoss"":1,""Kill20"":19,""Kill10Range"":9}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            var manager = Find("AchievementsManager");
            void Count(string id, float amount) => Call(manager, "AddProgress", id, amount);
            Assert.AreEqual(0, ExpeditionValue("Gold"));
            Count("BerserkerBoss", 1);
            Count("Kill10Range", 1);
            Count("Kill10Range", 1);
            Assert.IsFalse((bool)Call(manager, "CheckAccessAchievement", "ArcherKnife"));
            Assert.IsFalse((bool)Call(manager, "CheckReward", "PlayerArcher"));
            Assert.AreEqual(10, ExpeditionValue("Gold"));
            Click("Canvas/Buttons/Arhives");
            yield return null;
            Click("Kill10Range/InspectTask");
            yield return new WaitForSecondsRealtime(.32f);
            Assert.AreEqual("+10 золота", TreeText("Prize0/Rarity"));
            Assert.AreSame(GameType("HubArt").GetProperty("Coin").GetValue(null),
                GameObject.Find("Prize0/Known").GetComponent<Image>().sprite);
            Assert.IsNull(GameObject.Find("Prize1"));
            yield return Snapshot("quest-throw-reward");
            Click("TaskBack");
            Click("Image/Close/Button");
            yield return null;
            Count("Kill20", 1);
            Count("Kill20", 1);
            Assert.AreEqual(20, ExpeditionValue("Gold"));
            Count("Kill50", 49);
            Assert.AreEqual(20, ExpeditionValue("Gold"));
            Count("Kill50", 2);
            Assert.AreEqual(70, ExpeditionValue("Gold"));
            Count("Kill100", 100);
            Assert.AreEqual(170, ExpeditionValue("Gold"));
            Assert.AreEqual(170L, Read(Read(HubPack, "Stats"), "Gold"));
            var income = Read(ExpeditionState(), "Income");
            Assert.AreEqual(170, Read(income, "QuestGold"));
            var lines = ((IEnumerable)Read(income, "Quests")).Cast<object>();
            Assert.AreEqual(10, Read(lines.Single(line => (string)Read(line, "Id") == "Kill10Range"), "Amount"));
            Call(manager, "BindProfile");
            Rescue(1);
            Count("Kill100", 1);
            Count("Kill10Range", 1);
            Assert.AreEqual(170, ExpeditionValue("Gold"));
            Assert.IsFalse((bool)Call(manager, "CheckAccessAchievement", "ArcherKnife"));
            Assert.IsFalse((bool)Call(manager, "CheckReward", "PlayerArcher"));
        }

        [UnityTest]
        public IEnumerator TenthLethalAxeThrowCreditsTenGoldAndReloadKeepsOneQuestLine()
        {
            yield return LoadDamageHero(@"{""Stage4"":1,""FirstBlood"":1,""Kill10Range"":9}", false);
            var manager = Find("AchievementsManager");
            Assert.IsFalse((bool)Call(manager, "CheckAchievement", "Kill10Range"));
            Assert.AreEqual(0, ExpeditionValue("Gold"));
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Thrower"));
            Click("RangeAttack");
            var target = Cell(Enemies[0]);
            CollectionAssert.Contains((IList)Read(Presenter, "GreenCells"), target);
            Tap(target);
            yield return Ready();
            Assert.IsEmpty(Enemies);
            Assert.IsFalse((bool)Read(Read(Hero, "Model"), "IsHaveWeapon"));
            Assert.IsTrue((bool)Call(manager, "CheckAchievement", "Kill10Range"));

            void CheckPayment()
            {
                var income = Read(ExpeditionState(), "Income");
                Assert.AreEqual(10, Read(income, "QuestGold"));
                var lines = ((IEnumerable)Read(income, "Quests")).Cast<object>();
                var line = lines.Single();
                Assert.AreEqual("Kill10Range", Read(line, "Id"));
                Assert.AreEqual(10, Read(line, "Amount"));
                // The enemy bounty is separate from the fixed quest prize.
                Assert.AreEqual(Call(income, "TotalGold", 0), ExpeditionValue("Gold"));
                Assert.IsFalse((bool)Call(manager, "CheckAccessAchievement", "ArcherKnife"));
                Assert.IsFalse((bool)Call(manager, "CheckReward", "PlayerArcher"));
            }

            CheckPayment();
            var balance = ExpeditionValue("Gold");
            yield return ReopenTurn(true);
            yield return Ready();
            Call(manager, "BindProfile");
            Assert.IsTrue((bool)Call(manager, "CheckAchievement", "Kill10Range"));
            Assert.AreEqual(balance, ExpeditionValue("Gold"));
            CheckPayment();
        }

        [UnityTest]
        public IEnumerator QuestGoldIsSavedWithoutUnlockingHubMidRun()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1,""Kill20"":19}", false);
            var bridge = GameType("YandexGameBridge");
            var deliver = bridge.GetMethod("Deliver", System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Static);
            Assert.IsTrue((bool)deliver.Invoke(null, new object[] { "gold_490", "quest-setup" }));
            Time.timeScale = 1;
            var manager = Find("AchievementsManager");
            Call(manager, "AddProgress", "Kill20", 1f);
            var loaded = Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            var pack = Read(loaded, "Pack");
            Assert.AreEqual(500, Read(pack, "Gold"));
            Assert.AreEqual(false, Read(Read(pack, "Journey"), "Hub"));
            Assert.AreEqual(10L, Read(Read(pack, "Stats"), "Gold"));
            Assert.IsNull(Find("Notification").transform.Find("Achievement"));
            yield return Snapshot("quest-paid");
            Call(manager, "AddProgress", "Kill20", 1f);
            Assert.AreEqual(500, ExpeditionValue("Gold"));
        }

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
            Assert.AreEqual("+10 золота", TreeText("Goals/Task1/Prize"));
            Assert.AreEqual("+50 золота", TreeText("Goals/Task2/Prize"));
            Assert.AreEqual("+50 золота", TreeText("Goals/Task3/Prize"));
            yield return Snapshot("guardian-goals");
            Call(progress, "AddProgress", "GuardianBlock", 1f);
            yield return null;
            Assert.IsNull(Find("Notification").transform.Find("Achievement"));
            var row = GameObject.Find("Goals/Task1").transform;
            Assert.AreEqual("1/4", TalentLabel(row, "Count"));
            Assert.AreEqual(1, Read(Goals().Single(goal => (string)Read(goal, "Id") == "GuardianBlock"), "Current"));
            yield return Snapshot("quest-progress");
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
            Assert.AreEqual("Путь Стража", TalentLabel(Card("Отпор I").transform, "Visual/Category"));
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
            yield return Until(() => CanPress("GameOverPanel/Button"), "restart tally");
            Click("GameOverPanel/Button");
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
