#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator VolumeInRunRestoresPreviousLevelWithoutSpendingATurn()
        {
            var volume = PlayerPrefs.GetFloat("SoundVolume", 1f);
            var prior = PlayerPrefs.GetInt("PreviousSoundPercent", -1);
            try
            {
                PlayerPrefs.SetFloat("SoundVolume", 1f);
                yield return OpenRouteBoard();
                var cell = Cell(Hero);
                Click("Pause");
                Click("RunSettings");
                yield return null;
                Click("Quieter");
                Click("Quieter");
                Assert.AreEqual(.8f, PlayerPrefs.GetFloat("SoundVolume"), .001f);
                yield return Snapshot("sound-run");
                Click("Volume/Sound");
                Assert.AreEqual(0, PlayerPrefs.GetFloat("SoundVolume"));
                Click("Volume/Sound");
                Assert.AreEqual(.8f, PlayerPrefs.GetFloat("SoundVolume"), .001f);
                Click("Louder");
                Click("SoundBack");
                yield return null;
                Assert.IsTrue(GameObject.Find("PausePanel"));
                Click("PausePanel/Continue");
                yield return Ready();
                Assert.AreSame(cell, Cell(Hero));
                Assert.AreEqual(.9f, PlayerPrefs.GetFloat("SoundVolume"), .001f);
            }
            finally
            {
                PlayerPrefs.SetFloat("SoundVolume", volume);
                if (prior < 0)
                {
                    PlayerPrefs.DeleteKey("PreviousSoundPercent");
                }
                else
                {
                    PlayerPrefs.SetInt("PreviousSoundPercent", prior);
                }
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator TaskDetailsShowPrizeCountAndArcherCountersRequireAnArcher()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "achievements.json"),
                "{\"Kill50Range\":21,\"Kill25Archers\":19}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            var manager = Find("AchievementsManager");
            var progress = (IDictionary)Read(manager, "progress");
            Assert.AreEqual(0, progress["Finall"], "A new profile cannot inherit a boss win");
            Assert.AreEqual(0, progress["HubGold"], "Opening the list is read-only");
            foreach (var id in new[] { "Kill25Archers", "Kill50Range", "SniperTalent", "ScoutBoss" })
            {
                Call(manager, "AddProgress", id, 1f);
                Assert.AreEqual(0f, progress[id], id);
            }
            Call(manager, "AddProgress", "Kill10Range", 1f);
            Assert.AreEqual(1f, progress["Kill10Range"]);
            Click("Canvas/Buttons/Arhives");
            yield return null;
            Click("Stage5/InspectTask");
            yield return new WaitForSecondsRealtime(.32f);
            Assert.IsTrue(GameObject.Find("Prize0/Mystery"));
            Assert.IsTrue(GameObject.Find("Prize1/Mystery"));
            Assert.IsTrue(GameObject.Find("Prize2/Mystery"));
            Assert.IsNull(GameObject.Find("Prize3"));
            var overlay = GameObject.Find("TaskDetails");
            var drag = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(GameObject.Find("DetailPanel"), drag, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(overlay, drag, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(overlay, drag, ExecuteEvents.pointerClickHandler);
            Assert.IsTrue(overlay.activeInHierarchy);
            yield return Snapshot("tasks-prizes");
            Click("TaskBack");
            yield return null;
            Assert.IsNull(GameObject.Find("TaskDetails"));
            Click("Image/Buttons/Warrior");
            yield return null;
            Click("BerserkerBoss/InspectTask");
            yield return new WaitForSecondsRealtime(.33f);
            yield return Snapshot("tasks-legend");
            Click("TaskBack");
            Click("Image/Close/Button");
            yield return null;
            Assert.IsFalse(GameObject.Find("Image/Scroll View"));
        }

        [UnityTest]
        public IEnumerator EnemyRanksAreDistinctAndUseUncompressedSheets()
        {
            yield return OpenRouteBoard();
            var select = GameType("SagaArt").GetMethod("Ranked", BindingFlags.Static | BindingFlags.NonPublic);
            var variants = new HashSet<Sprite>();
            foreach (string type in new[] { "warrior", "archer", "killer", "mag", "tank", "brute" })
            {
                for (int rank = 1; rank <= 3; rank++)
                {
                    var sprite = (Sprite)select.Invoke(null, new object[] { Enum.Parse(GameType("EnemyType"), type), rank });
                    Assert.IsTrue(variants.Add(sprite));
                    Assert.Greater(sprite.rect.height, 290);
                    Assert.IsTrue(sprite.texture.width >= 1254);
                }
            }
            Assert.IsTrue(variants.Contains(((Component)Enemies[0]).transform.Find("Saga").GetComponent<SpriteRenderer>().sprite));
        }
    }
}
#endif
