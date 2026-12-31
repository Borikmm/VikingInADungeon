#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
        private static void CheckDamage(string action, int amount)
        {
            var disc = GameObject.Find("DamageMedallion");
            Assert.IsNotNull(disc);
            Assert.IsFalse(disc.GetComponent<Image>().raycastTarget);
            Assert.AreEqual("ForgePanel0", disc.GetComponent<Image>().sprite.name);
            Assert.AreEqual(new Vector2(309, 119), ((RectTransform)disc.transform).sizeDelta);
            Assert.AreEqual(new Vector2(171, -284), ((RectTransform)disc.transform).anchoredPosition);
            Assert.AreEqual(Color.black, disc.transform.Find("DamageValue").GetComponent<Graphic>().color);
            foreach (var label in disc.GetComponentsInChildren<Graphic>())
            {
                Assert.AreEqual(label.name is "DamageValue" or "WeaponSocket", label.raycastTarget, label.name);
            }
            string Caption(string name) =>
                (string)Read(disc.transform.Find(name).GetComponent("TextMeshProUGUI"), "text");
            Assert.IsNull(disc.transform.Find("DamageAction"));
            var symbol = disc.transform.Find("HeldWeapon").GetComponent<Image>();
            string expected = action switch
            {
                "Кулак" => "Fist0",
                "Нож" => "Symbols6",
                "Выстрел" => "Objects4",
                _ => "ForgeAxe0"
            };
            Assert.AreEqual(expected, symbol.sprite.name);
            Assert.AreEqual(action == "Бросок", disc.transform.Find("ThrowPreview").GetComponent<Image>().enabled);
            Assert.AreEqual(amount > 0 ? amount.ToString() : "—", Caption("DamageValue"));
        }

        private IEnumerator LoadDamageHero(string achievements, bool archer, int temple = 0)
        {
            if (archer) EnableFutureArcher();
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""newGame"":false,""guide.SkipBasics"":true}");
            File.WriteAllText(Path.Combine(_profile, "achievements.json"), achievements);
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            if (archer)
            {
                Rescue(1);
            }
            if (temple > 0)
            {
                var journey = ExpeditionState();
                journey.GetType().GetField("TempleLevel").SetValue(journey, temple);
            }
            Click("Canvas/Buttons/Start");
            if (archer)
            {
                Click("Canvas/SelectPlayerPanel/BG/Buttons/Right");
                Click("Canvas/SelectPlayerPanel/BG/Cards/Archer/Play");
            }
            yield return Loaded("SampleScene");
            yield return Ready();
        }

        private static Transform InspectDamage(string target = "DamageValue") =>
            HoverSheet(GameObject.Find(target), "DamageBreakdown");

        private static Transform HoverSheet(GameObject target, string sheetName)
        {
            Canvas.ForceUpdateCanvases();
            var area = (RectTransform)target.transform;
            var canvas = area.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(camera, area.TransformPoint(area.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, $"{target.name} at {pointer.position}, depth {target.GetComponent<Graphic>().depth}");
            Assert.AreSame(area.gameObject, hits[0].gameObject);
            ExecuteEvents.Execute(area.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
            Canvas.ForceUpdateCanvases();
            var sheet = GameObject.Find(sheetName);
            Assert.IsNotNull(sheet);
            foreach (var graphic in sheet.GetComponentsInChildren<Graphic>())
            {
                Assert.IsFalse(graphic.raycastTarget, graphic.name);
            }
            return sheet.transform;
        }

        private static void LeaveDamage(string target = "DamageValue")
        {
            ExecuteEvents.Execute(GameObject.Find(target), new PointerEventData(EventSystem.current),
                ExecuteEvents.pointerExitHandler);
            Assert.IsNull(GameObject.Find("DamageBreakdown"));
        }

        [UnityTest]
        public IEnumerator ForgeHintsFollowEquipmentTalentAndWalletWithoutConsumingTheTurn()
        {
            yield return LoadDamageHero(@"{""Stage5"":1,""FirstBlood"":1}", false);
            var position = Cell(Hero);
            var slot = GameObject.Find("WeaponSocket");
            var weapon = HoverSheet(slot, "WeaponHint");
            Assert.AreEqual("Простой топор", TalentLabel(weapon, "Name"));
            HubPack.GetType().GetField("Axe").SetValue(HubPack, "axe1");
            Call(Hero, "RefreshStatus");
            Assert.AreEqual("Ледоруб", TalentLabel(GameObject.Find("WeaponHint").transform, "Name"));
            yield return Snapshot("forge-weapon");
            ExecuteEvents.Execute(slot, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
            Assert.IsNull(GameObject.Find("WeaponHint"));

            var gauge = GameObject.Find("Supplies/HubGauge").transform;
            var fill = gauge.Find("Track/Progress");
            Assert.AreEqual("500", TalentLabel(gauge, "HubThreshold"));
            Assert.AreEqual(0, fill.localScale.x);
            var collect = GameType("Expedition").GetMethod("Collect");
            collect.Invoke(null, new object[] { 313 });
            yield return Until(() => fill.localScale.x == .5f, "halfway to the hub");
            yield return Snapshot("wallet-hub-half");
            collect.Invoke(null, new object[] { 313 });
            yield return Until(() => fill.localScale.x == 1, "full gauge until defeat");
            Assert.IsFalse((bool)JourneyValue("Unlocked"));
            UnlockHub();
            yield return Until(() => !GameObject.Find("Supplies/HubGauge"), "hub gauge removed");
            HubPack.GetType().GetField("Gold").SetValue(HubPack, 1);
            yield return null;
            Assert.IsNull(GameObject.Find("Supplies/HubGauge"));

            var wallet = GameObject.Find("Supplies/Wallet");
            var sheet = HoverSheet(wallet, "WalletHint");
            Assert.AreEqual("0", TalentLabel(sheet, "Label"));
            Assert.AreEqual(new Vector2(233, 88), ((RectTransform)sheet).sizeDelta);
            var journey = Read(HubPack, "Journey");
            journey.GetType().GetField("Gems").SetValue(journey, 1234567890);
            yield return Until(() => TalentLabel(GameObject.Find("WalletHint").transform, "Label") == "1234567890",
                "wallet refreshed under the pointer");
            var wide = (RectTransform)GameObject.Find("WalletHint").transform;
            Assert.AreSame(sheet, wide);
            Assert.AreEqual(343, wide.anchoredPosition.x, .1f);
            Assert.AreEqual(205, wide.anchoredPosition.y, .1f);
            Assert.Greater(wide.rect.width, 233);
            Assert.AreEqual(53, ((RectTransform)wide.Find("Gem")).anchoredPosition.x);
            yield return Snapshot("forge-wallet-wide");
            ExecuteEvents.Execute(wallet, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);

            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Berserker"));
            var build = Read(Hero, "Build");
            var attack = Enum.Parse(GameType("PathTalent"), "Attack");
            Call(build, "Upgrade", attack);
            Call(build, "Upgrade", attack);
            Train("Split");
            Call(Hero, "NextStage", false);
            yield return null;
            var badge = GameObject.Find("Learned-fury2");
            var preview = HoverSheet(badge, "TalentPreview");
            Assert.AreEqual(564, ((RectTransform)preview).rect.width);
            Assert.AreEqual("slot_rim_hover", badge.transform.Find("Rim").GetComponent<Image>().sprite.name);
            StringAssert.Contains("Боевой клич", TalentLabel(preview, "Name"));
            StringAssert.Contains("Раз за этаж", TalentLabel(preview, "Effect"));
            StringAssert.Contains("Клич притянет", TalentLabel(preview, "Details"));
            StringAssert.Contains("Вы сохраните ход", TalentLabel(preview, "Details"));
            Assert.IsNotNull(preview.Find("status_count"));
            Assert.IsTrue((bool)Read(build, "CanCry"));
            yield return Snapshot("forge-cry");
            preview = HoverSheet(GameObject.Find("Learned-feat.Split"), "TalentPreview");
            Assert.AreEqual("slot_rim_normal", badge.transform.Find("Rim").GetComponent<Image>().sprite.name);
            Assert.IsNull(preview.Find("Effect"));
            Assert.IsNotNull(preview.Find("status_count"));
            yield return Snapshot("forge-split");
            Assert.AreSame(position, Cell(Hero));
            Assert.IsTrue((bool)Read(build, "CanCry"));
        }

        private static void CheckForgeDescription(Transform panel)
        {
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(Image.Type.Sliced, panel.Find("Frame/frame_rim").GetComponent<Image>().type);
            Assert.IsNotNull(panel.Find("Frame/frame_keyline"));
            Assert.IsNotNull(panel.Find("Frame/Symbol").GetComponent<Image>().sprite);
            var canvas = (RectTransform)panel.GetComponentInParent<Canvas>().rootCanvas.transform;
            var corners = new Vector3[4];
            ((RectTransform)panel).GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                var point = canvas.InverseTransformPoint(corner);
                Assert.That(point.x, Is.InRange(canvas.rect.xMin - 1, canvas.rect.xMax + 1), panel.name);
                Assert.That(point.y, Is.InRange(canvas.rect.yMin - 1, canvas.rect.yMax + 1), panel.name);
            }
            foreach (var label in panel.GetComponentsInChildren<Graphic>())
            {
                if (label.GetType().Name == "TextMeshProUGUI")
                {
                    Assert.IsFalse((bool)Read(label, "isTextOverflowing"),
                        $"{panel.name}/{label.name} {label.rectTransform.rect.size} height {Read(label, "preferredHeight")}");
                }
            }
        }

        [UnityTest]
        public IEnumerator ForgeHealthShowsSurvivingSourcesAndTracksDamage()
        {
            yield return LoadDamageHero(@"{""Stage5"":1,""FirstBlood"":1}", false);
            var position = Cell(Hero);
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            var build = Read(Hero, "Build");
            Call(build, "UpgradeHealth");
            Call(Hero, "PlusMaxXP", 1);
            Call(build, "AddArmor", 1);
            Call(Hero, "RefreshStatus");
            yield return null;
            yield return Ready();
            var target = GameObject.Find("HealthValue");
            var panel = HoverSheet(target, "HealthBreakdown");
            CheckForgeDescription(panel);
            Assert.AreEqual("Здоровье", TalentLabel(panel, "Name"));
            Assert.AreEqual("Страж", TalentLabel(panel, "Path"));
            Assert.AreEqual("+1", TalentLabel(panel, "TemperValue"));
            int initial = (int)Read(Hero, "XP");
            int max = (int)Read(Hero, "MaxHealth");
            Assert.AreEqual($"{initial}/{max}", TalentLabel(panel, "TotalValue"));
            StringAssert.Contains("1", TalentLabel(panel, "Note"));
            yield return Snapshot("forge-health");
            Damage(Hero, 3);
            yield return Until(() => (int)Read(Hero, "XP") < initial &&
                TreeText("HealthBreakdown/TotalValue") == $"{Read(Hero, "XP")}/{max}", "live health and ward");
            Assert.IsNull(GameObject.Find("HealthBreakdown/Note"));
            yield return Snapshot("forge-health-hit");
            ExecuteEvents.Execute(target, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
            Assert.IsNull(GameObject.Find("HealthBreakdown"));
            Assert.AreSame(position, Cell(Hero));
        }

        [UnityTest]
        public IEnumerator RunHintsExplainRunesWalletAndConsumedSupplies()
        {
            yield return LoadDamageHero(@"{""Stage5"":1,""FirstBlood"":1}", false);
            var build = Read(Hero, "Build");
            var hud = GameObject.Find("DamageMedallion").transform.parent;
            foreach (string rune in new[] { "Power", "Shield" })
            {
                Call(build, "TryStoreRune", Enum.Parse(GameType("FloorObject"), rune));
                Call(Hero, "RefreshStatus");
                var badge = hud.Find(rune).gameObject;
                Assert.IsTrue(badge.activeInHierarchy && badge.GetComponent<Image>().raycastTarget, rune);
                // The raycaster skips a newly activated CanvasRenderer until its first draw.
                yield return Until(() => badge.GetComponent<Image>().depth >= 0, rune + " badge drawn");
                var panel = HoverSheet(badge, rune + "Hint");
                CheckForgeDescription(panel);
                Assert.AreEqual(rune == "Power" ? "Руна удара" : "Руна щита", TalentLabel(panel, "Label"));
                StringAssert.Contains("урона", TalentLabel(panel, "Details"));
                StringAssert.Contains("1 из 2", TalentLabel(panel, "Status"));
                yield return Snapshot(rune == "Shield" ? "shield-rune-hint" : "power-rune-hint");
                ExecuteEvents.Execute(badge, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
                Assert.IsNull(GameObject.Find(rune + "Hint"));
            }

            var gauge = GameObject.Find("Supplies/HubGauge").transform;
            var fill = gauge.Find("Track/Progress");
            Assert.AreEqual("500", TalentLabel(gauge, "HubThreshold"));
            Assert.AreEqual(0, fill.localScale.x);
            var collect = GameType("Expedition").GetMethod("Collect");
            collect.Invoke(null, new object[] { 313 });
            yield return Until(() => fill.localScale.x == .5f, "halfway to the hub");
            yield return Snapshot("wallet-hub-half");
            collect.Invoke(null, new object[] { 313 });
            yield return Until(() => fill.localScale.x == 1, "full gauge until defeat");
            Assert.IsFalse((bool)JourneyValue("Unlocked"));
            UnlockHub();
            yield return Until(() => !GameObject.Find("Supplies/HubGauge"), "hub gauge removed");
            HubPack.GetType().GetField("Gold").SetValue(HubPack, 1);
            yield return null;
            Assert.IsNull(GameObject.Find("Supplies/HubGauge"));

            var wallet = GameObject.Find("Supplies/Wallet");
            var stones = HoverSheet(wallet, "WalletHint");
            Assert.IsNotNull(stones.Find("Gem"));
            yield return Snapshot("gem-wallet-hint");
            Assert.AreEqual(Read(Read(HubPack, "Journey"), "Gems").ToString(), TalentLabel(stones, "Label"));
            ExecuteEvents.Execute(wallet, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);

            ((IList)Read(HubPack, "Stock")).Add("power");
            ((IList)Read(HubPack, "Bag")).Add("power");
            Call(Find("ExpeditionBar"), "UpdateBag");
            var item = HoverSheet(GameObject.Find("Supply0"), "Supply0Hint");
            CheckForgeDescription(item);
            Assert.AreEqual("Сила", TalentLabel(item, "Label"));
            yield return Snapshot("item-effect-hint");
            Assert.IsNull(GameObject.Find("WalletHint"));
            Click("Supply0");
            Assert.IsNull(GameObject.Find("Supply0Hint"));
            Assert.IsTrue((int)Read(build, "EmpoweredTurns") > 0);
            var empowered = hud.Find("Empowered").gameObject;
            yield return Until(() => empowered.GetComponent<Image>().depth >= 0, "effect drawn");
            var effect = HoverSheet(empowered, "EmpoweredHint");
            CheckForgeDescription(effect);
            StringAssert.Contains(Read(build, "EmpoweredTurns").ToString(), TalentLabel(effect, "Status"));
            yield return Snapshot("forge-potion-status");
        }

        [UnityTest]
        public IEnumerator HoverExplainsEveryThrowBonusAndTheRealHitSpendsEachOnce()
        {
            yield return LoadDamageHero(@"{""Stage5"":1,""FirstBlood"":1}", false);
            var enemy = (Component)Enemies[0];
            PutWarrior(enemy, 2);
            enemy.GetType().GetField("_xp", Members).SetValue(enemy, 35);
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Thrower"));
            var build = Read(Hero, "Build");
            build.GetType().GetProperty("WeaponPower").SetValue(build, 2);
            Call(build, "Upgrade", Enum.Parse(GameType("PathTalent"), "Attack"));
            Call(build, "UpgradeDamage");
            Call(build, "TryStoreRune", Enum.Parse(GameType("FloorObject"), "Power"));
            Call(build, "Empower", 3, 2);
            Call(build, "Descend", false, Enum.Parse(GameType("FloorBonus"), "Strike"));
            var skills = Train("Charge");
            Call(build, "AddArmor", 1);
            Damage(Hero, 1);
            Click("RangeAttack");
            CheckDamage("Бросок", 15);
            var hud = GameObject.Find("DamageMedallion").transform.parent;
            foreach (string id in new[] { "Power", "OpeningStrike", "Empowered" })
            {
                var icon = (RectTransform)hud.Find(id + "/Icon");
                var badge = (RectTransform)icon.parent;
                Assert.LessOrEqual(icon.rect.height, badge.rect.height * .75f, id + " icon inside the gold bevel");
            }
            var sheet = InspectDamage();
            Assert.AreEqual(new Vector2(488, 627), ((RectTransform)sheet).sizeDelta);
            Assert.AreEqual(Image.Type.Sliced, sheet.Find("Frame/frame_rim").GetComponent<Image>().type);
            Assert.AreEqual(Image.Type.Tiled, sheet.Find("damage_dots").GetComponent<Image>().type);
            Assert.IsFalse(sheet.GetComponent<CanvasGroup>().blocksRaycasts);
            Assert.IsNotNull(GameObject.Find("DamageValue/DamageFocus"));
            foreach (var row in new[] { ("Base", "2"), ("Weapon", "+2"), ("Path", "+1"), ("Swing", "+1"),
                ("Charge", "+1"), ("Rune", "+2"), ("Strike", "+3"), ("Potion", "+2"), ("Edge", "+1"), ("Total", "15") })
            {
                Assert.AreEqual(row.Item2, TalentLabel(sheet, row.Item1 + "Value"));
            }
            Assert.IsTrue((bool)Read(skills, "Charged"));
            Assert.AreEqual(1, Read(build, "StrikeRunes"));
            Assert.AreEqual(3, Read(build, "EmpoweredTurns"));
            yield return Snapshot("damage-breakdown");
            LeaveDamage();
            Tap(Cell(enemy));
            yield return Ready();
            Assert.AreEqual(20, Read(enemy, "XP"));
            Assert.IsFalse((bool)Read(skills, "Charged"));
            Assert.AreEqual(0, Read(build, "StrikeRunes"));
            sheet = InspectDamage();
            Assert.AreEqual("1", TalentLabel(sheet, "TotalValue"));
            Assert.IsNull(sheet.Find("Weapon"));
            Assert.IsNull(sheet.Find("Potion"));
            LeaveDamage();
        }

        [UnityTest]
        public IEnumerator DamageMedallionFollowsTheAxeAndSpendsOnlyOnHit()
        {
            yield return LoadDamageHero(@"{""Stage5"":1,""FirstBlood"":1}", false);
            CheckDamage("Удар", 1);
            var build = Read(Hero, "Build");
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Thrower"));
            Call(build, "UpgradeDamage");
            Call(build, "TryStoreRune", Enum.Parse(GameType("FloorObject"), "Power"));
            Call(build, "Descend", false, Enum.Parse(GameType("FloorBonus"), "Strike"));
            Call(Hero, "RefreshStatus");
            CheckDamage("Удар", 7);
            Assert.IsNull(InspectDamage().Find("Path"));
            LeaveDamage();
            Click("RangeAttack");
            CheckDamage("Бросок", 9);
            Click("Meele attack");
            CheckDamage("Удар", 7);
            Click("RangeAttack");
            Assert.AreEqual(1, Read(build, "StrikeRunes"));
            Assert.AreEqual("Strike", Read(build, "Bonus").ToString());
            yield return Snapshot("damage-throw");
            Tap(Cell(Enemies[0]));
            yield return Ready();
            Assert.IsEmpty(Enemies);
            Assert.AreEqual(0, Read(build, "StrikeRunes"));
            Assert.AreEqual("None", Read(build, "Bonus").ToString());
            CheckDamage("Кулак", 1);
            yield return DescendWithoutCards();
            CheckDamage("Удар", 2);
            Call(build, "Descend", true, Enum.Parse(GameType("FloorBonus"), "None"));
            Click("Meele attack");
            CheckDamage("Удар", 6);
            Click("RangeAttack");
            CheckDamage("Бросок", 9);
        }

        [UnityTest]
        public IEnumerator DamageMedallionDistinguishesAimedShotFromKnife()
        {
            yield return LoadDamageHero(@"{""Kill10Range"":10,""FirstBlood"":1,""ArcherKnife"":5}", true);
            CheckDamage("Выстрел", 2);
            var slot = GameObject.Find("WeaponSocket");
            Assert.AreEqual("Простой лук", TalentLabel(HoverSheet(slot, "WeaponHint"), "Name"));
            ExecuteEvents.Execute(slot, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
            var build = Read(Hero, "Build");
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Sniper"));
            Call(build, "UpgradeDamage");
            Call(build, "TryStoreRune", Enum.Parse(GameType("FloorObject"), "Power"));
            Call(build, "TryStoreRune", Enum.Parse(GameType("FloorObject"), "Shield"));
            Call(build, "Descend", false, Enum.Parse(GameType("FloorBonus"), "Strike"));
            Click("SkipCycle");
            yield return Ready();
            Click("Meele attack");
            CheckDamage("Нож", 6);
            var sheet = InspectDamage();
            Assert.AreEqual("6", TalentLabel(sheet, "TotalValue"));
            Assert.IsNull(sheet.Find("Path"));
            Assert.IsNull(sheet.Find("Aim"));
            Assert.IsNull(sheet.Find("Edge"));
            Click("RangeAttack");
            CheckDamage("Выстрел", 13);
            sheet = GameObject.Find("DamageBreakdown").transform;
            Assert.AreEqual("+4", TalentLabel(sheet, "AimValue"));
            Assert.AreEqual("13", TalentLabel(sheet, "TotalValue"));
            LeaveDamage();
            Assert.AreEqual(5, Read(build, "Arrows"));
            Assert.AreEqual(true, Read(build, "IsAiming"));
            yield return Snapshot("damage-aim");
            Tap(Cell(Enemies[0]));
            yield return Ready();
            Assert.IsEmpty(Enemies);
            Assert.AreEqual(4, Read(build, "Arrows"));
            CheckDamage("Выстрел", 4);
            for (int i = 0; i < 4; i++)
            {
                Call(build, "TryShoot", 0);
            }
            Call(Hero, "RefreshStatus");
            CheckDamage("Нож", 1);
            GameObject.Find("Meele attack").SetActive(false);
            Call(Hero, "RefreshStatus");
            CheckDamage("Выстрел", 0);
            Assert.IsNotNull(InspectDamage().Find("Empty"));
            LeaveDamage();
        }
    }
}
#endif
