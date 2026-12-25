#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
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
                Assert.IsFalse(label.raycastTarget, label.name);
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
            Click("RangeAttack");
            CheckDamage("Выстрел", 13);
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
        }
    }
}
#endif
