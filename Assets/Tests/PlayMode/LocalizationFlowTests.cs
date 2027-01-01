#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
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
        [UnityTest]
        public IEnumerator EnglishLanguageButtonReloadsMenuAndQuestsInBothDirections()
        {
            const string preference = "Viking.Language";
            const string button = "Canvas/Buttons/Language";
            var book = GameType("DataBook");
            var language = book.GetProperty("Language");
            var originalLanguage = (string)language.GetValue(null);
            bool hadPreference = PlayerPrefs.HasKey(preference);
            string originalPreference = PlayerPrefs.GetString(preference);

            try
            {
                PlayerPrefs.SetString(preference, "ru");
                book.GetMethod("Reload").Invoke(null, null);
                SceneManager.LoadScene("Menu");
                yield return Loaded("Menu");
                Assert.AreEqual("English", TreeText(button + "/Caption"));

                foreach (string target in new[] { "en", "ru" })
                {
                    bool english = target == "en";
                    var oldButton = GameObject.Find(button);
                    PressVisibleButton(button);
                    // Both scenes are named Menu. Wait for the old UI to be destroyed.
                    yield return Until(() => !oldButton && SceneManager.GetActiveScene().name == "Menu" &&
                        CanPress(button) && CanPress("Canvas/Buttons/Arhives"), "menu rebuilt in " + target);
                    Assert.AreEqual(target, language.GetValue(null));
                    Assert.AreEqual(target, PlayerPrefs.GetString(preference));
                    Assert.AreEqual(english ? "Русский" : "English", TreeText(button + "/Caption"));
                    Assert.AreEqual(english ? "Play" : "Играть", TreeText("Canvas/Buttons/Start/Text (TMP)"));

                    PressVisibleButton("Canvas/Buttons/Arhives");
                    yield return Until(() => GameObject.Find("Training/Text (TMP)"), "quest list in " + target);
                    Assert.AreEqual(english ? "Quests" : "Квесты", TreeText("Image/Title"));
                    Assert.AreEqual(english ? "Complete the tutorial" : "Заверши обучение",
                        TreeText("Training/Text (TMP)"));
                    Click("Image/Close/Button");
                    yield return Until(() => CanPress(button), "back to the menu");
                }
            }
            finally
            {
                if (hadPreference)
                {
                    PlayerPrefs.SetString(preference, originalPreference);
                }
                else
                {
                    PlayerPrefs.DeleteKey(preference);
                }
                PlayerPrefs.Save();
                book.GetMethod("SetLanguage").Invoke(null, new object[] { originalLanguage });
            }
        }

        [UnityTest]
        public IEnumerator EnglishMenuQuestsCodexAndTutorialShowTranslatedText()
        {
            var book = GameType("DataBook");
            var setLanguage = book.GetMethod("SetLanguage", new[] { typeof(string) });
            var language = book.GetProperty("Language");
            string Copy(string key) => (string)book.GetMethod("Text").Invoke(null, new object[] { key, "" });

            try
            {
                setLanguage.Invoke(null, new object[] { "en" });
                SceneManager.LoadScene("Menu");
                yield return Loaded("Menu");
                Assert.AreEqual("en", language.GetValue(null));
                Assert.IsTrue(CanPress("Canvas/Buttons/Language"));
                CheckEnglishPanel("Canvas/Buttons", "Play", "Quests", "Codex", "Settings", "Русский");
                yield return Snapshot("en-menu");

                Click("VikingPortrait");
                yield return null;
                CheckEnglishPanel("VikingHint", "Viking", Copy("VikingSeal.Hint"));
                Click("VikingPortrait");

                Click("Canvas/Buttons/Almanac");
                Click(Book + "Entry-frost");
                yield return null;
                CheckEnglishPanel("Canvas/Almanac", "Enemy Codex", "Unknown enemy", "Floor 50");
                StringAssert.Contains("50", TreeText(Book + "Details/Hint"));
                yield return Snapshot("en-codex");
                Click(Book + "Back");

                Click("Canvas/Buttons/Arhives");
                yield return null;
                CheckEnglishPanel("Image/Buttons", "Shared", "Viking");
                CheckEnglishPanel("Training", Copy("ach.Training.description"));
                yield return Snapshot("en-quests");
                Click("Image/Close/Button");

                Click("Canvas/Buttons/Start");
                yield return Loaded("TutorScene");
                yield return Until(() => CanPress("ContinueStory"), "opening tutorial text");
                CheckEnglishPanel("ContinueStory", "Next");
                CheckEnglishPanel("FirstStepPanel", Copy("TutorManager.01"), Copy("TutorManager.02"));
                yield return Snapshot("en-tutorial");
            }
            finally
            {
                setLanguage.Invoke(null, new object[] { "ru" });
            }

            Assert.AreEqual("ru", language.GetValue(null));
            Assert.AreEqual("Играть", Copy("SagaMenu.01"));
        }

        [UnityTest]
        public IEnumerator EnglishHubShopsTalentTreeAndPathRewardsFitTheirPanels()
        {
            var setLanguage = GameType("DataBook").GetMethod("SetLanguage", new[] { typeof(string) });
            try
            {
                setLanguage.Invoke(null, new object[] { "en" });
                Directory.CreateDirectory(_profile);
                File.WriteAllText(Path.Combine(_profile, "gameInfo.json"),
                    @"{""newGame"":false,""guide.SkipBasics"":true,""guide.ShopLesson"":true,""guide.HubTour"":true}");
                File.WriteAllText(Path.Combine(_profile, "achievements.json"), @"{""FirstBlood"":1}");
                SceneManager.LoadScene("Menu");
                yield return Loaded("Menu");
                PrepareBuiltHub();
                UnlockHub();
                FundHub(2500);
                OpenMarketAfterDeath();
                yield return null;
                CheckEnglishPanel("Square", "Hub", "Menu", "Backpack");
                yield return Snapshot("en-hub");

                // Long, formatted paragraph with nested emphasis and a numeric floor limit.
                Click("Legends");
                yield return new WaitForSeconds(.3f);
                CheckEnglishPanel("LegendsHall/Panel", StripMarkup(HubCopy("Legends.Unlock")));
                yield return Snapshot("en-temple");
                Click("CloseLegendsHall");
                yield return Until(() => !GameObject.Find("LegendsHall"), "closing the legends hall");

                // In the editor the SDK returns an empty catalog. No order is placed.
                foreach (string currency in new[] { "Gold", "Gems" })
                {
                    Click("Add" + currency);
                    yield return Until(() => GameObject.Find("Market").GetComponent<CanvasGroup>().alpha >= 1,
                        "show " + currency + " offers");
                    CheckEnglishPanel("Market/Panel", HubCopy("Market." + currency), HubCopy("Market.Offline"));
                    yield return Snapshot("en-market-" + currency);
                    Click("CloseShop");
                    yield return null;
                }

                Click("Inventory-Axe");
                yield return Until(() => CanPress("Buy-axe1"), "reach the forge");
                CheckEnglishPanel("Counter", "Forge", "Buy");
                StringAssert.Contains("Durability", TreeText("Details/Life"));
                yield return Snapshot("en-forge");
                Click("Details/LifeHelp");
                yield return Until(() => GameObject.Find("WearRules").GetComponent<CanvasGroup>().alpha >= 1,
                    "show gear durability help");
                CheckEnglishPanel("WearRules/Panel", "Durability", HubCopy("HubShop.WearRules"), "Got it");
                yield return Snapshot("en-durability");
                Click("AcceptWearRules");
                Click("ShopBack");

                Click("HubDepart");
                yield return Until(() => CanPress("ConfirmDepart"), "arrival at dungeon entrance");
                Click("ConfirmDepart");
                yield return Loaded("SampleScene");
                yield return Ready();
                Click("OpenTree");
                yield return Until(() => CanPress("TreeNode-guardian"), "open talent tree");
                Click("TreeNode-guardian");
                yield return null;
                CheckEnglishPanel("TreeWindow", "Talent Tree", "Still locked", HubCopy("TreeView.14"));
                yield return Snapshot("en-tree");
                Click("TreeClose");
                yield return Ready();

                yield return OpenRewardChoice();
                OfferTreeCards(4);
                var cards = RewardButtons();
                Assert.AreEqual(3, cards.Length);
                yield return Until(() => cards.All(card =>
                    card.transform.Find("Visual").GetComponent<CanvasGroup>().alpha >= 1), "path banners");
                CheckEnglishPanel("Canvas/RewardsPanel", "Choose your path", "Berserker", "Guardian", "Thrower");
                yield return Snapshot("en-paths");
            }
            finally
            {
                setLanguage.Invoke(null, new object[] { "ru" });
            }
        }

        [UnityTest]
        public IEnumerator EnglishFrostJarlNameAndFloorFitDuringCharge() => EnglishArena(50);

        [UnityTest]
        public IEnumerator EnglishDungeonLordNameAndFloorFitDuringFireRays() => EnglishArena(100);

        private IEnumerator EnglishArena(int floor)
        {
            var book = GameType("DataBook");
            var previous = book.GetProperty("Language").GetValue(null);
            var setLanguage = book.GetMethod("SetLanguage", new[] { typeof(string) });
            try
            {
                setLanguage.Invoke(null, new object[] { "en" });
                yield return LoadBossArena(floor);
                var actor = (Component)Enemies[0];
                CheckEnglishPanel("Canvas/Floor", "Floor", floor.ToString());
                if (floor == 50)
                {
                    Call(Map, "MoveToCell", Cell(actor), RouteCell(5, 3), actor.gameObject);
                    PlaceForField(RouteCell(3, 1));
                    yield return BossResponse();
                    yield return HurtBoss(actor, 45);
                    yield return new WaitForSeconds(.75f);
                    CheckEnglishPanel("Canvas/BossReport", "Frost Jarl");
                    yield return Snapshot("en-ice");
                }
                else
                {
                    yield return HurtBoss(actor, 120);
                    PlaceForField(RouteCell(4, 4));
                    yield return BossResponse();
                    PlaceForField(RouteCell(3, 4));
                    yield return BossResponse();
                    PlaceForField(RouteCell(4, 4));
                    yield return BossResponse();
                    PlaceForField(RouteCell(5, 3));
                    yield return BossResponse();
                    yield return BossResponse();
                    yield return new WaitForSeconds(.75f);
                    CheckEnglishPanel("Canvas/FireReport", "Dungeon Lord");
                    PlaceForField(RouteCell(5, 4));
                    yield return MotionFrame(actor, "rays", .059f, "en-fire");
                }
            }
            finally
            {
                setLanguage.Invoke(null, new[] { previous });
            }
        }

        private static void CheckEnglishPanel(string path, params string[] expected)
        {
            var panel = GameObject.Find(path);
            Assert.IsNotNull(panel, path);
            Canvas.ForceUpdateCanvases();
            var labels = new List<string>();
            var switcher = panel.transform.Find("Language");
            foreach (var label in panel.GetComponentsInChildren<Graphic>())
            {
                if (!label.isActiveAndEnabled || label.GetType().Name != "TextMeshProUGUI")
                {
                    continue;
                }
                string text = StripMarkup((string)Read(label, "text"));
                if (string.IsNullOrWhiteSpace(text))
                {
                    continue;
                }
                string location = $"{path}/{label.name} ({text})";
                // The language switch names the destination in its own language.
                if (!switcher || !label.transform.IsChildOf(switcher) || text != "Русский")
                {
                    Assert.That(text, Does.Not.Match(@"[\u0400-\u04ff]"), location);
                }
                Assert.AreEqual(false, Read(label, "isTextOverflowing"), location);
                Assert.AreEqual(false, Read(label, "isTextTruncated"), location);
                labels.Add(text);
            }
            CollectionAssert.IsSubsetOf(expected, labels, path);
        }
    }
}
#endif
