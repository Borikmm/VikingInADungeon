#if UNITY_EDITOR
using System;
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
        public IEnumerator ShieldlessGuardianUsesARegisteredArmForEveryOutfitAndGuide()
        {
            yield return LoadDamageHero(@"{""Stage4"":1,""FirstBlood"":1}", false);
            var area = OutfitSheet();
            var parts = GameType("GuardianShield").GetMethod("Parts",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var guardian = Enum.Parse(GameType("HeroPath"), "Guardian");
            for (int i = 0; i < 7; i++)
            {
                var (disc, body) = ((Sprite, Sprite))parts.Invoke(null, new object[] { i - 1 });
                var armed = (Sprite)GameType("HubArt").GetMethod("Hero").Invoke(null, new[] { guardian, false, i - 1 });
                Assert.AreSame(armed.texture, body.texture);
                Assert.AreSame(armed.texture, disc.texture);
                Assert.AreEqual(armed.rect, body.rect);
                Assert.AreEqual(armed.pivot, body.pivot);
                Assert.IsFalse(armed.uv.SequenceEqual(body.uv), body.name);
                if (i > 0) Assert.IsTrue(body.uv.Any(p => p.x < .33f), body.name + " sleeve");
                var at = new Vector2(i % 4 * 466 - 699, 252 - i / 4 * 508);
                var size = new Vector2(375 * body.rect.width / body.rect.height, 375);
                if (i > 0) ShowAxe(area, guardian, i - 1, body, at, size.y);
                SheetImage(area, body, at, size);
            }
            yield return Snapshot("guardian-outfits");
            UnityEngine.Object.Destroy(area.gameObject);
        }

        [UnityTest]
        public IEnumerator GuardianShieldsFallIndividuallyAndReturnOnPickup()
        {
            yield return LoadDamageHero(@"{""Stage4"":1,""FirstBlood"":1}", false);
            yield return ClearWave();
            Assert.IsNull(GameObject.Find("Armor"));
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            var guardian = Hero.transform.Find("Saga").GetComponent<SpriteRenderer>();
            var armed = guardian.sprite;

            var row = GameObject.Find("Armor").transform;
            var hint = (Graphic)row.Find("Label").GetComponent("TextMeshProUGUI");
            Image[] Charges() => row.GetComponentsInChildren<Image>().Where(i => i.name == "Charge").ToArray();
            bool Settled(int count) => Charges().Length == count && Charges().All(i => i.transform.localScale == Vector3.one);

            yield return Until(() => Settled(1), "initial single shield");
            Assert.IsTrue(hint.enabled);
            var initial = ((RectTransform)row).anchoredPosition;
            var size = ((RectTransform)row).sizeDelta;
            Assert.AreEqual("Щит", Read(hint, "text"));
            yield return Snapshot("shields-base");

            var build = Read(Hero, "Build");
            Call(build, "Upgrade", Enum.Parse(GameType("PathTalent"), "Support"));
            Call(build, "Descend", false, Enum.Parse(GameType("FloorBonus"), "None"));
            Call(build, "TryStoreRune", Enum.Parse(GameType("FloorObject"), "Shield"));
            Call(Hero, "RefreshStatus");
            yield return Until(() => Settled(2), "two shields after Bastion");
            Assert.AreEqual(initial, ((RectTransform)row).anchoredPosition);
            Assert.AreEqual(size, ((RectTransform)row).sizeDelta);
            Assert.AreSame(row.GetComponent<Image>(), row.GetComponentsInChildren<Graphic>().Single(g => g.raycastTarget));
            var panel = HoverSheet(row.gameObject, "ShieldHint");
            CheckForgeDescription(panel);
            Assert.AreEqual("Щит Стража", TalentLabel(panel, "Label"));
            StringAssert.Contains("2 из 2", TalentLabel(panel, "Status"));
            yield return Snapshot("shields-hint");
            Call(row.GetComponent("ShieldHint"), "OnPointerExit", (object)null);
            Assert.IsNull(GameObject.Find("ShieldHint"));
            var shields = Charges();
            Assert.Greater(shields[1].transform.position.x, shields[0].transform.position.x);
            Assert.IsTrue(row.parent.Find("Shield").gameObject.activeInHierarchy);
            yield return Snapshot("shields-two");

            float speed = Time.timeScale;
            Time.timeScale = .1f;
            yield return null;
            Damage(Hero, 1);
            yield return Until(() => shields[1].rectTransform.anchoredPosition.y < -2, "falling shield");
            Time.timeScale = 0;
            yield return Snapshot("shields-hit");
            Time.timeScale = speed;
            yield return Until(() => Settled(1), "right shield gone");
            Assert.AreSame(shields[0], Charges().Single());
            Assert.IsFalse(Find("GuardianShield"));
            Assert.IsTrue(hint.enabled);
            yield return Snapshot("shields-one");

            Damage(Hero, 1);
            var landing = LandscapeCells().Single(c => Read(c, "DroppedShield") != null);
            var dropped = Find("GuardianShield").GetComponentInChildren<SpriteRenderer>();
            yield return Until(() => Settled(0) && dropped.sortingOrder == 8, "pickup on the board");
            Assert.IsTrue(hint.enabled);
            Assert.AreEqual("Щит", Read(hint, "text"));
            var scale = dropped.transform.localScale;
            yield return Until(() => dropped.transform.localScale != scale, "shield pulse");
            var tint = hint.canvasRenderer.GetColor() * hint.color;
            Assert.Greater(tint.a, .95f, "The shield label must be opaque after the last block");
            Assert.Greater(tint.grayscale, .8f, "Keep the shield label bright on the dark panel");
            Assert.AreEqual(1, Read(build, "ShieldRunes"));
            Assert.AreNotSame(armed, guardian.sprite);
            Assert.AreSame(armed.texture, guardian.sprite.texture);
            Assert.IsTrue(guardian.sprite.uv.Any(p => p.x < .33f));
            CheckStarterGrip("Guardian");
            yield return Snapshot("shields-empty");
            panel = HoverSheet(row.gameObject, "ShieldHint");
            Assert.IsNotNull(panel.Find("status_spent"));
            StringAssert.Contains("0 из 2", TalentLabel(panel, "Status"));
            yield return Snapshot("shields-empty-hint");
            Call(row.GetComponent("ShieldHint"), "OnPointerExit", (object)null);
            GameType("BattleHint").GetMethod("ShowGroundShield",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                .Invoke(null, new[] { Read(landing, "DroppedShield") });
            panel = GameObject.Find("GroundShieldHint").transform;
            CheckWorldHint((RectTransform)panel, (Component)Read(landing, "DroppedShield"));
            CheckForgeDescription(panel);
            Assert.AreEqual("Щит Стража", TalentLabel(panel, "Label"));
            StringAssert.Contains("щит", TalentLabel(panel, "Details"));
            yield return Snapshot("shields-ground-hint");

            for (int step = 0; step < 2 && !ReferenceEquals(Cell(Hero), landing); step++)
            {
                Tap(Cell(Hero));
                Tap(Call(Presenter, "NextStepToward", Cell(Hero), landing));
                yield return Ready();
            }
            Assert.AreSame(landing, Cell(Hero));
            yield return Until(() => Settled(2), "both shields restored");
            Assert.IsTrue(hint.enabled);
            Assert.AreEqual(2, Read(build, "ArmorPoints"));
            Assert.AreSame(armed, guardian.sprite);
            CheckStarterGrip("Guardian");
            Assert.IsNull(GameObject.Find("GroundShieldHint"));
            yield return Snapshot("shields-recovered");
        }
    }
}
#endif
