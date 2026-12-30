#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator AxeOpensCrateWithoutUsingPowerAndStepCollectsBoth()
        {
            yield return LoadDamageHero(@"{""Stage4"":1,""FirstBlood"":1}", false);
            yield return ClearWave();
            yield return DescendWithoutCards();
            yield return ClearWave();
            var build = Read(Hero, "Build");
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Thrower"));
            Call(build, "TryStoreRune", Enum.Parse(GameType("FloorObject"), "Power"));
            var box = LandscapeCells().Single(c => (bool)Read(c, "HasCrate"));
            Click("RangeAttack");
            CollectionAssert.Contains((IList)Read(Presenter, "GreenCells"), box);
            CheckDamage("Бросок", 5);
            yield return Snapshot("throw-crate");
            Tap(box);
            yield return Ready();
            Assert.AreEqual(false, Read(box, "HasCrate"));
            Assert.IsNotNull(Read(box, "Pickup"));
            Assert.AreEqual(1, Read(build, "StrikeRunes"));
            var thrown = box.GetComponentInChildren(GameType("AxeThrow")).GetComponent<SpriteRenderer>();
            Assert.Greater(thrown.sortingOrder, Hero.transform.Find("Saga").GetComponent<SpriteRenderer>().sortingOrder);
            CheckDamage("Кулак", 1);
            yield return Snapshot("axe-and-rune");
            int drop = (int)Read(box, "Number");
            yield return ReopenTurn(true);
            build = Read(Hero, "Build");
            box = (Component)Call(Map, "GetCellWithNumber", drop);
            Assert.IsNotNull(Read(box, "Pickup"));
            var restored = box.GetComponentInChildren(GameType("AxeThrow")).GetComponent<SpriteRenderer>();
            Assert.Greater(restored.sortingOrder, Hero.transform.Find("Saga").GetComponent<SpriteRenderer>().sortingOrder);
            Assert.AreEqual(false, Read(Read(Hero, "Model"), "IsHaveWeapon"));
            CheckDamage("Кулак", 1);
            Tap(Cell(Hero));
            Tap(box);
            yield return Ready();
            Assert.AreSame(box, Cell(Hero));
            Assert.IsNull(Read(box, "Pickup"));
            Assert.AreEqual(2, (int)Read(build, "StrikeRunes") + (int)Read(build, "ShieldRunes"));
            Assert.AreEqual(true, Read(Read(Hero, "Model"), "IsHaveWeapon"));
            CheckStarterGrip("Thrower");
            CheckDamage("Удар", 3);
        }

        [UnityTest]
        public IEnumerator GuardianRecoversOnlyByReachingHisOwnShieldOrDescending()
        {
            yield return LoadDamageHero(@"{""Stage4"":1,""FirstBlood"":1}", false);
            yield return ClearWave();
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            var build = Read(Hero, "Build");
            var health = (int)Read(Hero, "XP");
            var sprite = Hero.transform.Find("Saga").GetComponent<SpriteRenderer>();
            var armed = sprite.sprite;
            Damage(Hero, 1);
            Assert.AreEqual(health, Read(Hero, "XP"));
            Assert.AreEqual(0, Read(build, "ArmorPoints"));
            Assert.AreNotSame(armed, sprite.sprite);
            var landing = LandscapeCells().Single(c => Read(c, "DroppedShield") != null);
            Assert.That(HexDistance(Cell(Hero), landing), Is.InRange(1, 2));
            Assert.AreEqual(true, Read(landing, "CanEnemyEnter"), "Only Lure II blocks a walkable tile");
            Assert.AreEqual(true, Read(landing, "CanHeroEnter"));
            Assert.IsNull(Read(landing, "Pickup"));
            Assert.AreEqual(false, Call(Map, "IsExit", landing));
            yield return new WaitForSeconds(.46f);
            yield return Snapshot("dropped-shield");
            int shieldCell = (int)Read(landing, "Number");
            yield return ReopenTurn();
            sprite = Hero.transform.Find("Saga").GetComponent<SpriteRenderer>();
            build = Read(Hero, "Build");
            landing = LandscapeCells().Single(c => Read(c, "DroppedShield") != null);
            Assert.AreEqual(shieldCell, Read(landing, "Number"));
            Assert.AreEqual(0, Read(build, "ArmorPoints"));
            Damage(Hero, 1);
            Assert.AreEqual(health - 1, Read(Hero, "XP"));
            for (int i = 0; i < 2 && !ReferenceEquals(Cell(Hero), landing); i++)
            {
                Tap(Cell(Hero));
                var step = Call(Presenter, "NextStepToward", Cell(Hero), landing);
                CollectionAssert.Contains((IList)Read(Presenter, "GreenCells"), step);
                Tap(step);
                yield return Ready();
            }
            Assert.AreSame(landing, Cell(Hero));
            Assert.AreSame(armed, sprite.sprite);
            Assert.IsNull(Read(landing, "DroppedShield"));
            Assert.AreEqual(1, Read(build, "ArmorPoints"));
            Damage(Hero, 2);
            Assert.AreEqual(health - 2, Read(Hero, "XP"));
            Assert.AreEqual(0, Read(build, "ArmorPoints"));
            yield return DescendWithoutCards();
            Assert.IsFalse(Find("GuardianShield"));
            Assert.AreEqual(1, Read(build, "ArmorPoints"));
            Assert.AreSame(armed, sprite.sprite);
        }
    }
}
#endif
