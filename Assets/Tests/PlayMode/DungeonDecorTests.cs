#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static void CheckArena(int floor)
        {
            string background = floor switch { 20 => "GateHall", 50 => "IceShip", 100 => "Hall", _ => "Dungeon" };
            var image = GameObject.Find("CanvasBG").GetComponentInChildren<UnityEngine.UI.Image>();
            Assert.AreEqual(background, image.sprite.texture.name);
            var details = Object.FindObjectsByType<SpriteRenderer>()
                .Where(view => view.sprite && view.sprite.texture.name == "BossDecor").ToArray();
            Assert.AreEqual(floor switch { 20 => 22, 50 => 16, _ => 0 }, details.Length);
            Assert.IsTrue(details.All(view => !view.GetComponent<Collider2D>()));
            Assert.AreEqual(floor == 50 ? 84 : 88, LandscapeCells().Count(cell => !(bool)Read(cell, "IsBlocked")));
            if (floor != 50) return;
            Assert.AreEqual(88, Read(Map, "Size"));
            int id = 0;
            foreach (var (x, y) in new[] { (2, 1), (3, 3), (7, 5), (8, 2) })
            {
                var cell = (Component)Call(Map, "GetCellWithXY", x, y);
                Assert.AreEqual(false, Read(cell, "Hollow"));
                Assert.AreEqual(false, Read(cell, "IsEnemyTerrain"));
                Assert.AreEqual(id + 1, Read(cell, "GlacierIndex"));
                var art = cell.transform.Find("Glacier").GetComponent<SpriteRenderer>();
                Assert.AreEqual("rock" + id, art.sprite.name);
                Assert.IsTrue(art.enabled);
                id++;
            }
        }

        private static void CheckDecorCaption()
        {
            Canvas.ForceUpdateCanvases();
            var caption = GameObject.Find("Decor/Caption").GetComponent("TextMeshProUGUI");
            Assert.AreEqual(1, Read(Read(caption, "textInfo"), "lineCount"));
            Assert.AreEqual(false, Read(caption, "isTextOverflowing"));
        }

        [UnityTest]
        public IEnumerator DecorSwitchIsSharedBetweenMenuAndPauseWithoutMovingTheHero()
        {
            const string preference = "DungeonDecor";
            int before = PlayerPrefs.GetInt(preference, -1);
            try
            {
                PlayerPrefs.DeleteKey(preference);
                SceneManager.LoadScene("Menu");
                yield return Loaded("Menu");
                Click("Canvas/Buttons/Settings");
                Click("Decor");
                Assert.AreEqual(0, PlayerPrefs.GetInt(preference));
                CheckDecorCaption();
                yield return Snapshot("decor-menu");
                Click("Canvas/Panel/BG/Close/Button");
                Click("Canvas/Buttons/Start");
                yield return Loaded("TutorScene");
                Call(Find("TutorManager"), "SkipTutor");
                yield return Loaded("SampleScene");
                yield return Ready();
                var cell = Cell(Hero);
                var details = Object.FindObjectsByType<SpriteRenderer>()
                    .Where(view => view.name == "Dungeon detail").ToList();
                Assert.That(details.Count, Is.InRange(1, 6));
                Assert.IsTrue(details.All(view => !view.enabled && !view.GetComponent<Collider2D>()));
                Click("Pause");
                Click("RunSettings");
                Click("Decor");
                Assert.AreEqual(1, PlayerPrefs.GetInt(preference));
                yield return null;
                CheckDecorCaption();
                Assert.IsTrue(details.Any(view => view.enabled));
                Click("SoundBack");
                yield return null;
                Click("PausePanel/Continue");
                yield return Ready();
                Assert.AreSame(cell, Cell(Hero));
                yield return Snapshot("decor-floor");
            }
            finally
            {
                if (before == -1)
                {
                    PlayerPrefs.DeleteKey(preference);
                }
                else
                {
                    PlayerPrefs.SetInt(preference, before);
                }
                PlayerPrefs.Save();
            }
        }
    }
}
#endif
