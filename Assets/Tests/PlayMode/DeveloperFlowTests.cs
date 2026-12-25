#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static bool DeveloperEnabled => (bool)GameType("DeveloperMode")
            .GetProperty("Enabled", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        private static string CurrentSaveDirectory => (string)GameType("GameInfoManager")
            .GetProperty("SaveDirectory").GetValue(null);
        private static int DeveloperGold => (int)GameType("Expedition").GetProperty("Gold").GetValue(null);

        private IEnumerator OpenDeveloperPanel()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Assert.IsFalse(DeveloperEnabled);
            Assert.AreEqual(_profile, CurrentSaveDirectory);
            PressVisibleButton("Canvas/Buttons/Settings");
            yield return null;
            PressVisibleButton("DeveloperSettings");
            yield return null;
            Assert.IsTrue(GameObject.Find("DeveloperWindow"));
            Assert.IsNull(GameObject.Find("DevStart"));
            PressVisibleButton("DeveloperToggle");
            yield return null;
            Assert.IsTrue(DeveloperEnabled);
            Assert.AreEqual(Path.Combine(_profile, "Developer"), CurrentSaveDirectory);
            Assert.IsTrue(CanPress("DevStart"));
        }

        [UnityTest]
        public IEnumerator DeveloperProfileKeepsItsOwnProgressAcrossToggles()
        {
            yield return OpenDeveloperPanel();
            var progress = Find("AchievementsManager");
            string original = File.ReadAllText(Path.Combine(_profile, "gameInfo.json"));
            Assert.IsFalse((bool)Call(progress, "CheckAchievement", "Stage4"));
            Assert.IsFalse((bool)Call(progress, "CheckReward", "PlayerArcher"));
            Assert.IsEmpty(KnownTalents);
            Assert.AreEqual(0, DeveloperGold);
            PressVisibleButton("DevAchievements");
            yield return null;
            Assert.IsFalse(CanPress("DevPrev"));
            PressVisibleButton("DevNext");
            yield return null;
            PressVisibleButton("DevPrev");
            yield return null;
            for (int page = 0; page < 30 && !CanPress("DevGrant-Stage4"); page++)
            {
                Assert.IsTrue(CanPress("DevNext"), "Stage4 missing from the achievement list");
                PressVisibleButton("DevNext");
                yield return null;
            }
            PressVisibleButton("DevGrant-Stage4");
            yield return null;
            Assert.IsTrue((bool)Call(progress, "CheckAchievement", "Stage4"));
            Assert.IsFalse(CanPress("DevGrant-Stage4"));
            Assert.IsFalse((bool)Call(progress, "CheckAchievement", "Finall"));
            yield return Snapshot("dev-achievements");
            PressVisibleButton("DevAll");
            yield return null;
            Assert.IsTrue((bool)Call(progress, "CheckAchievement", "Finall"));
            Assert.IsTrue((bool)Call(progress, "CheckReward", "PlayerArcher"));
            Assert.IsTrue((bool)JourneyValue("Unlocked"));
            Assert.IsFalse((bool)Read(progress, "IsRevealing"));
            Assert.IsEmpty(KnownTalents);

            PressVisibleButton("DevLate");
            yield return null;
            PressVisibleButton("DevSupplies");
            yield return null;
            PressVisibleButton("DevRecruit");
            yield return null;
            PressVisibleButton("DevTree");
            yield return null;
            Assert.AreEqual(10000, DeveloperGold);
            Assert.AreEqual(30, TeamValue("Stones"));
            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, (int[])Read(ExpeditionState(), "Levels"));
            Assert.AreEqual(63, KnownTalents.Count);
            yield return Snapshot("dev-late");

            string developer = CurrentSaveDirectory;
            Assert.IsTrue(File.Exists(Path.Combine(developer, "achievements.json")));
            Assert.IsTrue(File.Exists(Path.Combine(developer, "gameInfo.json")));
            PressVisibleButton("DeveloperToggle");
            yield return null;
            Assert.IsFalse(DeveloperEnabled);
            Assert.AreEqual(_profile, CurrentSaveDirectory);
            Assert.AreEqual(original, File.ReadAllText(Path.Combine(_profile, "gameInfo.json")));
            Assert.IsFalse((bool)Call(progress, "CheckAchievement", "Stage4"));
            Assert.IsFalse((bool)Call(progress, "CheckReward", "PlayerArcher"));
            Assert.IsFalse((bool)JourneyValue("Unlocked"));
            Assert.IsEmpty(KnownTalents);
            Assert.AreEqual(0, DeveloperGold);
            Assert.AreEqual(0, TeamValue("Stones"));
            yield return Snapshot("dev-disabled");
            PressVisibleButton("DeveloperToggle");
            yield return null;
            Assert.AreEqual(developer, CurrentSaveDirectory);
            Assert.AreEqual(10000, DeveloperGold);
            Assert.AreEqual(63, KnownTalents.Count);
            Assert.IsTrue((bool)Call(progress, "CheckAchievement", "Stage4"));
            Assert.IsTrue((bool)Call(progress, "CheckReward", "PlayerArcher"));
            PressVisibleButton("DeveloperClose");
            yield return null;
            Assert.IsNull(GameObject.Find("DeveloperWindow"));
            Assert.IsTrue(CanPress("DeveloperSettings"));
        }

        [UnityTest]
        public IEnumerator DeveloperQuickStartRestoresTheChosenPathAndCanClearTheFloor()
        {
            yield return OpenDeveloperPanel();
            Assert.IsNull(GameObject.Find("DevPathGuardian"));
            PressVisibleButton("DevFloor4");
            yield return null;
            Assert.IsNull(GameObject.Find("DevPathGuardian"));
            PressVisibleButton("DevPlus1");
            yield return null;
            Assert.IsTrue(CanPress("DevPathGuardian"));
            PressVisibleButton("DevPathArcher");
            yield return null;
            Assert.IsNull(GameObject.Find("DevPathGuardian"));
            Assert.IsTrue(CanPress("DevPathSniper"));
            PressVisibleButton("DevPathViking");
            yield return null;
            PressVisibleButton("DevFloor20");
            yield return null;
            PressVisibleButton("DevPlus10");
            yield return null;
            PressVisibleButton("DevMinus1");
            yield return null;
            PressVisibleButton("DevPathGuardian");
            yield return null;
            PressVisibleButton("DevStrong");
            yield return null;
            yield return Snapshot("dev-quick");
            PressVisibleButton("DevStart");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.IsTrue(DeveloperEnabled);
            Assert.AreEqual(29, JourneyValue("CurrentFloor"));
            Assert.AreEqual(29, Read(Find("MSManager"), "Floor"));
            var build = Read(Hero, "Build");
            Assert.AreEqual("Guardian", Read(build, "Path").ToString());
            Assert.AreEqual(2, Read(build, "AttackRank"));
            Assert.AreEqual(2, Read(build, "SupportRank"));
            Assert.Greater((int)Read(build, "WardCapacity"), 0);
            Assert.Greater((int)Read(build, "HealthUpgrades"), 0);
            Assert.Greater((int)Read(build, "DamageUpgrades"), 0);
            CollectionAssert.IsSubsetOf(new[] { "guardian", "riposte2", "bastion2", "speed2", "armor" }, KnownTalents);
            Assert.IsNotEmpty(Enemies);
            yield return Snapshot("dev-guardian");
            PressVisibleButton("Canvas/Pause");
            yield return Until(() => CanPress("DevClearFloor"), "developer command in pause menu");
            yield return Snapshot("dev-pause");
            PressVisibleButton("DevClearFloor");
            yield return Until(() => Enemies.Count == 0, "developer clear must dispatch enemy deaths");
            Assert.IsNull(GameObject.Find("PausePanel"));
            Assert.Greater(DeveloperGold, 0);
        }

        [UnityTest]
        public IEnumerator DeveloperApproachToJarlDoesNotTeachTheFirstBoss()
        {
            yield return OpenDeveloperPanel();
            PressVisibleButton("DevLate");
            yield return null;
            PressVisibleButton("DevRecruit");
            yield return null;
            PressVisibleButton("DevQuick");
            yield return null;
            PressVisibleButton("DevFloor50");
            yield return null;
            PressVisibleButton("DevMinus1");
            yield return null;
            PressVisibleButton("DevPathThrower");
            yield return null;
            PressVisibleButton("DevStrong");
            yield return null;
            PressVisibleButton("DevStart");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(49, JourneyValue("CurrentFloor"));
            Assert.AreEqual(4, Read(Read(Hero, "Build"), "SupportRank"));
            CollectionAssert.Contains(KnownTalents, "agility4");
            var boss = System.Enum.Parse(GameType("EnemyType"), "Boss");
            Assert.IsTrue((bool)Call(ProfileForParty(), "HasEncountered", boss));
            Assert.IsFalse((bool)Call(ProfileForParty(), "HasSpecial", "frost"));
            yield return OpenRewardChoice();
            RewardButtons()[0].onClick.Invoke();
            yield return Until(() => (int)JourneyValue("CurrentFloor") == 50 && (bool)Read(Hero, "CanAction"),
                "Jarl without first boss tutorial");
            yield return new WaitForSeconds(.45f);
            Assert.IsFalse((bool)Read(Presenter, "ReadingStory"));
            Assert.IsTrue((bool)Call(ProfileForParty(), "HasSpecial", "frost"));
            Assert.IsNotNull(Find("DungeonBoss"));
            yield return Snapshot("dev-jarl");
        }

        [UnityTest]
        public IEnumerator DeveloperBossShortcutSavesVictoryAndOffersBossRestart()
        {
            yield return OpenDeveloperPanel();
            Assert.IsFalse((bool)JourneyValue("Unlocked"));
            PressVisibleButton("DevBoss");
            yield return Until(() => GameObject.Find("BossVictory"), "direct boss victory");
            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name);
            Assert.IsFalse(GameObject.Find("Hub"));
            Assert.IsFalse((bool)JourneyValue("Unlocked"), "The first boss paid less than the hub threshold");
            Assert.IsTrue((bool)JourneyValue("BossReward"));
            Assert.AreEqual(21, JourneyValue("NextFloor"));
            Assert.AreEqual(20, Read(ExpeditionState(), "LastBoss"));
            Assert.IsTrue(DeveloperEnabled);
            yield return new WaitForSeconds(.4f);
            yield return Snapshot("dev-boss");
            PressVisibleButton("NewRun");
            yield return null;
            Assert.AreEqual(0, Read(ExpeditionState(), "LastBoss"));
            Assert.IsNull(GameObject.Find("BossVictory"));
            var profile = System.Activator.CreateInstance(GameType("GameInfoManager"));
            Call(profile, "Init");
            var saved = Read(Read(profile, "Pack"), "Journey");
            Assert.AreEqual(21, Read(Read(saved, "Passage"), "Floor"));
            Assert.AreEqual(20, Read(saved, "HighestBoss"));
            Assert.IsFalse(CanPress("StartAt50"));
            yield return Snapshot("choose-boss-start");
            string before = JsonUtility.ToJson(Read(ExpeditionState(), "Passage"));
            PressVisibleButton("StartAt20");
            yield return null;
            Assert.IsTrue(CanPress("ArenaGuardian"));
            Assert.IsTrue(CanPress("ArenaBerserker"));
            Assert.IsTrue(CanPress("ArenaThrower"));
            Assert.IsFalse(CanPress("ArenaScout"));
            Assert.IsFalse(CanPress("ArenaSniper"));
            PressVisibleButton("ArenaBack");
            yield return null;
            Assert.IsTrue(CanPress("ResumeRun"));
            Assert.AreEqual(21, JourneyValue("NextFloor"));
            Assert.AreEqual(before, JsonUtility.ToJson(Read(ExpeditionState(), "Passage")));
            PressVisibleButton("StartAt20");
            yield return null;
            PressVisibleButton("ArenaBerserker");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(20, JourneyValue("CurrentFloor"));
            Assert.IsNotNull(Find("DungeonBoss"));
            var build = Read(Hero, "Build");
            Assert.AreEqual("Berserker", Read(build, "Path").ToString());
            Assert.AreEqual(5, Read(build, "HealthUpgrades"));
            Assert.AreEqual(3, Read(build, "DamageUpgrades"));
            Assert.AreEqual(3, Read(build, "WardCapacity"));
        }

        [UnityTest]
        public IEnumerator DeveloperArcherStartsWithThePrisonerAndGuardDog()
        {
            yield return OpenDeveloperPanel();
            PressVisibleButton("DevLate");
            yield return null;
            PressVisibleButton("DevArcher");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(25, JourneyValue("CurrentFloor"));
            Assert.IsTrue(WaitingForRescue);
            Assert.IsNotNull(Find("ChainHound"));
            Assert.IsFalse((bool)Read(Find("AllyUnit"), "IsAlife"));
            Assert.IsFalse((bool)Call(Find("AchievementsManager"), "CheckReward", "PlayerArcher"));
            yield return Snapshot("dev-hound");
        }

        [UnityTest]
        public IEnumerator DeveloperCanVisitHallBeforeAnyBoss()
        {
            yield return OpenDeveloperPanel();
            PressVisibleButton("DevHub");
            yield return Until(() => GameObject.Find("Hub"), "direct hall visit");
            Assert.IsTrue((bool)JourneyValue("Unlocked"));
            Assert.AreEqual(1, JourneyValue("NextFloor"));
            Assert.AreEqual(0, Read(ExpeditionState(), "LastBoss"));
            Assert.IsFalse((bool)Call(Find("AchievementsManager"), "CheckAchievement", "Finall"));
        }

        [UnityTest]
        public IEnumerator DeveloperCanMeetRogerWithAnImportedBone()
        {
            yield return OpenDeveloperPanel();
            PressVisibleButton("DevLate");
            yield return null;
            PressVisibleButton("DevBone");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(51, JourneyValue("CurrentFloor"));
            Assert.IsTrue(WaitingForRescue);
            Assert.AreEqual(2, Read(Find("AllyUnit"), "Id"));
            Assert.IsTrue((bool)Read(ExpeditionState(), "Bone"));
            Assert.IsTrue((bool)Call(ProfileForParty(), "HasSpecial", "frost"));
        }

        [UnityTest]
        public IEnumerator DeveloperCanMeetHostileRogerBeforeRecruitment()
        {
            yield return OpenDeveloperPanel();
            PressVisibleButton("DevLate");
            yield return null;
            PressVisibleButton("DevRoger");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(51, JourneyValue("CurrentFloor"));
            Assert.IsFalse(WaitingForRescue);
            Assert.IsNotNull(Find("HostileRoger"));
        }

        [UnityTest]
        public IEnumerator DeveloperRareForcesRareEnemiesOnTheFirstFloorAfterTheBoss()
        {
            yield return OpenDeveloperPanel();
            PressVisibleButton("DevLate");
            yield return null;
            PressVisibleButton("DevRare");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(21, JourneyValue("CurrentFloor"));
            Assert.IsTrue(Enemies.Cast<Component>().Any(e => (bool)Read(e, "IsRare")));
            Assert.IsFalse(WaitingForRescue);
            yield return Snapshot("dev-rare");
        }
    }
}
#endif
