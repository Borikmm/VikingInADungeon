#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private IEnumerator LoadField(string id)
        {
            yield return OpenDeveloperPanel();
            PressVisibleButton("DevLate");
            yield return null;
            PressVisibleButton(id);
            yield return Loaded("SampleScene");
            yield return Ready();
        }

        private static void PlaceForField(object cell)
        {
            Call(Map, "MoveToCell", Cell(Hero), cell, Hero.gameObject);
            Call(Presenter, "ChangePlayerPos", ((int)Read(cell, "X"), (int)Read(cell, "Y")));
        }

        private static object FieldCall(string name, params object[] args) =>
            GameType("FieldEvents").GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, args);

        [UnityTest]
        public IEnumerator FieldPushAndBarrelConsumeOnlyConfirmedTargets()
        {
            yield return OpenRouteBoard();
            var field = Read(Map, "Events");
            var skills = Read(Read(Hero, "Build"), "Skills");
            var push = Enum.Parse(GameType("Feat"), "Push");
            var barrel = Enum.Parse(GameType("Feat"), "Barrel");
            Assert.AreEqual(true, Call(skills, "Learn", push));
            Assert.AreEqual(true, Call(skills, "Learn", barrel));
            Call(Hero, "RefreshStatus");
            yield return null; // Register the new buttons with the canvas raycaster.
            var enemy = (Component)Enemies[0];
            PutWarrior(enemy, 1);
            var hp = Read(Hero, "XP");
            var foe = Read(enemy, "XP");

            PressVisibleButton("Push");
            Assert.AreEqual(true, Read(field, "Aiming"));
            Tap(Cell(Hero));
            Assert.AreEqual(false, Read(field, "Aiming"));
            Assert.AreEqual(true, Call(skills, "Ready", push));
            PressVisibleButton("Push");
            Tap(Cell(enemy));
            AssertReserved(enemy, 2);
            yield return Ready();
            Assert.AreEqual(false, Call(skills, "Ready", push));
            Assert.AreEqual(foe, Read(enemy, "XP"), "First push moves without damage");
            Assert.AreEqual(hp, Read(Hero, "XP"), "Advancing after a push is a full enemy turn");

            PutWarrior(enemy, 3);
            var cask = RouteCell(3, 1);
            Call(field, "PlaceBarrel", cask);
            Assert.IsFalse(CanPress("Barrel"));
            Tap(cask);
            Assert.AreEqual(true, Read(cask, "IsBlocked"));
            Assert.AreEqual(true, Call(skills, "Ready", barrel));
            Click("Meele attack");
            yield return Until(() => GameObject.Find("Hint.Barrel"), "barrel melee prompt");
            yield return Snapshot("barrel-strike");
            Tap(cask);
            yield return Ready();
            Assert.AreEqual(false, Call(skills, "Ready", barrel));
            Assert.IsEmpty(Enemies);
        }

        [UnityTest]
        public IEnumerator FieldForgeRequiresApproachAndOneConfirmedExchange()
        {
            yield return LoadField("DevForge");
            var field = Read(Map, "Events");
            var forge = Read(field, "_forge");
            var build = Read(Hero, "Build");
            Assert.IsNotNull(forge);
            Assert.AreEqual(true, Read(forge, "Fixture"));
            Assert.AreEqual(false, Read(forge, "CanHeroEnter"));
            Assert.AreEqual(2, Read(build, "StrikeRunes"));
            if (HexDistance(forge, Cell(Hero)) > 1)
            {
                Tap(forge);
                Assert.IsNull(GameObject.Find("RuneChoice"));
            }
            yield return ClearWave();
            var near = LandscapeCells().First(c => (bool)Read(c, "CanHeroEnter") &&
                HexDistance(c, forge) == 1);
            PlaceForField(near);
            Tap(forge);
            yield return Until(() => CanPress("Rune 1"), "power to shield");
            Assert.IsFalse(CanPress("Rune 2"));
            yield return Snapshot("field-forge");
            PressVisibleButton("RuneChoice/Cancel");
            yield return Until(() => !GameObject.Find("RuneChoice"), "cancel trade");
            Assert.AreEqual(2, Read(build, "StrikeRunes"));
            Assert.AreEqual(false, Read(field, "_exchanged"));
            Tap(forge);
            yield return Until(() => CanPress("Rune 1"), "reopen forge");
            PressVisibleButton("Rune 1");
            yield return Until(() => !GameObject.Find("RuneChoice"), "confirm trade");
            Assert.AreEqual(0, Read(build, "StrikeRunes"));
            Assert.AreEqual(1, Read(build, "ShieldRunes"));
            Assert.AreEqual(true, Read(field, "_exchanged"));
            Tap(forge);
            Assert.IsNull(GameObject.Find("RuneChoice"));
        }

        [UnityTest]
        public IEnumerator FieldPairSharesOnePickupAndIceOnlyArmsWhenLeaving()
        {
            yield return LoadField("DevField");
            var field = Read(Map, "Events");
            var build = Read(Hero, "Build");
            var items = LandscapeCells().Select(c => Read(c, "Pickup"))
                .Where(item => item != null && (bool)Read(item, "Linked")).ToArray();
            Assert.AreEqual(2, items.Length);
            var red = items.Single(item => Read(item, "Kind").ToString() == "Power");
            var blue = items.Single(item => Read(item, "Kind").ToString() == "Shield");
            Assert.IsTrue(CanPress("Push"));
            Assert.IsFalse(CanPress("Barrel"));
            Assert.IsNotNull(GameObject.Find("FieldBarrel"));
            var danger = (IList)Read(field, "_danger");
            Assert.That(danger.Count, Is.InRange(1, 6));
            for (int i = 1; i < danger.Count; i++)
            {
                Assert.IsTrue(danger.Cast<object>().Take(i).Any(c => HexDistance(danger[i], c) == 1));
            }
            Assert.IsTrue(danger.Cast<object>().All(c => (Color)Read(c, "ColorNow") == Color.red));
            yield return Snapshot("field-relics");

            var power = Enum.Parse(GameType("FloorObject"), "Power");
            Assert.AreEqual(true, Call(build, "TryStoreRune", power));
            Assert.AreEqual(true, Call(build, "TryStoreRune", power));
            Assert.AreEqual(false, Call(red, "Collect", true), "full power should leave partner available");
            Assert.AreEqual(true, Read(blue, "Available"));
            Assert.AreEqual(true, Call(blue, "Collect", true));
            Assert.AreEqual(false, Call(red, "Collect", true));
            Assert.AreEqual(1, Read(build, "ShieldRunes"));
            Assert.AreEqual(2, Read(build, "StrikeRunes"));

            var ice = Read(field, "_ice");
            var horn = Read(field, "_horn");
            Assert.AreEqual(false, Read(ice, "CanEnemyEnter"));
            Assert.AreEqual(true, Read(horn, "CanEnemyEnter"));
            PlaceForField(ice);
            FieldCall("AfterTurnAsync", Map);
            Assert.AreSame(ice, Read(field, "_ice"));
            Assert.AreEqual(true, Read(ice, "AvoidIce"));
            PlaceForField(horn);
            Assert.AreEqual(false, Read(ice, "AvoidIce"));
            Assert.AreEqual(true, Read(ice, "CanEnemyEnter"));
            FieldCall("AfterStepAsync", Hero);
            Assert.AreEqual(true, Read(field, "_sounded"));
            Assert.IsNull(Read(field, "_horn"));
            FieldCall("AfterTurnAsync", Map);
            Assert.AreEqual(false, Read(field, "_sounded"));
            Assert.IsNull(Read(field, "_ice"));
            Assert.AreEqual(Read(ice, "DefaultColor"), Read(ice, "ColorNow"));
        }
    }
}
#endif
