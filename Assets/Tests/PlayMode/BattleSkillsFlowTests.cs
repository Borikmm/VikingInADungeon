#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using System.Linq;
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
        public IEnumerator BattleCryPullsNearestWithoutSpendingATurnAndStunsOnlyThoseMoved()
        {
            yield return OpenRouteBoard();
            var far = (Component)Enemies[0];
            PutWarrior(far, 3);
            var near = SpawnWarrior(3, 2);
            var adjacent = SpawnWarrior(2, 0);
            yield return null;
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Berserker"));
            var build = Read(Hero, "Build");
            var attack = Enum.Parse(GameType("PathTalent"), "Attack");
            for (int i = 0; i < 4; i++) Call(build, "Upgrade", attack);
            Call(Hero, "NextStage", false);
            var hp = Read(Hero, "XP");
            var steps = Read(build, "Steps");
            Click("BattleCry");
            yield return Until(() => (bool)Read(build, "CrySpent") && !(bool)Read(Hero, "IsBusy"), "cry completed");
            foreach (var target in new[] { near, far })
            {
                Assert.AreEqual(1, HexDistance(Cell(Hero), Cell(target)));
                Assert.AreSame(target, Read(Cell(target), "EntityInside"));
                Assert.AreEqual(true, Read(target, "Stunned"));
            }
            Assert.AreSame(RouteCell(2, 0), Cell(adjacent));
            Assert.AreEqual(false, Read(adjacent, "Stunned"));
            Assert.AreEqual(hp, Read(Hero, "XP"));
            Assert.AreEqual(steps, Read(build, "Steps"));
            Assert.AreEqual(true, Read(Hero, "CanAction"));
            Assert.AreEqual(false, Read(build, "CanCry"));
            Call(Hero, "NextStage", false);
            Assert.AreEqual(true, Read(build, "CanCry"));
        }

        [UnityTest]
        public IEnumerator PressFourRepeatsSurvivingFirstTargetsDamageAfterSecondDies()
        {
            yield return OpenRouteBoard();
            var first = (Component)Enemies[0];
            PutWarrior(first, 1);
            SpawnWarrior(2, 0);
            yield return null;
            first.GetType().GetField("_xp", Members).SetValue(first, 20);
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Berserker"));
            var build = Read(Hero, "Build");
            for (int i = 0; i < 3; i++) Call(build, "UpgradeDamage");
            Train("Press", 4);
            Click("Meele attack");
            Tap(Cell(first));
            yield return Ready();
            Assert.AreEqual(10, Read(first, "XP"), "5 from axe, then 5 from Press IV");
            Assert.AreEqual(1, Enemies.Count);
        }

        [UnityTest]
        public IEnumerator GatherThreeOpensAllNearbyCratesAndCollectsTheirRunesForOneCharge()
        {
            yield return OpenRouteBoard();
            // The empty test board is floor one. In a real run Gather is offered after floor nine.
            var progress = Find("AchievementsManager");
            Call(progress, "AddProgress", "FirstBlood", 1f);
            yield return ReadDiscoveries("Пропуск хода");
            Call(progress, "AddProgress", "BreakCrate", 1f);
            yield return ReadDiscoveries("Руна удара", "Руна щита");
            Assert.AreEqual(true, Call(progress, "CheckReward", "Loot"));
            PutWarrior((Component)Enemies[0], 7);
            var skills = Train("Gather", 3);
            var build = Read(Hero, "Build");
            for (int y = 2; y <= 4; y++)
            {
                var cell = RouteCell(3, y);
                var item = new GameObject("Crate").AddComponent(GameType("FloorPickup"));
                item.transform.SetParent(((Component)cell).transform, false);
                Call(item, "Init", cell, Hero, Enum.Parse(GameType("FloorObject"), "Crate"));
                Call(cell, "SetObjectInside", item.gameObject);
            }
            Tap(Cell(Hero));
            Tap(RouteCell(3, 1));
            yield return Ready();
            Assert.AreSame(RouteCell(3, 1), Cell(Hero));
            Assert.IsNull(Read(RouteCell(3, 2), "Pickup"));
            Assert.IsNull(Read(RouteCell(3, 3), "Pickup"));
            Assert.AreEqual(true, Read(RouteCell(3, 4), "HasCrate"));
            Assert.AreEqual(2, (int)Read(build, "StrikeRunes") + (int)Read(build, "ShieldRunes"));
            Assert.AreEqual(2, Call(skills, "Remaining", Enum.Parse(GameType("Feat"), "Gather")));
        }

        [UnityTest]
        public IEnumerator WallThreeCountsSideObstaclesOnlyOnce()
        {
            yield return OpenRouteBoard();
            var target = (Component)Enemies[0];
            PutWarrior(target, 1);
            var cell = Cell(target);
            Call(RouteCell(2, 1), "MakeRock");
            Call(RouteCell(4, 1), "MakeRock");
            Train("Wall", 2);
            Assert.AreEqual(false, Battle("WallBonus", Hero, cell, RouteCell(3, 2)));
            Train("Wall");
            Assert.AreEqual(true, Battle("WallBonus", Hero, cell, RouteCell(3, 2)));
            target.GetType().GetField("_xp", Members).SetValue(target, 20);
            Battle("Attack", Hero, target, 5, false, false, false, false);
            Assert.AreEqual(11, Read(target, "XP"));
            yield return new WaitForSeconds(.4f);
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

        private static Component SpawnRanged(string type, int x, int y)
        {
            var signature = new[] { GameType("EnemyType"), typeof(int), typeof(int) };
            Map.GetType().GetMethod("SpawnEnemyOnCell", signature).Invoke(Map,
                new[] { Enum.Parse(signature[0], type), x, y });
            return (Component)Read(RouteCell(x, y), "EntityInside");
        }

        [UnityTest]
        public IEnumerator RollStunsAllAdjacentShootersForOneResponse()
        {
            yield return OpenRouteBoard();
            PutWarrior((Component)Enemies[0], 5);
            var archer = SpawnRanged("archer", 3, 1);
            var mage = SpawnRanged("mag", 2, 3);
            var skills = Train("Roll", 2);
            Train("Disarm");
            Call(Hero, "PlusMaxXP", 8);
            int hp = (int)Read(Hero, "XP");
            yield return null;
            Tap(Cell(Hero));
            Tap(RouteCell(3, 2));
            yield return Ready();
            Assert.AreSame(RouteCell(3, 2), Cell(Hero));
            Assert.AreEqual(hp, Read(Hero, "XP"));
            Assert.AreEqual(1, Call(skills, "Remaining", Enum.Parse(GameType("Feat"), "Roll")));
            Assert.AreEqual(1, Call(skills, "Remaining", Enum.Parse(GameType("Feat"), "Disarm")));
            foreach (var enemy in new[] { archer, mage })
            {
                Assert.AreEqual(false, Read(enemy, "Silenced"));
                Assert.AreEqual(false, Read(enemy, "Stunned"));
            }
            Call(Find("MainGameLoopMechanic"), "NewIter");
            yield return Ready();
            Assert.AreEqual(hp - (int)Read(archer, "Damage") - (int)Read(mage, "Damage"), Read(Hero, "XP"));
        }

        [UnityTest]
        public IEnumerator GiantAndHungerGrowAfterBothTargetsOfASwing()
        {
            yield return OpenRouteBoard();
            var first = (Component)Enemies[0];
            PutWarrior(first, 1);
            SpawnWarrior(2, 0);
            yield return null;
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Berserker"));
            var skills = Train("Hunger");
            for (int i = 0; i < 14; i++) Call(skills, "RecordKill");
            Train("Giant");
            for (int i = 0; i < 9; i++) Call(skills, "RecordKill");
            Call(Hero, "RefreshStatus");
            var health = GameObject.Find("Learned-feat.Giant").transform;
            var damage = GameObject.Find("Learned-feat.Hunger").transform;
            Assert.AreEqual("1", TalentLabel(health, "Growth/Kills"));
            Assert.AreEqual("1", TalentLabel(damage, "Growth/Kills"));
            Assert.IsFalse(damage.Find("Remaining").gameObject.activeSelf);
            int max = (int)Read(Hero, "MaxHealth");
            ExecuteEvents.Execute(damage.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
            yield return Snapshot("growth-progress");
            var hint = GameObject.Find("TalentPreview").transform;
            StringAssert.Contains("1 враг", TalentLabel(hint, "Status"));
            ExecuteEvents.Execute(damage.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
            Click("Meele attack");
            Tap(Cell(first));
            yield return Ready();
            Assert.AreEqual(11, Read(skills, "GiantKills"));
            Assert.AreEqual(25, Read(skills, "HungerKills"));
            Assert.AreEqual(1, Read(skills, "HungerDamage"));
            Assert.AreEqual(max + 1, Read(Hero, "MaxHealth"));
            Assert.AreEqual(max + 1, Read(Hero, "XP"));
            Assert.AreEqual("9", TalentLabel(health, "Growth/Kills"));
            Assert.AreEqual("23", TalentLabel(damage, "Growth/Kills"));
            yield return Snapshot("growth-after-swing");
        }

        private static void DropTwoShields(object near, object far)
        {
            var build = Read(Hero, "Build");
            var cells = ((IDictionary)Read(Model, "NumberDictMapCells")).Values.Cast<object>();
            var reserved = cells.Where(c => (bool)Read(c, "Hollow") && c != near && c != far).ToList();
            var hollow = GameType("MapCell").GetField("Hollow");
            foreach (var cell in reserved) hollow.SetValue(cell, false);
            Damage(Hero, 1);
            Assert.AreEqual(1, Read(build, "ArmorPoints"));
            Damage(Hero, 1);
            Assert.AreEqual(0, Read(build, "ArmorPoints"));
            foreach (var cell in reserved) hollow.SetValue(cell, true);
            Assert.IsNotNull(Read(near, "DroppedShield"));
            Assert.IsNotNull(Read(far, "DroppedShield"));
        }

        [UnityTest]
        public IEnumerator LureStopsTwoActualProjectiles()
        {
            yield return OpenRouteBoard();
            PutWarrior((Component)Enemies[0], 5);
            var archer = SpawnRanged("archer", 5, 1);
            var mage = SpawnRanged("mag", 3, 2);
            yield return null;
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            var build = Read(Hero, "Build");
            Train("Lure");
            Call(build, "Upgrade", Enum.Parse(GameType("PathTalent"), "Support"));
            Call(Hero, "NextStage", false);
            var arrowShield = RouteCell(4, 1);
            var magicShield = RouteCell(3, 1);
            DropTwoShields(arrowShield, magicShield);
            Assert.AreEqual(true, Call(archer, "CanShootPlayer", Cell(archer), Cell(Hero)));
            Assert.AreEqual(true, Call(mage, "CanShootPlayer", Cell(mage), Cell(Hero)));
            int expected = (int)Read(Hero, "XP") - (int)Read(mage, "Damage");
            var loop = Find("MainGameLoopMechanic");
            Call(loop, "NewIter");
            yield return Ready();
            Assert.AreEqual(expected, Read(Hero, "XP"), "Rank I catches only arrows");
            Train("Lure");
            Call(loop, "NewIter");
            yield return Ready();
            Assert.AreEqual(expected, Read(Hero, "XP"), "Rank II also catches magic");
            Assert.IsNotNull(Read(arrowShield, "DroppedShield"));
            Assert.IsNotNull(Read(magicShield, "DroppedShield"));
        }

        [UnityTest]
        public IEnumerator LureDropsTwoShieldsAndInterceptsTheClosestShot()
        {
            yield return OpenRouteBoard();
            PutWarrior((Component)Enemies[0], 5);
            var archer = SpawnRanged("archer", 3, 3);
            var mage = SpawnRanged("mag", 3, 4);
            yield return null;
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            var build = Read(Hero, "Build");
            Train("Lure");
            Call(build, "Upgrade", Enum.Parse(GameType("PathTalent"), "Support"));
            Call(Hero, "NextStage", false);
            var near = RouteCell(3, 1);
            var far = RouteCell(3, 2);
            DropTwoShields(near, far);
            Assert.AreEqual(true, Read(near, "CanEnemyEnter"));
            object Catch(Component enemy) => GameType("GuardianShield")
                .GetMethod("Intercept", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { enemy, Cell(Hero) });
            Assert.AreSame(Read(far, "DroppedShield"), Catch(archer));
            Assert.IsNull(Catch(mage));
            Train("Lure");
            Assert.AreSame(Read(far, "DroppedShield"), Catch(mage));
            Assert.AreEqual(false, Read(near, "CanEnemyEnter"));
            Assert.AreEqual(false, Read(far, "CanEnemyEnter"));
            Call(Hero, "RefreshStatus");
            yield return ReopenTurn();
            yield return Ready();
            foreach (int y in new[] { 1, 2 })
            {
                Assert.IsNotNull(Read(RouteCell(3, y), "DroppedShield"));
                Assert.AreEqual(false, Read(RouteCell(3, y), "CanEnemyEnter"));
            }
        }

        [UnityTest]
        public IEnumerator CallRestoresTheWholeShieldAndActivatesSkin()
        {
            yield return OpenRouteBoard();
            PutWarrior((Component)Enemies[0], 5);
            var first = SpawnWarrior(2, 0);
            var second = SpawnWarrior(4, 0);
            yield return null;
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            var build = Read(Hero, "Build");
            var skills = Train("Call", 3);
            Train("Skin");
            Call(build, "Upgrade", Enum.Parse(GameType("PathTalent"), "Support"));
            Call(Hero, "NextStage", false);
            object Left() => Call(skills, "Remaining", Enum.Parse(GameType("Feat"), "Call"));
            Damage(first, 100);
            yield return Until(() => Enemies.Count == 2, "first kill");
            Assert.AreEqual(2, Left());
            for (int i = 0; i < 3; i++) Damage(Hero, 1);
            Assert.AreEqual(0, Read(build, "ArmorPoints"));
            Assert.IsNotNull(Find("GuardianShield"));
            Damage(second, 100);
            yield return Until(() => Enemies.Count == 1 && !Find("GuardianShield"), "shield recalled");
            Assert.AreEqual(1, Left());
            Assert.AreEqual(3, Read(build, "ArmorPoints"));
            Assert.AreEqual(1, Read(build, "Ward"));
            var progress = (IDictionary)Read(Find("AchievementsManager"), "progress");
            Assert.AreEqual(1f, progress["GuardianShield"], "Automatic recall counts as one pickup");
            Call(Hero, "NextStage", false);
            Assert.AreEqual(2, Left());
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
            Battle("Attack", Hero, target, power, false, false, false, false);
            Assert.AreEqual(6, Read(target, "XP"));
            var hit = ((Component)RouteCell(3, 1)).transform.Find("TalentHit");
            Assert.IsNotNull(hit.Find("Wall"));
            Assert.IsNotNull(hit.Find("Charge"));
            Assert.AreEqual("−4", Read(hit.Find("Number").GetComponent("TextMeshPro"), "text"));
            Assert.IsFalse((bool)Read(skills, "Charged"));
            yield return new WaitForSeconds(.3f);
            Battle("Attack", Hero, target, 1, false, false, false, false);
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
            Battle("Attack", Hero, target, 1, false, false, false, false);
            Assert.AreEqual(8, Read(target, "XP"));
            Assert.IsFalse((bool)Read(target, "Dented"));
            yield return new WaitForSeconds(.3f);
        }

        [UnityTest]
        public IEnumerator ChimeSpendsOnceForPartialArmorAndAddsToRiposteOnOverflow()
        {
            yield return OpenRouteBoard();
            var target = (Component)Enemies[0];
            PutWarrior(target, 1);
            target.GetType().GetField("_xp", Members).SetValue(target, 32);
            Call(Hero, "ChoosePath", Enum.Parse(GameType("HeroPath"), "Guardian"));
            var build = Read(Hero, "Build");
            var attack = Enum.Parse(GameType("PathTalent"), "Attack");
            Call(build, "Upgrade", attack);
            Call(build, "Upgrade", attack);
            var skills = Train("Chime", 3);
            var feat = Enum.Parse(GameType("Feat"), "Chime");
            var hit = Hero.GetType().GetMethod("GetDamage", new[] { typeof(int), GameType("BaseEntity") });
            Call(build, "AddArmor", 3);
            hit.Invoke(Hero, new object[] { 3, target });
            yield return new WaitForSeconds(.45f);
            Assert.AreEqual(32, Read(target, "XP"));
            Assert.AreEqual(3, Call(skills, "Remaining", feat));
            Train("Chime");
            Call(build, "AddArmor", 2);
            hit.Invoke(Hero, new object[] { 2, target });
            yield return new WaitForSeconds(.6f);
            Assert.AreEqual(28, Read(target, "XP"));
            Assert.AreEqual(2, Call(skills, "Remaining", feat));
            hit.Invoke(Hero, new object[] { 2, target });
            yield return new WaitForSeconds(.85f);
            Assert.AreEqual(21, Read(target, "XP"));
            Assert.AreEqual(1, Call(skills, "Remaining", feat));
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
            Battle("Attack", Hero, target, 1, true, false, false, false);
            Assert.AreEqual(2, Call(skills, "Remaining", feat));
            yield return new WaitForSeconds(.4f);

            var left = SpawnWarrior(2, 2);
            yield return null;
            left.GetType().GetField("_xp", Members).SetValue(left, 5);
            Battle("Attack", Hero, target, 1, true, false, false, false);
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
            Battle("Attack", Hero, target, 1, true, false, false, false);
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
