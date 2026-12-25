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
            foreach (var label in disc.GetComponentsInChildren<Graphic>())
            {
                Assert.AreEqual(label.name == "DamageValue", label.raycastTarget, label.name);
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
                _ => "Arsenal0"
            };
            Assert.AreEqual(expected, symbol.sprite.name);
            Assert.AreEqual(action == "Бросок", disc.transform.Find("ThrowPreview").GetComponent<Image>().enabled);
            Assert.AreEqual(amount > 0 ? amount.ToString() : "—", Caption("DamageValue"));
        }

        private IEnumerator LoadDamageHero(string achievements, bool archer)
        {
            Directory.CreateDirectory(_profile);
            File.WriteAllText(Path.Combine(_profile, "gameInfo.json"), @"{""newGame"":false,""guide.SkipBasics"":true}");
            File.WriteAllText(Path.Combine(_profile, "achievements.json"), achievements);
            SceneManager.LoadScene("Menu");
            yield return Loaded("Menu");
            if (archer)
            {
                Rescue(1);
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

        private static Transform InspectDamage(string target = "DamageValue")
        {
            Canvas.ForceUpdateCanvases();
            var area = (RectTransform)GameObject.Find(target).transform;
            var canvas = area.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(camera, area.TransformPoint(area.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits);
            Assert.AreSame(area.gameObject, hits[0].gameObject);
            ExecuteEvents.Execute(area.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
            Canvas.ForceUpdateCanvases();
            var sheet = GameObject.Find("DamageBreakdown");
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
            CheckDamage("Удар", 8);
            Click("RangeAttack");
            CheckDamage("Бросок", 9);
            Click("Meele attack");
            CheckDamage("Удар", 8);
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
            CheckDamage("Удар", 3);
            Call(build, "Descend", true, Enum.Parse(GameType("FloorBonus"), "None"));
            Click("Meele attack");
            CheckDamage("Удар", 7);
            Click("RangeAttack");
            CheckDamage("Бросок", 9);
        }

        [UnityTest]
        public IEnumerator DamageMedallionDistinguishesAimedShotFromKnife()
        {
            yield return LoadDamageHero(@"{""Kill10Range"":10,""FirstBlood"":1,""ArcherKnife"":5}", true);
            CheckDamage("Выстрел", 2);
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
