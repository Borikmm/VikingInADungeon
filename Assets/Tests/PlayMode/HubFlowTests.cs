#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static object ExpeditionValue(string key) =>
            GameType("Expedition").GetProperty(key).GetValue(null);

        [UnityTest]
        public IEnumerator HubShowsUnaffordablePriceWithinTheFrame()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""guide.ShopLesson"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Click("Canvas/Buttons/OpenHub");
            foreach (var shop in new[] { "Axe", "Potions", "Skin", "Slot" })
            {
                Click("Shop-" + shop);
                yield return Snapshot("hub-price-" + shop);
                var card = GameObject.Find("Details").GetComponent<RectTransform>();
                var hint = (RectTransform)card.Find("Hint");
                var buy = card.GetComponentsInChildren<Button>().Single(b => b.name.StartsWith("Buy-"));
                Assert.IsFalse(buy.interactable);
                var button = (RectTransform)buy.transform;
                Assert.Greater(hint.anchoredPosition.y + hint.rect.yMin, -card.rect.height * .89f);
                Assert.Less(hint.anchoredPosition.y + hint.rect.yMax, button.anchoredPosition.y + button.rect.yMin);
                Click("ShopBack");
            }
        }

        [UnityTest]
        public IEnumerator HubKeepsInsuredGearThroughCombatAndProfileReload()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"),
                @"{""newGame"":false,""guide.SkipBasics"":true,""guide.ShopLesson"":true}");
            File.WriteAllText(Path.Combine(_profile, "achievements.json"),
                @"{""FirstBlood"":1,""Stage4"":1,""Stage5"":1,""Stage10"":1}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 650 });
            Click("Canvas/Buttons/OpenHub");
            Click("Shop-Skin");
            Click("Item-skin2");
            Click("Buy-skin2");
            Click("ShopBack");
            Click("Shop-Axe");
            Click("Item-axe2");
            Click("Buy-axe2");
            Click("ShopBack");
            Click("Shop-Potions");
            Click("Item-insurance");
            Click("Buy-insurance");
            Click("ShopBack");
            yield return Snapshot("hub-prepared");
            int remaining = (int)ExpeditionValue("Gold");
            Click("HubBack");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Assert.AreEqual(remaining, ExpeditionValue("Gold"));
            var loaded = System.Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            var pack = Read(loaded, "Pack");
            Assert.AreEqual("axe2", Read(pack, "Axe"));
            Assert.AreEqual("skin2", Read(pack, "Skin"));
            CollectionAssert.Contains((IList)Read(pack, "Bag"), "insurance");
            UnityEngine.Random.InitState(1066);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            bool full = System.Environment.GetEnvironmentVariable("VIKING_FULL_PLAYTEST") == "1";
            yield return Ready();
            Assert.AreEqual(10, Read(Hero, "XP"));
            if (full)
            {
                yield return PlayCampaign("Guardian", 20, 1066);
            }
            else
            {
                Damage(Hero, 200);
            }
            yield return Until(() => CanPress("VisitHub"), "insured end screen");
            yield return new WaitForSeconds(.4f);
            yield return Snapshot("hub-insured");
            Click("VisitHub");
            yield return Loaded("Menu");
            yield return Until(() => CanPress("HubBack"), "insured loadout");
            Assert.NotNull(ExpeditionValue("Skin"));
            Assert.NotNull(ExpeditionValue("Axe"));
            Assert.GreaterOrEqual((int)ExpeditionValue("Gold"), remaining);
        }

        [UnityTest]
        public IEnumerator ArcherCarriesThePurchasedBowThroughPathSelection()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"),
                @"{""newGame"":false,""guide.SkipBasics"":true,""guide.ShopLesson"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            var profile = GameType("BootStrap").GetField("GameInfoManager").GetValue(null);
            var field = profile.GetType().GetField("PlayerClassNow");
            field.SetValue(profile, System.Enum.Parse(field.FieldType, "archer"));
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 1000 });
            Click("Canvas/Buttons/OpenHub");
            Click("Shop-Axe");
            Click("Buy-axe1");
            Click("ShopBack");
            Assert.AreEqual("Bows1", GameObject.Find("Traveler/Bow").GetComponent<Image>().sprite.name);
            yield return Snapshot("hub-ice-bow");
            Click("Shop-Skin");
            Click("Item-skin2");
            Click("Buy-skin2");
            Click("ShopBack");
            Click("Shop-Axe");
            Click("Item-axe2");
            Click("Buy-axe2");
            Click("ShopBack");
            Assert.AreEqual("Bows2", GameObject.Find("Traveler/Bow").GetComponent<Image>().sprite.name);
            yield return Snapshot("hub-thunder-bow");
            Click("HubDepart");
            yield return Loaded("SampleScene");
            yield return Ready();
            var actor = Hero.transform.Find("Saga");
            var bow = actor.Find("Bow").GetComponent<SpriteRenderer>();
            Assert.AreEqual("Bows2", bow.sprite.name);
            Assert.AreEqual("Jarls4", actor.GetComponent<SpriteRenderer>().sprite.name);
            Call(Hero, "ChoosePath", System.Enum.Parse(GameType("HeroPath"), "Scout"));
            Assert.AreEqual("Jarls5", actor.GetComponent<SpriteRenderer>().sprite.name);
            Assert.AreSame(bow, actor.Find("Bow").GetComponent<SpriteRenderer>());
            yield return Snapshot("hub-scout-bow");
        }

        [UnityTest]
        public IEnumerator HubShoppingBombAndReturnAfterDefeat()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""newGame"":false,""guide.SkipBasics"":true}");
            File.WriteAllText(Path.Combine(_profile, "achievements.json"), @"{""FirstBlood"":1}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 1000 });
            Click("Canvas/Buttons/OpenHub");
            yield return Until(() => CanPress("LessonOK"), "Market lesson");
            Click("LessonOK");
            yield return Until(() => !GameObject.Find("HubLessons"), "First visit lesson closed");
            Assert.IsNull(GameObject.Find("Canvas/Buttons/Start"), "Menu must not overlap the map");
            var traveler = GameObject.Find("Traveler").GetComponent<RectTransform>();
            var destination = GameObject.Find("Tile-5-3").GetComponent<RectTransform>();
            Click(destination.name);
            yield return Until(() => Vector2.Distance(traveler.anchoredPosition, destination.anchoredPosition) < .1f,
                "Traveler reaches the selected hex");
            yield return Snapshot("hub-market");
            Click("Shop-Skin");
            Click("Item-skin2");
            Click("PreviewPath");
            var example = GameObject.Find("Details/Icon").GetComponent<Image>();
            Assert.AreEqual("Jarls2", example.sprite.name, "Guardian preview");
            yield return Snapshot("hub-guardian");
            Click("Buy-skin2");
            Assert.AreEqual("skin2", Read(ExpeditionValue("Skin"), "Id"));
            Click("Equip-skin2");
            Assert.IsNull(ExpeditionValue("Skin"), "The purchased skin can be stored");
            Click("Equip-skin2");
            Click("ShopBack");
            Assert.AreEqual("Jarls0", GameObject.Find("Traveler/Hero").GetComponent<Image>().sprite.name);
            Click("Shop-Axe");
            Click("Item-axe2");
            Click("Buy-axe2");
            Click("Shop-Slot");
            Click("Buy-slot");
            Assert.IsNotNull(GameObject.Find("Empty-1"));
            Click("ShopBack");
            Click("Shop-Potions");
            Click("Item-bomb");
            Click("Buy-bomb");
            Click("Unpack-0");
            Assert.IsNotNull(GameObject.Find("Empty-0"));
            Click("Equip-bomb");
            Assert.IsNotNull(GameObject.Find("Unpack-0"));
            yield return Snapshot("hub-bomb");
            int remaining = (int)ExpeditionValue("Gold");
            Assert.Less(remaining, 1000);
            Click("ShopBack");
            Click("HubDepart");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual("Jarls0", Hero.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite.name);
            Assert.AreEqual(8, Read(Hero, "XP"), "Jarl armor adds three hearts");
            Assert.AreEqual(2, Read(Read(Hero, "Build"), "WeaponPower"));
            Assert.IsNotNull(GameObject.Find("Supply1"), "A second slot is available in combat");
            Click("Supply0");
            yield return Until(() => CanPress("CancelBomb"), "Bomb aiming");
            yield return Snapshot("hub-aim");
            Click("CancelBomb");
            yield return Until(() => !GameObject.Find("BombAim"), "Aim cancelled");
            Assert.AreEqual(1, ((IList)ExpeditionValue("Bag")).Count, "Cancel keeps the bomb");
            Click("Supply0");
            int enemies = Enemies.Count;
            Click("Target-" + Read(Cell(Enemies[0]), "Number"));
            yield return Until(() => Enemies.Count < enemies && !GameObject.Find("BombAim"), "Bomb kills a skeleton");
            Assert.AreEqual(0, ((IList)ExpeditionValue("Bag")).Count);
            int afterKill = (int)ExpeditionValue("Gold");
            Assert.Greater(afterKill, remaining);

            Call(Hero, "ChoosePath", System.Enum.Parse(GameType("HeroPath"), "Guardian"));
            var guard = Hero.transform.Find("Saga").GetComponent<SpriteRenderer>();
            var armed = guard.sprite;
            Assert.AreEqual("Jarls2", armed.name, "The purchased armor follows the class");
            Damage(Hero, 1);
            Assert.AreNotSame(armed, guard.sprite, "The guard loses the shield");
            Assert.AreSame(armed.texture, guard.sprite.texture, "The guard keeps the purchased armor");
            var dropped = Find("GuardianShield").GetComponentInChildren<SpriteRenderer>();
            Assert.AreSame(armed.texture, dropped.sprite.texture, "Dropped shield matches the Jarl");
            yield return Until(() => dropped.sortingOrder == 8, "Shield landed");
            yield return Snapshot("hub-jarl-shield");
            Damage(Hero, 200);
            yield return Until(() => CanPress("VisitHub"), "Return button on the defeat screen");
            Click("VisitHub");
            yield return Loaded("Menu");
            yield return Until(() => CanPress("HubBack"), "Defeat returns to the market");
            Assert.IsNull(GameObject.Find("HubLessons"), "Shop lesson only appears automatically once");
            Assert.AreEqual(afterKill, ExpeditionValue("Gold"), "Collected gold survives defeat");
            Assert.IsNull(ExpeditionValue("Skin"));
            Assert.IsNull(ExpeditionValue("Axe"));
            Assert.IsNotNull(GameObject.Find("Empty-1"), "Extra slot survives defeat");
            Assert.AreEqual("Trainees0", GameObject.Find("Traveler/Hero").GetComponent<Image>().sprite.name);
            Click("HubBack");
            Assert.IsTrue(CanPress("Canvas/Buttons/OpenHub"));
        }
    }
}
#endif
