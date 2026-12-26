using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace VikingInADungeon.Tests
{
    public class RunBuildTests
    {
        private const int LastOrdinaryFloor = 19;
        private static readonly Type BuildType = Type.GetType("RunBuild, Assembly-CSharp", true);
        private static readonly Type PathType = Type.GetType("HeroPath, Assembly-CSharp", true);
        private static readonly Type BonusType = Type.GetType("FloorBonus, Assembly-CSharp", true);
        private static readonly Type FloorsType = Type.GetType("RunFloors, Assembly-CSharp", true);
        private static readonly Type EnemyType = Type.GetType("EnemyType, Assembly-CSharp", true);
        private static readonly Type RanksType = Type.GetType("EnemyRanks, Assembly-CSharp", true);

        private object _build;

        [SetUp]
        public void SetUp()
        {
            _build = Activator.CreateInstance(BuildType);
        }

        [Test]
        public void LaterWavesStayOnTheBoardAndKeepSpecialistsWithinTheirLimits()
        {
            for (int floor = 21; floor <= 100; floor++)
            {
                int count = Floor<int>("EnemyCount", floor);
                int support = Floor<int>("Archers", floor) + Floor<int>("Mages", floor) +
                    Floor<int>("Tanks", floor) + Floor<int>("Assassins", floor) + Floor<int>("Brutes", floor);
                if (floor is 50 or 100)
                {
                    Assert.AreEqual(1, count);
                    Assert.AreEqual(0, support);
                    continue;
                }
                Assert.That(count, Is.InRange(7, 15), $"Floor {floor}");
                Assert.That(support, Is.InRange(1, 7), $"Floor {floor}");
                Assert.That(count, Is.GreaterThanOrEqualTo(support));
                for (int i = 0; i < count - support; i++)
                {
                    int rank = (int)FloorsType.GetMethod("Rank").Invoke(null, new object[]
                        { floor, Enum.Parse(EnemyType, "warrior"), i });
                    Assert.That(rank, Is.InRange(2, 3));
                }
            }
        }

        [Test]
        public void OrdinaryWavesIntroduceEachThreatBeforeCombiningThem()
        {
            int total = 0;
            int archersSeen = 0;
            int magesSeen = 0;
            int tanksSeen = 0;
            int killersSeen = 0;
            int brutesSeen = 0;
            var upgrades = new List<int>();
            for (int floor = 1; floor <= LastOrdinaryFloor; floor++)
            {
                int enemies = Floor<int>("EnemyCount", floor);
                int archers = Floor<int>("Archers", floor);
                int mages = Floor<int>("Mages", floor);
                int tanks = Floor<int>("Tanks", floor);
                int killers = Floor<int>("Assassins", floor);
                int brutes = Floor<int>("Brutes", floor);
                Assert.That(brutes, Is.EqualTo(floor is 8 or 11 or 14 or 16 or 17 or 19 ? 1 : 0), $"Floor {floor}");
                Assert.That(killers, Is.EqualTo(floor < 7 ? 0 : 1), $"Floor {floor}");
                Assert.That(enemies, Is.InRange(1, 10), $"Floor {floor}");
                Assert.That(enemies - archers - mages - tanks - killers - brutes, Is.Positive, $"No warriors on floor {floor}");
                Assert.That(archers, Is.InRange(0, 2), $"Floor {floor}");
                Assert.That(mages, Is.InRange(0, 1), $"Floor {floor}");
                Assert.That(tanks, Is.InRange(0, 2), $"Floor {floor}");
                total += enemies;
                archersSeen += archers;
                magesSeen += mages;
                tanksSeen += tanks;
                killersSeen += killers;
                brutesSeen += brutes;
                if (Floor<bool>("IsUpgrade", floor))
                {
                    upgrades.Add(floor);
                }
            }

            Assert.That(Floor<int>("EnemyCount", 1), Is.EqualTo(1));
            Assert.That(Floor<int>("EnemyCount", 2), Is.EqualTo(2));
            Assert.That(Floor<int>("Tanks", 3), Is.Zero);
            Assert.That(Floor<int>("Tanks", 4), Is.EqualTo(1));
            Assert.That(Floor<int>("EnemyCount", 18), Is.EqualTo(10));
            Assert.That(Floor<int>("EnemyCount", 20), Is.EqualTo(1));
            Assert.That(Floor<int>("Archers", 20) + Floor<int>("Mages", 20) +
                Floor<int>("Tanks", 20) + Floor<int>("Assassins", 20) + Floor<int>("Brutes", 20), Is.Zero);
            Assert.That(total, Is.EqualTo(114));
            Assert.That(archersSeen, Is.EqualTo(18));
            Assert.That(magesSeen, Is.EqualTo(10));
            Assert.That(killersSeen, Is.EqualTo(13));
            Assert.That(brutesSeen, Is.EqualTo(6));
            Assert.That(tanksSeen, Is.EqualTo(15));
            Assert.That(upgrades, Is.EqualTo(new[] { 6, 10, 14, 18 }));
        }

        [TestCase("warrior", 1, 1, 2, 1, 2, 2)]
        [TestCase("tank", 2, 1, 4, 1, 6, 2)]
        [TestCase("brute", 3, 2, 4, 2, 4, 3)]
        [TestCase("killer", 1, 2, 2, 2, 2, 3)]
        [TestCase("archer", 1, 1, 2, 1, 3, 1)]
        [TestCase("mag", 1, 1, 2, 1, 3, 1)]
        public void BaseRanksHaveDistinctCombatStats(string type, int hp1, int hit1, int hp2, int hit2, int hp3, int hit3)
        {
            object enemy = Enum.Parse(EnemyType, type);
            Assert.That(BaseStats(enemy, 1), Is.EqualTo((hp1, hit1)));
            Assert.That(BaseStats(enemy, 2), Is.EqualTo((hp2, hit2)));
            Assert.That(BaseStats(enemy, 3), Is.EqualTo((hp3, hit3)));
        }

        [Test]
        public void LiveStatsFollowTheDesignersWorkbookAtEveryRank()
        {
            var lookup = Type.GetType("DataBook, Assembly-CSharp", true).GetMethod("Int");
            int Read(string key) => (int)lookup.Invoke(null, new object[] { key, -1 });
            foreach (string type in new[] { "warrior", "tank", "brute", "killer", "archer", "mag" })
            {
                object enemy = Enum.Parse(EnemyType, type);
                for (int rank = 1; rank <= 3; rank++)
                {
                    string key = type + "." + rank;
                    var expected = (Read(key + ".hp"), Read(key + ".damage"));
                    Assert.Positive(expected.Item1, key);
                    Assert.Positive(expected.Item2, key);
                    Assert.AreEqual(expected, Stats(enemy, rank), key);
                }
            }
        }

        [Test]
        public void BaseWavesIntroduceArmourBeforeHeavyDamageAndLimitHeavyHits()
        {
            var seen = new HashSet<(string, int)>();
            for (int floor = 1; floor <= LastOrdinaryFloor; floor++)
            {
                int archers = Floor<int>("Archers", floor);
                int mages = Floor<int>("Mages", floor);
                int tanks = Floor<int>("Tanks", floor);
                int killers = Floor<int>("Assassins", floor);
                int brutes = Floor<int>("Brutes", floor);
                int warriors = Floor<int>("EnemyCount", floor) - archers - mages - tanks - killers - brutes;
                int heavyHits = 0;
                foreach (var (type, count) in new[]
                {
                    ("warrior", warriors), ("tank", tanks), ("archer", archers), ("mag", mages), ("killer", killers), ("brute", brutes)
                })
                {
                    object enemy = Enum.Parse(EnemyType, type);
                    for (int index = 0; index < count; index++)
                    {
                        int rank = (int)FloorsType.GetMethod("Rank").Invoke(null, new[] { floor, enemy, index });
                        Assert.That(rank, Is.InRange(1, floor < 3 ? 1 : floor < 6 ? 2 : 3), $"Floor {floor}");
                        if (floor <= 4 && type == "warrior" && index == 0)
                        {
                            Assert.That(rank, Is.EqualTo(1), $"First warrior on floor {floor}");
                        }
                        if (BaseStats(enemy, rank).damage >= 2)
                        {
                            heavyHits++;
                        }
                        seen.Add((type, rank));
                    }
                }
                if (floor == 3)
                {
                    Assert.That(seen, Does.Contain(("warrior", 2)));
                }
                if (floor == 6)
                {
                    Assert.That(seen, Does.Contain(("warrior", 3)));
                }
                int minimum = floor < 6 ? 0 : floor < 8 ? 1 : 2;
                int maximum = (floor < 13 ? minimum : 3) + brutes;
                Assert.That(heavyHits, Is.InRange(minimum, maximum), $"Floor {floor}");
            }
            Assert.That(seen.Count, Is.EqualTo(18), "All six enemy types should appear at all three ranks");
        }

        private static (int hp, int damage) BaseStats(object enemy, int rank)
        {
            return ((int, int))RanksType.GetMethod("BaseStats",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                .Invoke(null, new[] { enemy, rank });
        }

        private static (int hp, int damage) Stats(object enemy, int rank)
        {
            return ((int, int))RanksType.GetMethod("Stats").Invoke(null, new[] { enemy, rank });
        }

        [TestCase(4, 0, 0)]
        [TestCase(5, 1, 0)]
        [TestCase(9, 1, 0)]
        [TestCase(10, 1, 1)]
        [TestCase(14, 1, 1)]
        [TestCase(15, 2, 1)]
        [TestCase(16, 1, 1)]
        [TestCase(17, 2, 1)]
        [TestCase(18, 1, 1)]
        [TestCase(19, 2, 1)]
        public void RangedThreatsArriveAtMilestoneFloors(int floor, int archers, int mages)
        {
            Assert.That(Floor<int>("Archers", floor), Is.EqualTo(archers));
            Assert.That(Floor<int>("Mages", floor), Is.EqualTo(mages));
        }

        [TestCase(0, 6, 58)]
        [TestCase(1, 8, 42)]
        [TestCase(2, 11, 28)]
        public void KnifeKillsAfterFloorThreeReduceReloadPressure(int knifeKills, int first, int count)
        {
            int firstReload = 0;
            int reloads = 0;
            for (int floor = 1; floor <= LastOrdinaryFloor; floor++)
            {
                if (floor > 1)
                {
                    Descend();
                }
                int shots = Floor<int>("EnemyCount", floor) - (floor > 3 ? knifeKills : 0);
                for (int enemy = 0; enemy < shots; enemy++)
                {
                    if (!Read<bool>("CanShoot"))
                    {
                        if (reloads == 0)
                        {
                            firstReload = floor;
                        }
                        Call("Wait");
                        reloads++;
                    }
                    Assert.That(Shoot(), Is.EqualTo(2), $"Floor {floor}, enemy {enemy + 1}");
                }
            }

            Assert.That(firstReload, Is.EqualTo(first));
            Assert.That(reloads, Is.EqualTo(count));
        }

        [Test]
        public void EmptyQuiverRejectsShotsAndReloadCannotExceedCapacity()
        {
            Call("Wait");
            Descend();
            Assert.That(Read<int>("Arrows"), Is.EqualTo(5));
            for (int i = 0; i < 5; i++)
            {
                Shoot();
            }
            Assert.That(Read<bool>("CanShoot"), Is.False);
            Assert.That(Shoot(false), Is.Zero);
            Assert.That(Read<int>("Arrows"), Is.Zero);
            Call("Wait");
            Assert.That(Read<int>("Arrows"), Is.EqualTo(1));
            Shoot();
            Descend();
            Assert.That(Read<int>("Arrows"), Is.EqualTo(3));
            Descend(boss: true);
            Assert.That(Read<int>("Arrows"), Is.EqualTo(5));
        }

        [Test]
        public void ScoutEarnsOneArrowPerTwoCombatStepsAndCannotBankStepsBetweenFloors()
        {
            Choose("Scout");
            Shoot();
            Shoot();
            Step(false);
            Step(false);
            Step(true);
            Assert.That(Read<int>("Arrows"), Is.EqualTo(3));
            Step(true);
            Assert.That(Read<int>("Arrows"), Is.EqualTo(4));
            Step(true);
            Descend();
            Shoot();
            Step(true);
            Assert.That(Read<int>("Arrows"), Is.EqualTo(4));
            Step(true);
            Assert.That(Read<int>("Arrows"), Is.EqualTo(5));
        }

        [Test]
        public void SniperAimDoesNotStackAndExpiresAfterOneShotOrDescent()
        {
            Choose("Sniper");
            Descend("Strike");
            Call("Wait");
            Call("Wait");
            Assert.That(Shoot(), Is.EqualTo(10));
            Assert.That(Shoot(), Is.EqualTo(3));
            Call("Wait");
            Descend();
            Assert.That(Shoot(), Is.EqualTo(3));
            Descend(boss: true);
            Assert.That(Shoot(), Is.EqualTo(6));
        }

        [Test]
        public void GuardianHasOneArmorPointPerFloorRegardlessOfWaits()
        {
            Choose("Guardian");
            Assert.That(Read<int>("ArmorPoints"), Is.EqualTo(1));
            Assert.That(TakeHit(0), Is.Zero);
            Assert.That(TakeHit(2), Is.EqualTo(1));
            Assert.That(Read<int>("ArmorPoints"), Is.Zero);
            Call("Wait");
            Call("Wait");
            Assert.That(TakeHit(1), Is.EqualTo(1));
            Descend();
            Step(true);
            Call("Attack", 1, true);
            Assert.That(TakeHit(1), Is.Zero);
            Assert.That(TakeHit(1), Is.EqualTo(1));
            Descend(boss: true);
            Assert.That(Read<int>("Reflection"), Is.EqualTo(2));
            Assert.That(TakeHit(2), Is.EqualTo(1));
        }

        [Test]
        public void GuardianPreservesWardWhenArmorStopsTheEntireHit()
        {
            Choose("Guardian");
            Descend("Block");
            Call("Wait");
            Assert.That(Read<int>("Reflection"), Is.EqualTo(1));
            Assert.That(TakeHit(0), Is.Zero);
            Assert.That(TakeHit(1), Is.Zero);
            Assert.That(Read<int>("Ward"), Is.EqualTo(2));
            Assert.That(TakeHit(1), Is.Zero);
            Assert.That(TakeHit(1), Is.Zero);
            Assert.That(TakeHit(1), Is.EqualTo(1));
            Call("Wait");
            Step(true);
            Assert.That(TakeHit(1), Is.EqualTo(1));
        }

        [Test]
        public void BerserkerDoublesDamageBeforeConsumingBlueHearts()
        {
            Choose("Berserker");
            Descend("Block");
            Assert.That(TakeHit(2), Is.EqualTo(2));
            Assert.That(TakeHit(2), Is.EqualTo(4));
            Assert.That(Read<int>("Reflection"), Is.Zero);
        }

        [Test]
        public void ThrowerKeepsOnePathAndWeaponUpgradesNeverStrengthenFists()
        {
            Choose("Thrower");
            Choose("Guardian");
            for (int i = 0; i < 3; i++)
            {
                Call("UpgradeDamage");
                Call("UpgradeHealth");
            }
            Descend();
            Assert.That(Read<object>("Path").ToString(), Is.EqualTo("Thrower"));
            Assert.That(Read<int>("HealthUpgrades"), Is.EqualTo(3));
            Assert.That(Read<int>("Reflection"), Is.Zero);
            Assert.That(Call("Throw", 7), Is.EqualTo(11));
            Assert.That(Call("Attack", 2, false), Is.EqualTo(1));
            Assert.That(Call("Attack", 5, true), Is.EqualTo(8));
        }

        [Test]
        public void FistsPreserveRunesAndStrikeWhileAKnifeSpendsBoth()
        {
            foreach (bool archer in new[] { false, true })
            {
                _build = Activator.CreateInstance(BuildType);
                BuildType.GetProperty("IsArcher").SetValue(_build, archer);
                Descend("Strike");
                Call("TryStoreRune", Enum.Parse(Type.GetType("FloorObject, Assembly-CSharp", true), "Power"));
                Assert.That(Call("PreviewAttack", 1, false), Is.EqualTo(archer ? 6 : 1));
                Assert.That(Call("Attack", 1, false), Is.EqualTo(archer ? 6 : 1));
                Assert.That(Call("Attack", 1, true), Is.EqualTo(archer ? 1 : 6));
            }
        }

        [Test]
        public void GuardianCanOnlyRecoverASpentShieldAndImprovesCounterAndBlockSeparately()
        {
            Choose("Guardian");
            var events = RecordSkills();
            Upgrade("Support");
            Descend();
            Assert.That(Read<int>("MaxArmor"), Is.EqualTo(2));
            Assert.That(TakeHit(2), Is.EqualTo(1));
            Assert.That(Call("RecoverShield"), Is.False);
            Assert.That(TakeHit(1), Is.Zero);
            Assert.That(Call("RecoverShield"), Is.True);
            Assert.That(Read<int>("ArmorPoints"), Is.EqualTo(2));
            Assert.That(Call("RecoverShield"), Is.False);
            CollectionAssert.AreEqual(new[] { "GuardianTalent", "GuardianBlock", "GuardianBlock", "GuardianShield" }, events);
            Upgrade("Support");
            Upgrade("Attack");
            Descend();
            Assert.That(Read<int>("Reflection"), Is.EqualTo(2));
            Assert.That(TakeHit(1), Is.Zero);
            Assert.That(TakeHit(3), Is.EqualTo(1));
            Upgrade("Attack");
            Descend(boss: true);
            Assert.That(Read<int>("Reflection"), Is.EqualTo(4));
        }

        [Test]
        public void BerserkerNeedsAnActualWoundForFuryAndFistsCannotSpendIt()
        {
            Choose("Berserker");
            Upgrade("Attack");
            Upgrade("Support");
            Upgrade("Support");
            Descend();
            Assert.That(TakeHit(1), Is.Zero);
            Assert.That(Call("Attack", 1, true), Is.EqualTo(2));
            Assert.That(TakeHit(1), Is.EqualTo(2));
            Assert.That(Call("Attack", 1, false), Is.EqualTo(1));
            Assert.That(Call("PreviewThrow", 2), Is.EqualTo(4));
            Assert.That(Call("Throw", 2), Is.EqualTo(4));
            Assert.That(Call("Attack", 1, true), Is.EqualTo(2));
        }

        [Test]
        public void ThrowerCanUpgradeAgilityFourTimesWithoutGainingFreeStepsOrChangingWeaponDamage()
        {
            Choose("Thrower");
            var events = RecordSkills();
            for (int i = 0; i < 5; i++)
            {
                Upgrade("Attack");
                Upgrade("Support");
            }
            Assert.That(events, Has.Count.EqualTo(6));
            Assert.AreEqual(4, Read<int>("SupportRank"));
            Assert.AreEqual(2, Read<int>("AttackRank"));
            Descend("FreeStep");
            Assert.That(Call("PreviewAttack", 1, true), Is.EqualTo(1));
            Assert.That(Call("PreviewThrow", 2), Is.EqualTo(5));
            Assert.That(events, Has.Count.EqualTo(6));
            Assert.That(Call("Throw", 2), Is.EqualTo(5));
            Assert.That(events[6], Is.EqualTo("ThrowerHit"));
            Assert.That(Step(false), Is.False);
            Assert.That(Step(true), Is.False);
            Call("ToggleDash");
            Assert.That(Step(true), Is.True);
            Assert.That(Step(true), Is.False);
        }

        [Test]
        public void SniperAmbushDoesNotStackWithWaitAndReloadNeverOverfillsQuiver()
        {
            Choose("Sniper");
            Upgrade("Attack");
            Upgrade("Attack");
            Upgrade("Support");
            Upgrade("Support");
            var events = RecordSkills();
            Descend();
            Call("Wait");
            Assert.That(Shoot(), Is.EqualTo(7));
            Assert.That(Shoot(), Is.EqualTo(7));
            Assert.That(Shoot(), Is.EqualTo(3));
            Assert.That(events.FindAll(id => id == "SniperAim"), Has.Count.EqualTo(2));
            Assert.That(events.FindAll(id => id == "SniperShot"), Has.Count.EqualTo(3));
            Call("Wait");
            Assert.That(Read<int>("Arrows"), Is.EqualTo(5));
            Assert.That(Shoot(), Is.EqualTo(7));
            Assert.That(Shoot(), Is.EqualTo(3));
            Call("Wait");
            Assert.That(Read<int>("Arrows"), Is.EqualTo(5));
        }

        [Test]
        public void ScoutNeedsCombatStepsAndRoomInQuiverToEarnArrowCredit()
        {
            Choose("Scout");
            Upgrade("Attack");
            Upgrade("Support");
            var events = RecordSkills();
            Descend();
            Assert.That(Step(true), Is.True);
            Assert.That(Step(true), Is.False);
            Assert.That(events, Is.Empty);
            Assert.That(Shoot(), Is.EqualTo(4));
            Assert.That(Shoot(), Is.EqualTo(3));
            Step(true);
            Step(true);
            Call("Wait");
            Assert.That(Shoot(), Is.EqualTo(3));
            Step(false);
            Assert.That(Shoot(), Is.EqualTo(3));
            CollectionAssert.AreEqual(new[] { "ScoutShot", "ScoutArrow" }, events);
        }

        private List<string> RecordSkills()
        {
            var events = new List<string>();
            BuildType.GetEvent("SkillUsed").AddEventHandler(_build, new Action<string>(events.Add));
            return events;
        }

        private void Upgrade(string talent) =>
            Call("Upgrade", Enum.Parse(Type.GetType("PathTalent, Assembly-CSharp", true), talent));

        [Test]
        public void FreeStepOnlyWorksOnceInCombatAndUnusedStrikeExpiresOnDescent()
        {
            Descend("FreeStep");
            Assert.That(Step(true), Is.False);
            Call("ToggleDash");
            Call("ToggleDash");
            Assert.That(Step(true), Is.False);
            Call("ToggleDash");
            Call("Wait");
            Assert.That(Step(true), Is.False);
            Call("ToggleDash");
            Assert.That(Step(false), Is.False);
            Assert.That(Step(true), Is.True);
            Assert.That(Read<bool>("DashReady"), Is.False);
            Call("ToggleDash");
            Assert.That(Step(true), Is.False);
            Descend("Strike");
            Descend();
            Assert.That(Call("Attack", 5, true), Is.EqualTo(5));
        }

        [Test]
        public void PotionWardRespectsRedCapacityAndOnlyPermanentHeartsRecoverOnDescent()
        {
            Call("AddArmor", 3);
            Call("AddArmor", 3);
            Assert.That(Read<int>("Ward"), Is.EqualTo(5));
            Assert.That(TakeHit(7), Is.EqualTo(2));
            Call("UpgradeArmor");
            Descend("Block");
            Assert.That(Read<int>("Ward"), Is.EqualTo(3));
            Call("AddArmor", 3);
            Assert.That(Read<int>("Ward"), Is.EqualTo(5));
            Assert.That(TakeHit(4), Is.Zero);
            Assert.That(TakeHit(1), Is.Zero);
            Descend();
            Assert.That(Read<int>("Ward"), Is.EqualTo(1));
            Call("AddArmor", 3);
            Descend();
            Assert.That(Read<int>("Ward"), Is.EqualTo(1));
        }

        [Test]
        public void PotionsCountEnemyRoundsAndDoNotSpendGuardianShieldOrUpgradeFists()
        {
            Choose("Guardian");
            BuildType.GetProperty("WeaponPower").SetValue(_build, 2);
            Call("Protect", 3);
            Call("Empower", 3, 2);
            for (int turn = 3; turn > 0; turn--)
            {
                Assert.That(Read<int>("ProtectedTurns"), Is.EqualTo(turn));
                Assert.That(TakeHit(1), Is.Zero);
                Assert.That(TakeHit(3), Is.Zero);
                Assert.That(Call("Attack", 1, true), Is.EqualTo(6));
                Assert.That(Call("Attack", 1, false), Is.EqualTo(1));
                Call("EndTurn");
            }
            Assert.That(Read<int>("ArmorPoints"), Is.EqualTo(1));
            Assert.That(Read<int>("ProtectedTurns"), Is.Zero);
            Assert.That(Read<int>("EmpoweredTurns"), Is.Zero);
            Assert.That(TakeHit(3), Is.EqualTo(2));
            Assert.That(Call("Attack", 1, true), Is.EqualTo(4));
        }

        private void Choose(string path)
        {
            Call("Choose", Enum.Parse(PathType, path));
        }

        private void Descend(string bonus = "None", bool boss = false)
        {
            Call("Descend", boss, Enum.Parse(BonusType, bonus));
        }

        private bool Step(bool inCombat)
        {
            return (bool)Call("Step", inCombat);
        }

        private int TakeHit(int damage)
        {
            return (int)Call("TakeHit", damage);
        }

        private int Shoot(bool shouldSucceed = true)
        {
            var args = new object[] { 0 };
            Assert.That(Call("TryShoot", args), Is.EqualTo(shouldSucceed));
            return (int)args[0];
        }

        private object Call(string method, params object[] args)
        {
            return BuildType.GetMethod(method).Invoke(_build, args);
        }

        private T Read<T>(string property)
        {
            return (T)BuildType.GetProperty(property).GetValue(_build);
        }

        private static T Floor<T>(string method, int floor)
        {
            return (T)FloorsType.GetMethod(method).Invoke(null, new object[] { floor });
        }
    }
}
