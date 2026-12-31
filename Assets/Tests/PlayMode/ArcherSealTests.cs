#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator VikingPortraitTogglesDescriptionWithoutStartingRun()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            PressVisibleButton("VikingPortrait");
            yield return null;
            CheckForgeDescription(GameObject.Find("VikingHint").transform);
            Assert.AreEqual("Викинг", TreeText("VikingHint/Label"));
            StringAssert.Contains("скучных подземелий", TreeText("VikingHint/Details"));
            yield return Snapshot("viking-hint");
            PressVisibleButton("VikingPortrait");
            Assert.IsNull(GameObject.Find("VikingHint"));
            Assert.IsNotNull(GameObject.Find("ArcherLock"));
            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator ArcherLockTogglesDescriptionWithoutUnlockingHero()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            var seal = GameObject.Find("ArcherSeal");
            Assert.IsFalse(seal.GetComponent<UnityEngine.UI.Graphic>().raycastTarget);
            Assert.IsNotNull(seal.transform.Find("ArcherLock/Icon/Shackle"));
            Assert.IsNotNull(seal.transform.Find("ArcherLock/Icon/Gold"));
            PressVisibleButton("VikingPortrait");
            PressVisibleButton("ArcherLock");
            yield return null;
            Assert.IsNull(GameObject.Find("VikingHint"));
            CheckForgeDescription(GameObject.Find("ArcherHint").transform);
            Assert.AreEqual("Лучник", TreeText("ArcherHint/Label"));
            Assert.AreEqual("говорят, лучники тоже заходят в это подземелье, чтобы покорить его...",
                TreeText("ArcherHint/Details"));
            yield return Snapshot("archer-hint");
            PressVisibleButton("ArcherLock");
            Assert.IsNull(GameObject.Find("ArcherHint"));
            PressVisibleButton("ArcherLock");
            Call(Find("MenuManager"), "BindProfile");
            Assert.IsNull(GameObject.Find("ArcherHint"));
            Assert.AreSame(seal, GameObject.Find("ArcherSeal"));
            Assert.IsFalse((bool)Call(Find("AchievementsManager"), "CheckReward", "PlayerArcher"));
            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator OldUnlockRescueAndResetKeepTheArcherLocked()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""newGame"":false,""guide.SkipBasics"":true}");
            File.WriteAllText(Path.Combine(_profile, "rewards.json"), @"{""PlayerArcher"":true}");
            File.WriteAllText(Path.Combine(_profile, "achievements.json"), @"{""ArcherPlayerClass"":1,""ArcherKnife"":5}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            var manager = Find("AchievementsManager");
            var menu = Find("MenuManager");
            void CheckLocked()
            {
                Assert.IsNotNull(GameObject.Find("ArcherSeal"));
                Assert.IsNull(GameObject.Find("ArcherHint"));
                Assert.IsNotNull(GameObject.Find("ArcherLock"));
                Assert.IsFalse((bool)Call(manager, "CheckReward", "PlayerArcher"));
                Assert.IsFalse((bool)Call(manager, "CheckAchievement", "ArcherKnife"));
                Assert.IsFalse((bool)Call(Read(menu, "_classManager"), "MoreOneClass"));
                Call(menu, "ChangeClassNow", "Archer");
                Assert.IsNull(GameObject.Find("LoadingScreen"));
            }
            CheckLocked();
            Rescue(1);
            Call(manager, "BindProfile");
            Call(menu, "BindProfile");
            CheckLocked();
            Assert.AreEqual(1, ((int[])Read(ExpeditionState(), "Levels"))[1]);
            yield return Snapshot("archer-portrait");
            Call(menu, "ResetProgress");
            CheckLocked();
            var profile = GameType("BootStrap").GetField("GameInfoManager").GetValue(null);
            var field = profile.GetType().GetField("PlayerClassNow");
            field.SetValue(profile, System.Enum.Parse(field.FieldType, "archer"));
            Click("Canvas/Buttons/Start");
            yield return Loaded("TutorScene");
            Assert.AreEqual("PlayerViking", Hero.GetType().Name);
        }
    }
}
#endif
