#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static object ExpeditionValue(string key) =>
            GameType("Expedition").GetProperty(key).GetValue(null);

        private static object HubPack => Read(GameType("BootStrap").GetField("GameInfoManager").GetValue(null), "Pack");

        private static void PrepareBuiltHub() => HubPack.GetType().GetField("Buildings").SetValue(HubPack, 15);

        private static void DragOutOfHubDialog(string button, string background)
        {
            var shade = GameObject.Find(background);
            var submit = GameObject.Find(button).GetComponent<Button>();
            var pointer = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(submit.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(shade, pointer, ExecuteEvents.pointerUpHandler);
            submit.OnPointerUp(pointer);
            ExecuteEvents.ExecuteHierarchy(shade, pointer, ExecuteEvents.pointerClickHandler);
            Assert.IsTrue(shade.activeInHierarchy, "Dragging out must not act on the dialog");
        }

        private static IEnumerator WalkInHub(int x, int y)
        {
            string target = $"Tile-{x}-{y}";
            var point = GameObject.Find(target).GetComponent<RectTransform>().anchoredPosition;
            var hub = Find("HubView");
            Click(target);
            yield return Until(() => Read(hub, "_steps") == null, "finish walking to " + target);
            var traveler = GameObject.Find("Traveler").GetComponent<RectTransform>();
            Assert.Less(Vector2.Distance(traveler.anchoredPosition, point), .1f, target);
        }

        private static IEnumerator ApproachShop(string id)
        {
            switch (id)
            {
                case "Skin": yield return WalkInHub(9, 3); break;
                case "Axe": yield return WalkInHub(3, 3); break;
                case "Potions": yield return WalkInHub(4, 1); break;
                case "Depart": yield return WalkInHub(8, 1); break;
            }
            Click(id == "Depart" ? "HubDepart" : "Shop-" + id);
            if (id == "Depart")
            {
                Click("ConfirmDepart");
            }
        }

        [UnityTest]
        public IEnumerator HubPlotsRenameAndBeerPersistUntilDeparture()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"),
                @"{""newGame"":false,""guide.SkipBasics"":true,""guide.HubTour"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            UnlockHub();
            int forge = ShopSetting("build.forge");
            int supplies = ShopSetting("build.supplies");
            int temple = ShopSetting("build.temple");
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { forge + supplies + 200 });
            OpenMarketAfterDeath();
            yield return null;
            Assert.AreEqual(0, Read(HubPack, "Buildings"));
            Assert.IsTrue(GameObject.Find("Square/Banner").GetComponent<Image>().preserveAspect);
            Assert.IsTrue(CanPress("AddGems") && CanPress("AddGold"));
            Assert.AreEqual("Banners", GameObject.Find("HubHelp").GetComponent<Image>().sprite.texture.name);
            Assert.AreEqual("1/3", TreeText("Shop-Slot/Count"));
            PressVisibleButton("Wallet/Gem");
            yield return null;
            Assert.AreEqual(HubCopy("HubView.Gems"), TreeText("Alert/Panel/Message"));
            yield return new WaitForSeconds(.3f);
            CheckForgeDescription(GameObject.Find("Alert/Panel").transform);
            yield return Snapshot("hub-gems-info");
            DragOutOfHubDialog("Dismiss", "Alert");
            PressVisibleButton("Dismiss");
            yield return Snapshot("hub-plots");
            PressVisibleButton("Square/Banner");
            yield return null;
            DragOutOfHubDialog("CancelName", "Rename");
            var input = GameObject.Find("HubName").GetComponent("TMP_InputField");
            void TypeName(string value) => input.GetType().GetProperty("text").SetValue(input, value);
            TypeName(" ");
            Assert.IsFalse(CanPress("SaveName"));
            TypeName(new string('Ш', 22));
            Assert.IsFalse(CanPress("SaveName"));
            TypeName("  Фьорд  ");
            Assert.IsTrue(CanPress("SaveName"));
            yield return null;
            Canvas.ForceUpdateCanvases();
            var nameRect = (RectTransform)input.transform.Find("Viewport/Text");
            Assert.That(nameRect.anchoredPosition.x, Is.EqualTo(0).Within(.1f),
                "A fitting name must remain entirely in view while the caret is active");
            yield return Snapshot("hub-rename");
            PressVisibleButton("SaveName");
            Assert.AreEqual("Фьорд", TreeText("Square/Heading"));
            yield return null;
            PressVisibleButton("Inventory-Axe");
            yield return Until(() => CanPress("Construct"), "construction through the inventory");
            Assert.IsNull(GameObject.Find("Buy-axe1"));
            Assert.AreEqual(forge.ToString(), TreeText("Construct/Price"));
            Assert.AreEqual("Construction4", GameObject.Find("Construct/PriceFrame").GetComponent<Image>().sprite.name);
            Assert.IsTrue(GameObject.Find("Construction/ShopBack/Cross"));
            yield return Snapshot("hub-build");
            PressVisibleButton("Construct");
            yield return CloseBuildingLesson("Кузница");
            Assert.AreEqual(supplies + 200, ExpeditionValue("Gold"));
            Assert.AreEqual(2, Read(HubPack, "Buildings"));
            Assert.IsTrue(CanPress("Buy-axe1"));
            Assert.IsTrue(GameObject.Find("Details/ShopBack/Cross"));
            var sounds = (IDictionary)Read(Find("MusicManager"), "_lastFrames");
            Assert.IsTrue(sounds.Contains("BuildHammer"));
            yield return null;
            PressVisibleButton("ShopBack");
            yield return ApproachShop("Potions");
            Click("Construct");
            yield return CloseBuildingLesson("Припасы");
            Click("ShopBack");
            Assert.AreEqual(200, ExpeditionValue("Gold"));
            Click("VikingTemple");
            yield return Until(() => CanPress("Construct"), "reach the temple plot");
            Assert.AreEqual(temple.ToString(), TreeText("Construct/Price"));
            Assert.AreEqual("Construction5", GameObject.Find("Construct/PriceFrame").GetComponent<Image>().sprite.name);
            var previousHammer = sounds["BuildHammer"];
            Click("Construct");
            Assert.IsNull(GameObject.Find("Tour"));
            Assert.AreEqual(previousHammer, sounds["BuildHammer"], "A failed purchase must not play construction audio");
            Assert.AreEqual(200, ExpeditionValue("Gold"));
            Assert.AreEqual(6, Read(HubPack, "Buildings"));
            Click("Dismiss");
            Click("ShopBack");
            yield return null;
            PressVisibleButton("BarrelLeft");
            yield return Until(() => (bool)Read(HubPack, "Beer"), "beer at left barrel");
            Assert.IsTrue(TreeText("Notice/Risk").Contains("+2"));
            yield return Snapshot("hub-beer");
            PressVisibleButton("BarrelRight");
            yield return Until(() => !GameObject.Find("Walking"), "beer at right barrel");
            Assert.IsTrue(TreeText("Notice/Risk").Contains("уже"));
            PressVisibleButton("HubDepart");
            yield return Until(() => CanPress("CancelDepart"), "arrival does not start the run");
            DragOutOfHubDialog("ConfirmDepart", "DepartPrompt");
            yield return new WaitForSeconds(.25f);
            yield return Snapshot("hub-depart");
            PressVisibleButton("CancelDepart");
            Assert.IsTrue(CanPress("HubBack"));
            var loaded = System.Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            var pack = Read(loaded, "Pack");
            Assert.AreEqual("Фьорд", Read(pack, "HubName"));
            Assert.AreEqual(6, Read(pack, "Buildings"));
            Assert.AreEqual(true, Read(pack, "Beer"));
            Click("HubDepart");
            Click("ConfirmDepart");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(false, Read(HubPack, "Beer"));
            var build = Read(Hero, "Build");
            Assert.AreEqual(2, Read(build, "BeerWard"));
            Damage(Hero, 1);
            Assert.AreEqual(1, Read(build, "BeerWard"));
            void Descend() => Call(build, "Descend", false, System.Enum.Parse(GameType("FloorBonus"), "None"));
            Descend();
            Assert.AreEqual(1, Read(build, "Ward"));
            Damage(Hero, 1);
            Descend();
            Assert.AreEqual(0, Read(build, "Ward"));
        }

        private static IEnumerator CloseHubIntro()
        {
            yield return Until(() => CanPress("GuideContinue"), "hub arrival");
            Assert.AreEqual("Хаб", TreeText("Tour/GuideCard/GuideTitle"));
            Click("GuideContinue");
            yield return Until(() => CanPress("TourOK"), "departure instructions");
            Assert.AreEqual("В поход", TreeText("Tour/GuideCard/GuideTitle"));
            Click("TourOK");
            yield return Until(() => !GameObject.Find("Tour"), "free exploration");
        }

        private static IEnumerator CloseBuildingLesson(string title)
        {
            yield return Until(() => CanPress("BuildingOK"), "building lesson");
            Assert.AreEqual(title, TreeText("Tour/GuideCard/GuideTitle"));
            PressVisibleButton("BuildingOK");
            yield return Until(() => !GameObject.Find("Tour"), "building lesson ends");
        }

        [UnityTest]
        public IEnumerator FirstHubVisitAllowsImmediateDepartureAndTeachesOnlyAfterBuilding()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""guide.ShopLesson"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            UnlockHub();
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 777 });
            yield return null;
            OpenMarketAfterDeath();
            yield return Until(() => CanPress("GuideContinue"), "intro");
            var traveler = GameObject.Find("Traveler").GetComponent<RectTransform>();
            var origin = traveler.anchoredPosition;
            yield return Snapshot("hub-intro");
            DragOutOfHubDialog("GuideContinue", "Tour");
            yield return CloseHubIntro();
            Assert.AreEqual(origin, traveler.anchoredPosition);
            Assert.AreEqual(0, Read(HubPack, "Buildings"));
            Assert.AreEqual(777, ExpeditionValue("Gold"));
            Assert.IsEmpty((IList)Read(HubPack, "Stock"));
            PressVisibleButton("HubDepart");
            yield return Until(() => CanPress("ConfirmDepart"), "no purchase needed to depart");
            Click("CancelDepart");
            yield return null;

            Click("Shop-Skin");
            yield return Until(() => CanPress("Construct"), "armor plot");
            Assert.IsNull(GameObject.Find("Tour"));
            Click("Construct");
            yield return Until(() => CanPress("BuildingOK"), "armor lesson");
            yield return Snapshot("hub-first-building");
            yield return CloseBuildingLesson("Доспехи");
            Assert.IsTrue(CanPress("Buy-skin1"));
            Assert.AreEqual(1, Read(HubPack, "Buildings"));
            Assert.IsEmpty((IList)Read(HubPack, "Stock"));
            Click("ShopBack");
            yield return null;
            Click("HubHelp");
            yield return Until(() => CanPress("Replay-ShopLesson"), "replay on the square");
            Click("Replay-ShopLesson");
            yield return Until(() => CanPress("GuideContinue"), "replay opens");
            Click("GuideNext");
            Click("GuideNext");
            Assert.AreEqual("Доспехи", TreeText("GuideCard/GuideTitle"));
            Assert.AreEqual("3 / 3", TreeText("GuideCard/GuideCount"));
            Click("LessonOK");
            yield return Until(() => CanPress("LessonsBack"), "return to the lesson list");
            Click("LessonsBack");
            yield return Until(() => !GameObject.Find("HubLessons"), "return to the square");
            Click("Shop-Skin");
            Assert.IsTrue(CanPress("Buy-skin1"));
            Assert.IsNull(GameObject.Find("Tour"));
            Click("ShopBack");
            Click("HubBack");
            yield return null;
            OpenMarketAfterDeath();
            Assert.IsNull(GameObject.Find("Tour"), "The introduction is not forced again");
        }

        [UnityTest]
        public IEnumerator HubDurabilityHelpLeavesTheSelectionAndInventoryIntact()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""guide.HubTour"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            PrepareBuiltHub();
            UnlockHub();
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 2500 });
            OpenMarketAfterDeath();
            yield return null;
            Assert.IsFalse(GameObject.Find("Inventory-Axe/LifeHelp"));
            Assert.IsFalse(GameObject.Find("Inventory-Skin/LifeHelp"));
            foreach (string slot in new[] { "Skin", "Axe" })
            {
                string item = slot.ToLowerInvariant() + "1";
                PressVisibleButton("Inventory-" + slot);
                yield return Until(() => CanPress("Buy-" + item), "reach the gear shop");
                int life = ShopSetting($"shop.{item}.life");
                Assert.AreEqual($"Прочность  {life}/{life}", TreeText("Details/Life"));
                string saved = JsonUtility.ToJson(HubPack);
                PressVisibleButton("Details/LifeHelp");
                yield return new WaitForSeconds(.3f);
                Assert.AreEqual("Прочность", TreeText("WearRules/Panel/Title"));
                CheckForgeDescription(GameObject.Find("WearRules/Panel").transform);
                var rules = TreeText("WearRules/Panel/Rules");
                Assert.AreEqual(HubCopy("HubShop.WearRules"), rules);
                foreach (string word in new[] { "100-м этаже", "101-й этаж", "перезапуск", "поражени", "припасы", "ломается" })
                {
                    StringAssert.Contains(word, rules);
                }
                DragOutOfHubDialog("AcceptWearRules", "WearRules");
                if (slot == "Skin")
                {
                    yield return Snapshot("hub-durability-rules");
                }
                PressVisibleButton("CloseWearRules");
                Assert.IsFalse(GameObject.Find("WearRules"));
                Assert.AreEqual(saved, JsonUtility.ToJson(HubPack), "Help must not purchase anything");
                PressVisibleButton("Buy-" + item);
                yield return null;
                Assert.AreEqual(item, Read(ExpeditionValue(slot), "Id"));
                saved = JsonUtility.ToJson(HubPack);
                Click("Item-" + slot.ToLowerInvariant() + "2");
                yield return null;
                string selection = TreeText("Details/Name");
                yield return Snapshot("hub-durability-" + slot);
                PressVisibleButton("Item-" + item + "/LifeHelp");
                yield return new WaitForSeconds(.3f);
                PressVisibleButton("AcceptWearRules");
                Assert.AreEqual(selection, TreeText("Details/Name"), "Help in the row must not select its item");
                PressVisibleButton("ShopBack");
                yield return null;
                var square = GameObject.Find("Square");
                PressVisibleButton("Inventory-" + slot + "/LifeHelp");
                yield return new WaitForSeconds(.3f);
                PressVisibleButton("AcceptWearRules");
                Assert.AreSame(square, GameObject.Find("Square"));
                Assert.IsNull(Read(Find("HubView"), "_steps"), "Help on the inventory must not start a walk");
                Assert.AreEqual(saved, JsonUtility.ToJson(HubPack), "Help preserves gear and currency");
            }
        }

        [UnityTest]
        public IEnumerator HubMasterworksKeepTheirAppearanceAndCompanionInBattle()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"),
                @"{""newGame"":false,""guide.SkipBasics"":true,""guide.ShopLesson"":true,""guide.HubTour"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Rescue(0);
            PrepareBuiltHub();
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 20000 });
            yield return null;
            OpenMarketAfterDeath();
            Click("Friend-0");
            Assert.IsNull(GameObject.Find("CompanionPanel"), "Chat requires walking to the companion");
            yield return Until(() => CanPress("TakeCompanion"), "chat on arrival");
            Click("TakeCompanion");
            Click("LeaveCompanion");
            yield return null;
            Assert.AreEqual(0, GameType("Fellowship").GetProperty("Selected").GetValue(null));
            yield return ApproachShop("Skin");
            Click("Item-skin3");
            int initialGold = (int)ExpeditionValue("Gold");
            var buy = GameObject.Find("Buy-skin3").GetComponent<Button>();
            Assert.IsFalse(buy.interactable);
            Assert.AreEqual("Construction4", buy.transform.Find("PriceFrame").GetComponent<Image>().sprite.name);
            Assert.AreEqual("Construction5", buy.transform.Find("GemFrame").GetComponent<Image>().sprite.name);
            Assert.AreEqual("5", TreeText("Item-skin3/Stones"));
            Assert.AreEqual("5", TreeText("Buy-skin3/Stones"));
            buy.onClick.Invoke();
            Assert.IsNull(ExpeditionValue("Skin"));
            Assert.AreEqual(initialGold, ExpeditionValue("Gold"));
            yield return Snapshot("hub-gold-alone");
            GameType("Fellowship").GetMethod("AddStones").Invoke(null, new object[] { 70 });
            var sets = new[] { "Frost", "Dragon", "Asgard" };
            int gold = initialGold;
            int gems = 70;
            for (int tier = 3; tier <= 5; tier++)
            {
                Click("Item-skin" + tier);
                Click("PreviewPath");
                var icon = GameObject.Find("Details/Icon").GetComponent<Image>();
                Assert.AreEqual(sets[tier - 3] + "2", icon.sprite.name);
                int cost = 5 << (tier - 3);
                Assert.AreEqual(cost.ToString(), TreeText("Buy-skin" + tier + "/Stones"));
                Assert.AreEqual("Construction4", GameObject.Find("Buy-skin" + tier + "/GemFrame").GetComponent<Image>().sprite.name);
                yield return Snapshot("hub-guard-" + tier);
                Click("Buy-skin" + tier);
                Assert.AreEqual(gold -= ShopSetting("shop.skin" + tier + ".price"), ExpeditionValue("Gold"));
                Assert.AreEqual(gems -= cost, Read(ExpeditionState(), "Gems"));
            }
            Click("ShopBack");
            yield return ApproachShop("Axe");
            for (int tier = 3; tier <= 5; tier++)
            {
                Click("Item-axe" + tier);
                int cost = 5 << (tier - 3);
                Assert.AreEqual(cost.ToString(), TreeText("Buy-axe" + tier + "/Stones"));
                if (tier == 5) yield return Snapshot("hub-masterwork-axe");
                Click("Buy-axe" + tier);
                Assert.AreEqual(gold -= ShopSetting("shop.axe" + tier + ".price"), ExpeditionValue("Gold"));
                Assert.AreEqual(gems -= cost, Read(ExpeditionState(), "Gems"));
                var icon = GameObject.Find("Inventory-Axe/Item").GetComponent<Image>();
                Assert.AreEqual("Arsenal" + tier, icon.sprite.name);
            }
            Click("ShopBack");
            foreach (var slot in new[] { "Skin", "Axe" })
            {
                int life = ShopSetting($"shop.{slot.ToLowerInvariant()}5.life");
                Assert.Greater(life, 0);
                Assert.AreEqual($"{life}/{life}", TreeText($"Inventory-{slot}/LifeCount"));
                Assert.IsTrue(GameObject.Find($"Inventory-{slot}/Durability-{life - 1}"));
                Assert.IsFalse(GameObject.Find($"Inventory-{slot}/Durability-{life}"));
            }
            yield return Snapshot("hub-masterworks");
            yield return ApproachShop("Depart");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual(0, GameType("Fellowship").GetProperty("Selected").GetValue(null));
            Assert.AreEqual("Asgard0", Hero.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite.name);
            Call(Hero, "ChoosePath", System.Enum.Parse(GameType("HeroPath"), "Guardian"));
            var view = Hero.transform.Find("Saga").GetComponent<SpriteRenderer>();
            var armed = view.sprite;
            Assert.AreEqual("Asgard2", armed.name);
            Assert.AreEqual("AsgardPortraits2", GameObject.Find("Canvas/Health/Hero").GetComponent<Image>().sprite.name);
            Damage(Hero, 1);
            Assert.AreNotSame(armed, view.sprite);
            var shield = Find("GuardianShield").GetComponentInChildren<SpriteRenderer>();
            Assert.AreSame(armed.texture, shield.sprite.texture);
            yield return Until(() => shield.sortingOrder == 8, "Masterwork shield landed");
            yield return Snapshot("hub-asgard-shield");
        }

        [UnityTest]
        public IEnumerator HubShowsUnaffordablePriceWithinTheFrame()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""guide.ShopLesson"":true,""guide.HubTour"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            UnlockHub();
            yield return null;
            PrepareBuiltHub();
            OpenMarketAfterDeath();
            foreach (var shop in new[] { "Axe", "Potions", "Skin", "Slot" })
            {
                yield return ApproachShop(shop);
                yield return Snapshot("hub-price-" + shop);
                var card = GameObject.Find("Details").GetComponent<RectTransform>();
                var hint = (RectTransform)card.Find("Hint");
                var buy = card.GetComponentsInChildren<Button>().Single(b => b.name.StartsWith("Buy-"));
                Assert.IsFalse(buy.interactable);
                var button = (RectTransform)buy.transform;
                Assert.AreEqual("Construction5", button.Find("PriceFrame").GetComponent<Image>().sprite.name);
                Assert.Greater(hint.anchoredPosition.y + hint.rect.yMin, -card.rect.height * .89f);
                Assert.Less(hint.anchoredPosition.y + hint.rect.yMax, button.anchoredPosition.y + button.rect.yMin);
                Click("ShopBack");
            }
        }

        private static int ShopSetting(string key) =>
            (int)GameType("DataBook").GetMethod("Int").Invoke(null, new object[] { key, -1 });

        private static string HubCopy(string key) =>
            (string)GameType("DataBook").GetMethod("Text").Invoke(null, new object[] { key, null });

        [UnityTest]
        public IEnumerator HubKeepsWornGearThroughCombatAndProfileReload()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"),
                @"{""newGame"":false,""guide.SkipBasics"":true,""guide.ShopLesson"":true,""guide.HubTour"":true}");
            File.WriteAllText(Path.Combine(_profile, "achievements.json"),
                @"{""FirstBlood"":1,""Stage4"":1,""Stage5"":1,""Stage10"":1}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] {
                ShopSetting("shop.skin2.price") + ShopSetting("shop.axe2.price") + ShopSetting("shop.bomb.price") + 50 });
            PrepareBuiltHub();
            UnlockHub();
            yield return null;
            OpenMarketAfterDeath();
            yield return ApproachShop("Skin");
            Click("Item-skin2");
            Click("Buy-skin2");
            Click("ShopBack");
            yield return ApproachShop("Axe");
            Click("Item-axe2");
            Click("Buy-axe2");
            Click("ShopBack");
            yield return ApproachShop("Potions");
            Click("Item-bomb");
            Click("Buy-bomb");
            Click("ShopBack");
            Assert.AreEqual("Рюкзак", TreeText("Bag/Slots"));
            var supply = GameObject.Find("Unpack-0");
            var hover = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(supply, hover, ExecuteEvents.pointerEnterHandler);
            CheckForgeDescription(GameObject.Find("UnpackHint").transform);
            Assert.AreEqual(HubCopy("HubShop.36"), TreeText("UnpackHint/Status"));
            StringAssert.Contains("урона", TreeText("UnpackHint/Details"));
            yield return Snapshot("hub-backpack-hint");
            ExecuteEvents.Execute(supply, hover, ExecuteEvents.pointerExitHandler);
            Assert.IsNull(GameObject.Find("UnpackHint"));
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
            CollectionAssert.Contains((IList)Read(pack, "Bag"), "bomb");
            UnityEngine.Random.InitState(1066);
            Click("Canvas/Buttons/Start");
            yield return Loaded("SampleScene");
            bool full = System.Environment.GetEnvironmentVariable("VIKING_FULL_PLAYTEST") == "1";
            yield return Ready();
            Assert.AreEqual(ShopSetting("viking.health") + 2 + ShopSetting("shop.skin2.bonus"), Read(Hero, "XP"));
            if (full)
            {
                yield return PlayCampaign("Guardian", 20, 1066);
            }
            else
            {
                Damage(Hero, 200);
            }
            if (full && SceneManager.GetActiveScene().name == "Menu")
            {
                yield return Until(() => CanPress("NewRun"), "boss victory");
                Assert.IsFalse(GameObject.Find("Hub"));
                Assert.IsNotNull(ExpeditionValue("Skin"));
                Assert.IsNotNull(ExpeditionValue("Axe"));
                yield break;
            }
            yield return Until(() => CanPress("VisitHub"), "defeat report");
            yield return new WaitForSeconds(.4f);
            yield return Snapshot("hub-defeat");
            Click("VisitHub");
            yield return Loaded("Menu");
            yield return Until(() => CanPress("HubBack"), "worn loadout");
            Assert.NotNull(ExpeditionValue("Skin"));
            Assert.NotNull(ExpeditionValue("Axe"));
            Assert.GreaterOrEqual((int)ExpeditionValue("Gold"), remaining);
            var skinLife = ShopSetting("shop.skin2.life");
            var weaponLife = ShopSetting("shop.axe2.life");
            Assert.AreEqual($"{skinLife - 1}/{skinLife}", TreeText("Inventory-Skin/LifeCount"));
            Assert.AreEqual($"{weaponLife - 1}/{weaponLife}", TreeText("Inventory-Axe/LifeCount"));
            Assert.AreEqual(0, ((IList)ExpeditionValue("Bag")).Count);
            var active = GameObject.Find($"Inventory-Axe/Durability-{weaponLife - 2}").GetComponent<Image>();
            var spent = GameObject.Find($"Inventory-Axe/Durability-{weaponLife - 1}").GetComponent<Image>();
            Assert.Greater(active.color.a, spent.color.a);
            yield return Snapshot("hub-defeat-wear");
        }

        [UnityTest]
        public IEnumerator ArcherCarriesThePurchasedBowThroughPathSelection()
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"),
                @"{""newGame"":false,""guide.SkipBasics"":true,""guide.ShopLesson"":true,""guide.HubTour"":true}");
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            Rescue(1);
            var profile = GameType("BootStrap").GetField("GameInfoManager").GetValue(null);
            var field = profile.GetType().GetField("PlayerClassNow");
            field.SetValue(profile, System.Enum.Parse(field.FieldType, "archer"));
            PrepareBuiltHub();
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] {
                ShopSetting("shop.axe1.price") + ShopSetting("shop.skin2.price") + ShopSetting("shop.axe2.price") });
            UnlockHub();
            yield return null;
            OpenMarketAfterDeath();
            yield return ApproachShop("Axe");
            Click("Buy-axe1");
            Click("ShopBack");
            Assert.AreEqual("Bows1", GameObject.Find("Traveler/Bow").GetComponent<Image>().sprite.name);
            yield return Snapshot("hub-ice-bow");
            yield return ApproachShop("Skin");
            Click("Item-skin2");
            Click("Buy-skin2");
            Click("ShopBack");
            yield return ApproachShop("Axe");
            Click("Item-axe2");
            Click("Buy-axe2");
            Click("ShopBack");
            Assert.AreEqual("Bows2", GameObject.Find("Traveler/Bow").GetComponent<Image>().sprite.name);
            yield return Snapshot("hub-thunder-bow");
            yield return ApproachShop("Depart");
            Click("Canvas/SelectPlayerPanel/BG/Buttons/Right");
            Click("Canvas/SelectPlayerPanel/BG/Cards/Archer/Play");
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
            PrepareBuiltHub();
            int total = ShopSetting("shop.skin2.price") + ShopSetting("shop.axe2.price") +
                ShopSetting("shop.bag2") + ShopSetting("shop.bomb.price");
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { total + 50 });
            UnlockHub();
            yield return null;
            OpenMarketAfterDeath();
            yield return CloseHubIntro();
            Assert.IsNull(GameObject.Find("Tour"));
            Assert.IsNull(GameObject.Find("Canvas/Buttons/Start"), "Menu must not overlap the map");
            Assert.IsNull(GameObject.Find("Square/Notice"), "No building at the starting position");
            yield return Snapshot("hub-no-building-nearby");
            yield return WalkInHub(5, 3);
            yield return Snapshot("hub-market");
            PressVisibleButton("Shop-Skin");
            Assert.IsNull(GameObject.Find("Counter"), "No shopping from across the map");
            var hub = Find("HubView");
            var walk = Read(hub, "_steps");
            Assert.IsNotNull(walk);
            Assert.IsNull(GameObject.Find("Square/Notice"), "The hint is hidden while walking");
            Click("Shop-Skin");
            Click("Inventory-Skin");
            Assert.IsNull(GameObject.Find("Counter"), "Equipment shortcuts respect the walking rule");
            Click("HubDepart");
            Assert.AreSame(walk, Read(hub, "_steps"), "Repeated taps must not change the destination");
            yield return Until(() => CanPress("Item-skin2"), "open the first selected shop on arrival");
            Assert.IsNull(Read(hub, "_steps"));
            Click("ShopBack");
            Assert.IsTrue(GameObject.Find("Square/Notice"));
            StringAssert.Contains("Доспехи", TreeText("Notice/Risk"));
            yield return Snapshot("hub-near-armor");
            Click("Shop-Skin");
            Assert.IsTrue(CanPress("Item-skin2"), "The near shop opens without waiting");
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
            yield return null;
            Assert.AreEqual("Jarls0", GameObject.Find("Traveler/Hero").GetComponent<Image>().sprite.name);
            PressVisibleButton("Inventory-Axe");
            yield return Until(() => CanPress("Item-axe2"), "walk to the forge from the inventory");
            Click("Item-axe2");
            Click("Buy-axe2");
            Click("Shop-Slot");
            Click("Buy-slot");
            Assert.IsNotNull(GameObject.Find("Empty-1"));
            Click("ShopBack");
            yield return null;
            PressVisibleButton("Shop-Potions");
            yield return Until(() => CanPress("Item-bomb"), "walk to the supplies stand");
            Click("Item-bomb");
            Click("Buy-bomb");
            Click("Unpack-0");
            Assert.IsNotNull(GameObject.Find("Empty-0"));
            Click("Equip-bomb");
            Assert.IsNotNull(GameObject.Find("Unpack-0"));
            yield return Snapshot("hub-bomb");
            int remaining = (int)ExpeditionValue("Gold");
            Assert.AreEqual(50, remaining);
            Click("ShopBack");
            yield return null;
            PressVisibleButton("HubDepart");
            yield return Until(() => CanPress("ConfirmDepart"), "ready to start the expedition");
            PressVisibleButton("ConfirmDepart");
            yield return Loaded("SampleScene");
            yield return Ready();
            Assert.AreEqual("Jarls0", Hero.transform.Find("Saga").GetComponent<SpriteRenderer>().sprite.name);
            Assert.AreEqual(ShopSetting("viking.health") + ShopSetting("shop.skin2.bonus"), Read(Hero, "XP"),
                "Jarl armour applies the bonus from the current balance table");
            Assert.AreEqual(ShopSetting("shop.axe2.bonus"), Read(Read(Hero, "Build"), "WeaponPower"));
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
            Assert.AreEqual("skin2", Read(ExpeditionValue("Skin"), "Id"));
            Assert.AreEqual("axe2", Read(ExpeditionValue("Axe"), "Id"));
            Assert.IsNotNull(GameObject.Find("Empty-1"), "Extra slot survives defeat");
            Assert.AreEqual("Jarls0", GameObject.Find("Traveler/Hero").GetComponent<Image>().sprite.name);
            Click("HubBack");
            Assert.IsFalse(CanPress("Canvas/Buttons/OpenHub"));
        }
    }
}
#endif
