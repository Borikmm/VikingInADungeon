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
                    Call(cards, "SetRewards", 3);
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
