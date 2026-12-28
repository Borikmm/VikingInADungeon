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
            var sheet = new GameObject("Outfits", typeof(RectTransform), typeof(Image));
            var area = (RectTransform)sheet.transform;
            area.SetParent(GameObject.Find("Canvas").transform, false);
            area.sizeDelta = new Vector2(1920, 1080);
            sheet.GetComponent<Image>().color = new Color32(179, 194, 191, 255);
            var parts = GameType("GuardianShield").GetMethod("Parts",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            for (int i = 0; i < 7; i++)
            {
                var (_, body, hand) = ((Sprite, Sprite, Sprite))parts.Invoke(null, new object[] { i - 1 });
                Assert.AreEqual("Gauntlets" + i, hand.name);
                Assert.AreEqual(body.pivot / body.rect.size, hand.pivot / hand.rect.size);
                foreach (var sprite in new[] { body, hand })
                {
                    var image = new GameObject(sprite.name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    image.transform.SetParent(area, false);
                    image.sprite = sprite;
                    image.useSpriteMesh = sprite == body;
                    image.rectTransform.sizeDelta = new Vector2(438 * body.rect.width / body.rect.height, 438);
                    image.rectTransform.anchoredPosition = new Vector2(i % 4 * 466 - 699, 252 - i / 4 * 508);
                }
            }
            yield return Snapshot("guardian-outfits");
            UnityEngine.Object.Destroy(sheet);
        }

        [UnityTest]
        public IEnumerator GuardianShieldsFallIndividuallyAndReturnOnPickup()
        {
            yield return LoadDamageHero(@"{""Stage4"":1,""FirstBlood"":1}", false);
            yield return ClearWave();
            Assert.IsNull(GameObject.Find("Armor"));
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));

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
            var arm = GameObject.Find("Bracer").GetComponent<SpriteRenderer>();
            var guardian = arm.transform.parent.GetComponent<SpriteRenderer>();
            Assert.AreEqual("Gauntlets", arm.sprite.texture.name);
            Assert.AreEqual(guardian.bounds.center, arm.bounds.center);
            Assert.Greater(arm.sortingOrder, guardian.sortingOrder);
            Assert.Less((arm.bounds.size - guardian.bounds.size).sqrMagnitude, .001f);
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
            Assert.IsNull(GameObject.Find("GroundShieldHint"));
            yield return Snapshot("shields-recovered");
        }
    }
}
#endif
