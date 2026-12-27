#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        private static object Battle(string method, params object[] args) =>
            GameType("BattleSkills").GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, args);

        private static object Train(string feat, int count = 1)
        {
            var skills = Read(Read(Hero, "Build"), "Skills");
            for (int i = 0; i < count; i++)
            {
                Assert.IsTrue((bool)Call(skills, "Learn", Enum.Parse(GameType("Feat"), feat)), feat);
            }
            return skills;
        }

        [UnityTest]
        public IEnumerator RollReachesOnlyTheFirstOpenCellBehindContiguousEnemies()
        {
            yield return OpenRouteBoard();
            PutWarrior((Component)Enemies[0], 1);
            SpawnWarrior(3, 2);
            yield return null;
            Train("Roll");
            Tap(Cell(Hero));
            Assert.IsFalse(((IList)Read(Presenter, "GreenCells")).Contains(RouteCell(3, 3)));
            Train("Roll");
            Tap(Cell(Hero));
            Assert.Contains(RouteCell(3, 3), (IList)Read(Presenter, "GreenCells"));
            Assert.IsFalse(((IList)Read(Presenter, "GreenCells")).Contains(RouteCell(3, 4)));
            yield return Until(() => GameObject.Find("Hint.Roll"), "roll marker");
            yield return null;
            var marker = GameObject.Find("Hint.Roll");
            var point = RectTransformUtility.WorldToScreenPoint(Camera.main, marker.transform.position);
            Assert.That(point.x, Is.InRange(0f, (float)Screen.width));
            Assert.That(point.y, Is.InRange(0f, (float)Screen.height));
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Assert.AreSame(marker, hits[0].gameObject);
            ExecuteEvents.Execute(marker, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(marker, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
            var info = GameObject.Find("TalentInfo").transform;
            CheckForgeDescription(info);
            Assert.IsTrue(info.GetComponent<CanvasGroup>().blocksRaycasts);
            Assert.IsNotNull(info.Find("Close"));
            StringAssert.Contains("Перекат", TalentLabel(info, "Name"));
            yield return Snapshot("roll-info");
            ExecuteEvents.Execute(marker, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            Tap(RouteCell(3, 3));
            yield return Ready();
            Assert.AreSame(RouteCell(3, 3), Cell(Hero));
        }

        [UnityTest]
        public IEnumerator ChargeAndWallShareOneHitCardAndLoseOnlyTheCharge()
        {
            yield return OpenRouteBoard();
            var target = (Component)Enemies[0];
            PutWarrior(target, 1);
            Call(RouteCell(3, 2), "MakeRock");
            var skills = Train("Charge");
            Train("Wall");
            Call(Read(Hero, "Build"), "AddArmor", 1);
            Damage(Hero, 1);
            Assert.IsTrue((bool)Read(skills, "Charged"));
            target.GetType().GetField("_xp", Members).SetValue(target, 10);
            Click("Meele attack");
            yield return Until(() => GameObject.Find("Hint.Charge") && GameObject.Find("Hint.Wall"), "two previews");
            CheckDamage("Удар", 2);
            yield return Snapshot("wall-charge");
            var power = Call(Read(Hero, "Build"), "Attack", 1, true);
            Assert.AreEqual(2, power);
            Battle("Attack", Hero, target, power, false, false, false);
            Assert.AreEqual(6, Read(target, "XP"));
            var hit = ((Component)RouteCell(3, 1)).transform.Find("TalentHit");
            Assert.IsNotNull(hit.Find("Wall"));
            Assert.IsNotNull(hit.Find("Charge"));
            Assert.AreEqual("−4", Read(hit.Find("Number").GetComponent("TextMeshPro"), "text"));
            Assert.IsFalse((bool)Read(skills, "Charged"));
            yield return new WaitForSeconds(.3f);
            Battle("Attack", Hero, target, 1, false, false, false);
            Assert.AreEqual(3, Read(target, "XP"));
            yield return new WaitForSeconds(.4f);
        }

        [UnityTest]
        public IEnumerator SplitAndChaseOfferOneStepAndNoSecondAttack()
        {
            yield return OpenRouteBoard();
            var target = (Component)Enemies[0];
            PutWarrior(target, 1);
            var second = SpawnWarrior(3, 2);
            yield return null;
            second.GetType().GetField("_xp", Members).SetValue(second, 8);
            var skills = Train("Split");
            Train("Chase");
            Call(Read(Hero, "Build"), "UpgradeDamage");
            Call(Read(Hero, "Build"), "UpgradeDamage");
            Click("Meele attack");
            Tap(RouteCell(3, 1));
            yield return Ready();
            Assert.AreEqual(6, Read(second, "XP"));
            Assert.AreSame(RouteCell(3, 2), Cell(second));
            Assert.IsTrue((bool)Read(skills, "BonusStep"));
            Assert.IsFalse((bool)Read(Hero, "CanUseItem"));
            Tap(Cell(Hero));
            yield return Ready();
            Assert.IsFalse((bool)Read(skills, "BonusStep"));
            Assert.AreSame(RouteCell(3, 1), Cell(second));
        }

        [UnityTest]
        public IEnumerator ShieldAndLastWardTriggerDistinctRepliesAndDent()
        {
            yield return OpenRouteBoard();
            var target = (Component)Enemies[0];
            PutWarrior(target, 1);
            target.GetType().GetField("_xp", Members).SetValue(target, 12);
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            Train("Thorns");
            Train("Chime");
            Train("Dent");
            var build = Read(Hero, "Build");
            int health = (int)Read(Hero, "XP");
            var hit = Hero.GetType().GetMethod("GetDamage", new[] { typeof(int), GameType("BaseEntity") });
            hit.Invoke(Hero, new object[] { 1, target });
            yield return new WaitForSeconds(.45f);
            Assert.AreEqual(11, Read(target, "XP"));
            Assert.IsTrue((bool)Read(target, "Dented"));
            Call(build, "AddArmor", 1);
            hit.Invoke(Hero, new object[] { 1, target });
            yield return new WaitForSeconds(.45f);
            Assert.AreEqual(10, Read(target, "XP"));
            Assert.AreEqual(health, Read(Hero, "XP"));
            Battle("Attack", Hero, target, 1, false, false, false);
            Assert.AreEqual(8, Read(target, "XP"));
            Assert.IsFalse((bool)Read(target, "Dented"));
            yield return new WaitForSeconds(.3f);
        }

        [UnityTest]
        public IEnumerator ReturnHitWaitsForATargetAndChoosesTheClosestToTheHero()
        {
            yield return OpenRouteBoard();
            var far = (Component)Enemies[0];
            PutWarrior(far, 5);
            var skills = Train("ReturnHit");
            var feat = Enum.Parse(GameType("Feat"), "ReturnHit");
            Battle("Returning", Hero, RouteCell(3, 3));
            Assert.AreEqual(1, Call(skills, "Remaining", feat));
            PutWarrior(far, 3);
            var near = SpawnWarrior(3, 1);
            yield return null;
            near.GetType().GetField("_xp", Members).SetValue(near, 3);
            int distant = (int)Read(far, "XP");
            Battle("Returning", Hero, RouteCell(3, 3));
            Assert.AreEqual(2, Read(near, "XP"));
            Assert.AreEqual(distant, Read(far, "XP"));
            Assert.AreEqual(0, Call(skills, "Remaining", feat));
            yield return new WaitForSeconds(.25f);
        }

        [UnityTest]
        public IEnumerator BounceHitsOneNeighborOffTheFlightLineAndSpendsOnlyOnContact()
        {
            yield return OpenRouteBoard();
            var target = (Component)Enemies[0];
            PutWarrior(target, 2);
            target.GetType().GetField("_xp", Members).SetValue(target, 9);
            var skills = Train("Bounce");
            var feat = Enum.Parse(GameType("Feat"), "Bounce");
            Battle("Attack", Hero, target, 1, true, false, false);
            Assert.AreEqual(2, Call(skills, "Remaining", feat));
            yield return new WaitForSeconds(.4f);

            var left = SpawnWarrior(2, 2);
            yield return null;
            left.GetType().GetField("_xp", Members).SetValue(left, 5);
            Battle("Attack", Hero, target, 1, true, false, false);
            Assert.AreEqual(4, Read(left, "XP"));
            Assert.AreEqual(7, Read(target, "XP"));
            Assert.AreEqual(1, Call(skills, "Remaining", feat));
            yield return new WaitForSeconds(.4f);

            PutWarrior(target, 5);
            var right = SpawnWarrior(4, 2);
            yield return null;
            right.GetType().GetField("_xp", Members).SetValue(right, 4);
            Battle("ThrownCrate", Hero, RouteCell(3, 2));
            int a = (int)Read(left, "XP");
            int b = (int)Read(right, "XP");
            Assert.AreEqual(7, a + b);
            Assert.AreEqual(4, Mathf.Max(a, b));
            Assert.AreEqual(7, Read(target, "XP"));
            Assert.AreEqual(0, Call(skills, "Remaining", feat));
            yield return new WaitForSeconds(.4f);
        }

        [UnityTest]
        public IEnumerator ImprovedPinStopsBothMovesWithoutStoppingMelee()
        {
            yield return OpenRouteBoard();
            var target = (Component)Enemies[0];
            PutWarrior(target, 2);
            var second = SpawnWarrior(3, 1);
            yield return null;
            Train("Pin", 2);
            target.GetType().GetField("_xp", Members).SetValue(target, 5);
            Battle("Attack", Hero, target, 1, true, false, false);
            Assert.IsTrue((bool)Read(target, "Rooted"));
            Assert.IsTrue((bool)Read(second, "Rooted"));
            int hp = (int)Read(Hero, "XP");
            Call(Find("MainGameLoopMechanic"), "NewIter");
            yield return Ready();
            Assert.AreEqual(hp - 1, Read(Hero, "XP"));
            Assert.AreSame(RouteCell(3, 2), Cell(target));
            Assert.IsFalse((bool)Read(second, "Rooted"));
        }
    }
}
#endif
