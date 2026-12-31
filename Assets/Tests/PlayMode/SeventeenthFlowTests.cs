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
        public IEnumerator TaskDetailsShowPrizeCountAndKeepInactiveArcherCountersUntouched()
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
            foreach (var id in new[] { "ArcherPlayerClass", "ArcherKnife", "Kill25Archers", "Kill50Range",
                "SniperAim", "SniperBoss", "SniperKills", "SniperShot", "SniperTalent",
                "ScoutArrow", "ScoutBoss", "ScoutKills", "ScoutShot", "ScoutTalent" })
            {
                var old = progress[id];
                Call(manager, "AddProgress", id, 100f);
                Assert.AreEqual(old, progress[id], id);
                Assert.IsFalse((bool)Call(manager, "CheckAccessAchievement", id));
                Assert.IsFalse((bool)Call(manager, "CheckAchievement", id));
            }
            Assert.AreEqual(19f, progress["Kill25Archers"]);
            Assert.AreEqual(21f, progress["Kill50Range"]);
            Assert.AreEqual(0, ExpeditionValue("Gold"));
            Assert.IsFalse((bool)Read(manager, "IsRevealing"));
            Call(manager, "AddProgress", "Kill10Range", 1f);
            Assert.AreEqual(1f, progress["Kill10Range"]);
            Click("Canvas/Buttons/Arhives");
            yield return null;
            Click("Stage5/InspectTask");
            yield return new WaitForSecondsRealtime(.32f);
            Assert.IsTrue(GameObject.Find("Prize0/Mystery"));
            Assert.IsTrue(GameObject.Find("Prize1/Mystery"));
            Assert.IsTrue(GameObject.Find("Prize2/Mystery"));
            Assert.IsTrue(GameObject.Find("Prize3/Known"));
            Assert.AreEqual("Квест", TreeText("Prize3/Rarity"));
            Assert.AreEqual("buttons_scroll", GameObject.Find("Prize3/Known").GetComponent<UnityEngine.UI.Image>().sprite.name);
            Assert.IsNull(GameObject.Find("Prize4"));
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
            StringAssert.Contains("Сложный", TreeText("DetailPanel/Header/Progress"));
            Assert.AreEqual("+100 золота", TreeText("Prize0/Rarity"));
            Assert.IsTrue(GameObject.Find("Prize0/Known"));
            yield return Snapshot("tasks-legend");
            Click("TaskBack");
            Click("Image/Close/Button");
            yield return null;
            Assert.IsFalse(GameObject.Find("Image/Scroll View"));
        }

        [UnityTest]
        public IEnumerator CombatLabelsStayBetweenSidebarAndTaskPanel()
        {
            yield return OpenRouteBoard();
            var left = SpawnWarrior(0, 4);
            var right = SpawnWarrior(10, 4);
            yield return null;
            float speed = Time.timeScale;
            try
            {
                // WebGLTemplates/Yandex locks the canvas to 16:9. The batch editor can use 4:3.
                Camera.main.aspect = 16f / 9f;
                Time.timeScale = 1;
                var floating = GameType("CombatFloat");
                var flags = BindingFlags.Static | BindingFlags.NonPublic;
                foreach (var actor in new[] { left, right })
                {
                    floating.GetMethod("Damage", flags).Invoke(null, new object[] { actor, 12 });
                    floating.GetMethod("Coin", flags).Invoke(null, new object[] { actor, 350 });
                }
                yield return new WaitForSeconds(.32f);
                Time.timeScale = 0;
                yield return Snapshot("outer-column-coins");
                foreach (var actor in new[] { left, right })
                {
                    var cell = ((Component)Cell(actor)).transform;
                    var coin = cell.Find("GoldEarned/Contrast").GetComponent<SpriteRenderer>().bounds;
                    var hit = cell.Find("HitNumber/Contrast").GetComponent<SpriteRenderer>().bounds;
                    Assert.Greater(coin.center.x, hit.center.x);
                    Assert.Greater(Camera.main.WorldToViewportPoint(hit.min).x, .18f);
                    Assert.Less(Camera.main.WorldToViewportPoint(coin.max).x, .81f);
                }
            }
            finally
            {
                Camera.main.ResetAspect();
                Time.timeScale = speed;
            }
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
