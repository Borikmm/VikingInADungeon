#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator SavedRunPortraitKeepsFullHdDetailAcrossOutfitsAndPaths()
        {
            yield return LoadAtHall(51);
            var record = ExpeditionState();
            record.GetType().GetField("HighestBoss").SetValue(record, 50);
            Click("Canvas/Buttons/Start");
            yield return null;
            Assert.IsTrue(CanPress("ResumeRun"));
            var image = GameObject.Find("SavedRun/Hero").GetComponent<Image>();
            yield return Snapshot("resume-720");
            yield return Snapshot("resume-1080", 1920, 1080);

            var size = image.rectTransform.rect.size;
            Assert.AreEqual(new Vector2(318, 318), size);
            Assert.AreEqual("Saga/Detail UI", image.material.shader.name);
            var portrait = GameType("HubArt").GetMethod("Portrait");
            string[] paths = { "None", "Berserker", "Guardian", "Thrower", "Sniper", "Scout" };
            for (int tier = 0; tier <= 5; tier++)
            {
                for (int i = 0; i < paths.Length; i++)
                {
                    var path = System.Enum.Parse(GameType("HeroPath"), paths[i]);
                    var sprite = (Sprite)portrait.Invoke(null, new[] { path, i >= 4, tier });
                    var rect = sprite.rect;
                    Assert.GreaterOrEqual(rect.width, size.x, sprite.name);
                    Assert.GreaterOrEqual(rect.height, size.y, sprite.name);
                    Assert.LessOrEqual(rect.xMax, sprite.texture.width, sprite.name);
                    Assert.LessOrEqual(rect.yMax, sprite.texture.height, sprite.name);
                    Assert.Greater(sprite.texture.mipmapCount, 1, sprite.name);
                }
            }
        }

        [UnityTest]
        public IEnumerator StarterAxesFollowTheHandWhenChoosingAPath()
        {
            foreach (string path in new[] { "Berserker", "Guardian", "Thrower" })
            {
                yield return LoadDamageHero("{}", false);
                CheckStarterGrip("None");
                Call(Hero, "ChoosePath", System.Enum.Parse(GameType("HeroPath"), path));
                yield return null;
                CheckStarterGrip(path);
                yield return Snapshot("grip-" + path);
            }
        }

        private static void CheckStarterGrip(string path)
        {
            var body = Hero.transform.Find("Saga").GetComponent<SpriteRenderer>();
            var axe = Hero.GetComponentsInChildren<SpriteRenderer>()
                .Single(view => view.enabled && view.sprite && view.sprite.name == "Arsenal0");
            Assert.Less(axe.sortingOrder, body.sortingOrder, "Fingers in front of handle");
            var grip = axe.transform.TransformPoint(Vector3.down * (.21f * axe.sprite.bounds.size.y));
            // Fist centres in original top-left pixels relative to the body frame.
            Vector2 point = path switch
            {
                "Berserker" => new Vector2(339, 272) / new Vector2(387, 503),
                "Guardian" => new Vector2(393, 253) / new Vector2(440, 478),
                "Thrower" => new Vector2(379, 222) / new Vector2(424, 457),
                _ => new Vector2(348, 238) / new Vector2(397, 468)
            };
            var fist = body.transform.TransformPoint((point - Vector2.one * .5f) * new Vector2(1, -1)
                * (Vector2)body.sprite.bounds.size);
            Assert.Less(Vector2.Distance(grip, fist), .012f, path);
        }

        private static RectTransform OutfitSheet()
        {
            var sheet = new GameObject("Outfits", typeof(RectTransform), typeof(Image));
            var area = (RectTransform)sheet.transform;
            area.SetParent(GameObject.Find("Canvas").transform, false);
            area.sizeDelta = new Vector2(1920, 1080);
            sheet.GetComponent<Image>().color = new Color32(179, 194, 191, 255);
            return area;
        }

        private static RectTransform SheetImage(RectTransform parent, Sprite sprite, Vector2 at, Vector2 size)
        {
            var image = new GameObject(sprite.name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.useSpriteMesh = true;
            image.rectTransform.sizeDelta = size;
            image.rectTransform.anchoredPosition = at;
            return image.rectTransform;
        }

        private static void ShowAxe(RectTransform area, object path, int tier, Sprite body, Vector2 at, float height)
        {
            var art = GameType("HubArt");
            var axe = (Sprite)art.GetMethod("Weapon").Invoke(null, new object[] { tier, false });
            float foot = (float)art.GetMethod("FootX").Invoke(null, new[] { path, false, tier });
            var offset = (Vector3)art.GetMethod("AxeOffset").Invoke(null, new[] { path, tier });
            var shift = new Vector2((.5f - foot) * body.rect.width / body.rect.height, .22f / 1.2f);
            Vector2 delta = ((Vector2)offset / 1.2f - shift) * height;
            var view = SheetImage(area, axe, at + delta, new Vector2(.53f, .69f) * (height / 1.2f));
            view.localRotation = (Quaternion)art.GetField("HeldAngle",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
            var grip = delta + (Vector2)(view.localRotation * Vector3.down) * (.21f * view.sizeDelta.y);
            Assert.That(grip.x / height, Is.InRange(.26f, .46f), body.name);
            Assert.That(grip.y / height, Is.InRange(-.08f, .08f), body.name);
        }

        [UnityTest]
        public IEnumerator EveryVikingOutfitHoldsTheAxeInsideThePalm()
        {
            yield return LoadDamageHero("{}", false);
            string[] paths = { "None", "Berserker", "Guardian", "Thrower" };
            for (int page = 0; page < 3; page++)
            {
                var area = OutfitSheet();
                for (int i = 0; i < 8; i++)
                {
                    int tier = page * 2 + i / 4;
                    var path = System.Enum.Parse(GameType("HeroPath"), paths[i % 4]);
                    var body = (Sprite)GameType("HubArt").GetMethod("Hero").Invoke(null, new[] { path, false, tier });
                    var at = new Vector2(i % 4 * 466 - 725, 252 - i / 4 * 508);
                    ShowAxe(area, path, tier, body, at, 375);
                    SheetImage(area, body, at, new Vector2(375 * body.rect.width / body.rect.height, 375));
                }
                yield return Snapshot("grip-outfits-" + page);
                Object.Destroy(area.gameObject);
            }
        }

        private static float DetailBias(Material material, Sprite sprite)
        {
            float sampler = SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3
                ? 0 : sprite.texture.mipMapBias;
            return sampler + material.GetFloat("_DetailBias");
        }

        [UnityTest]
        public IEnumerator BattleAppliesIndependentDetailToActorsItemsButtonsAndTiles()
        {
            yield return LoadDamageHero("{}", false);
            var stones = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(view => view.name == "Stone" && view.sprite && view.sprite.name == "Objects0").ToArray();
            Assert.Greater(stones.Length, 1);
            var floor = stones[0].sharedMaterial;
            Assert.IsTrue(stones.All(view => view.sharedMaterial == floor));
            var hero = Hero.GetComponentsInChildren<SpriteRenderer>()
                .First(view => view.enabled && view.name == "Saga");
            var weapon = GameObject.Find("HeldWeapon").GetComponent<Image>();
            var step = GameObject.Find("Step").GetComponent<Image>();
            var portrait = GameObject.Find("Health/Hero").GetComponent<Image>();
            var enemy = ((Component)Enemies[0]).transform.Find("Saga").GetComponent<SpriteRenderer>();
            Assert.AreEqual("Saga/Detail Sprite", floor.shader.name);
            Assert.AreEqual("Saga/Detail Sprite", hero.sharedMaterial.shader.name);
            Assert.AreEqual("Saga/Detail Sprite", enemy.sharedMaterial.shader.name);
            Assert.AreEqual(-1.15f, DetailBias(hero.sharedMaterial, hero.sprite), .001f);
            Assert.AreEqual(-1.15f, DetailBias(enemy.sharedMaterial, enemy.sprite), .001f);
            Assert.AreEqual(-.65f, DetailBias(portrait.material, portrait.sprite), .001f);
            Assert.AreEqual("Saga/Detail UI", weapon.material.shader.name);
            Assert.AreEqual("Saga/Detail UI", step.material.shader.name);
            Assert.AreEqual("Saga/Detail UI", portrait.material.shader.name);
            Assert.AreNotSame(step.material, weapon.material);
            Assert.AreNotSame(hero.sharedMaterial, floor);
            Assert.AreNotSame(portrait.material, weapon.material);

            Click("Help");
            yield return null;
            var guide = GameObject.Find("Index").GetComponent<Image>();
            Assert.AreEqual(new Vector2(1594, 979), guide.sprite.rect.size);
            Assert.AreEqual(guide.rectTransform.sizeDelta, guide.sprite.rect.size);
        }
    }
}
#endif
