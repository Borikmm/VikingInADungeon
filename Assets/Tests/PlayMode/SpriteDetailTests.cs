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
        public IEnumerator StarterAxesFollowTheHandWhenChoosingAPath()
        {
            foreach (string path in new[] { "Berserker", "Thrower" })
            {
                yield return LoadDamageHero("{}", false);
                var axe = Hero.GetComponentsInChildren<SpriteRenderer>()
                    .Single(view => view.enabled && view.sprite && view.sprite.name == "Arsenal0");
                Assert.Less(Vector2.Distance(axe.transform.position - Hero.transform.position,
                    new Vector2(.435f, .35f)), .015f);
                Call(Hero, "ChoosePath", System.Enum.Parse(GameType("HeroPath"), path));
                yield return null;
                var hand = path == "Berserker" ? new Vector2(.39f, .32f) : new Vector2(.46f, .37f);
                Assert.Less(Vector2.Distance(axe.transform.position - Hero.transform.position, hand), .015f, path);
                yield return Snapshot("grip-" + path);
            }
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
            Assert.AreEqual("Saga/Detail Sprite", floor.shader.name);
            Assert.AreEqual("Saga/Detail Sprite", hero.sharedMaterial.shader.name);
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
