#if UNITY_EDITOR
using System.Collections;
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
            PressVisibleButton("ArcherLock");
            Assert.IsNull(GameObject.Find("VikingHint"));
            Assert.IsTrue(GameObject.Find("ArcherHint"));
            PressVisibleButton("VikingPortrait");
            Assert.IsNull(GameObject.Find("ArcherHint"));
            PressVisibleButton("VikingPortrait");
            Assert.IsNull(GameObject.Find("VikingHint"));
            Assert.AreEqual("Menu", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator ArcherSealTracksRescueProfileAndReset()
        {
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Assert.IsTrue(GameObject.Find("ArcherSeal"));
            Assert.IsNull(GameObject.Find("ArcherHint"));
            yield return Snapshot("archer-locked");
            PressVisibleButton("ArcherLock");
            yield return null;
            CheckForgeDescription(GameObject.Find("ArcherHint").transform);
            Assert.AreEqual("Лучник", TreeText("ArcherHint/Label"));
            string hint = StripMarkup(TreeText("ArcherHint/Details"));
            StringAssert.Contains("-го этажа", hint);
            StringAssert.DoesNotContain("{0}", hint);
            yield return Snapshot("archer-hint");
            PressVisibleButton("ArcherLock");
            Assert.IsNull(GameObject.Find("ArcherHint"));
            Assert.IsFalse((bool)Call(Find("AchievementsManager"), "CheckReward", "PlayerArcher"));

            yield return OpenDeveloperPanel();
            PressVisibleButton("DevLate");
            yield return null;
            PressVisibleButton("DevRecruit");
            yield return null;
            Assert.IsTrue((bool)Call(Find("AchievementsManager"), "CheckReward", "PlayerArcher"));
            Assert.IsNull(GameObject.Find("ArcherSeal"));

            PressVisibleButton("DeveloperToggle");
            yield return null;
            Assert.IsTrue(GameObject.Find("ArcherLock"));
            PressVisibleButton("DeveloperToggle");
            yield return null;
            Assert.IsNull(GameObject.Find("ArcherSeal"));
            PressVisibleButton("DeveloperClose");
            yield return null;
            PressVisibleButton("Canvas/Panel/BG/Close/Button");
            yield return Snapshot("archer-open");
            Call(Find("MenuManager"), "ResetProgress");
            yield return null;
            Assert.IsTrue(CanPress("ArcherLock"));
            Assert.IsNull(GameObject.Find("ArcherHint"));
        }
    }
}
#endif
