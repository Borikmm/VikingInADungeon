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
        public void OrdinaryWavesIntroduceEachThreatBeforeCombiningThem()
        {
            int total = 0;
            int archersSeen = 0;
            int magesSeen = 0;
            int tanksSeen = 0;
            var upgrades = new List<int>();
            for (int floor = 1; floor <= LastOrdinaryFloor; floor++)
            {
                int enemies = Floor<int>("EnemyCount", floor);
                int archers = Floor<int>("Archers", floor);
                int mages = Floor<int>("Mages", floor);
                int tanks = Floor<int>("Tanks", floor);
                Assert.That(enemies, Is.InRange(1, 10), $"Floor {floor}");
                Assert.That(enemies - archers - mages - tanks, Is.Positive, $"No warriors on floor {floor}");
                Assert.That(archers, Is.InRange(0, 2), $"Floor {floor}");
                Assert.That(mages, Is.InRange(0, 1), $"Floor {floor}");
                Assert.That(tanks, Is.InRange(0, 2), $"Floor {floor}");
                total += enemies;
                archersSeen += archers;
                magesSeen += mages;
                tanksSeen += tanks;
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
            Assert.That(Floor<int>("Archers", 20) + Floor<int>("Mages", 20) + Floor<int>("Tanks", 20), Is.Zero);
            Assert.That(total, Is.EqualTo(114));
            Assert.That(archersSeen, Is.EqualTo(18));
            Assert.That(magesSeen, Is.EqualTo(10));
            Assert.That(tanksSeen, Is.EqualTo(15));
            Assert.That(upgrades, Is.EqualTo(new[] { 6, 10, 14, 18 }));
        }

        [TestCase("warrior", 1, 1, 2, 1, 2, 2)]
        [TestCase("tank", 2, 1, 4, 1, 6, 2)]
        [TestCase("archer", 1, 1, 2, 1, 3, 1)]
        [TestCase("mag", 1, 1, 2, 1, 3, 1)]
        public void AllRanksHaveDistinctCombatStats(string type, int hp1, int hit1, int hp2, int hit2, int hp3, int hit3)
        {
            object enemy = Enum.Parse(EnemyType, type);
            Assert.That(Stats(enemy, 1), Is.EqualTo((hp1, hit1)));
            Assert.That(Stats(enemy, 2), Is.EqualTo((hp2, hit2)));
            Assert.That(Stats(enemy, 3), Is.EqualTo((hp3, hit3)));
        }

        [Test]
        public void OrdinaryWavesKeepAWeakOpenerAndLimitHighDamageEnemies()
        {
            var seen = new HashSet<(string, int)>();
            for (int floor = 1; floor <= LastOrdinaryFloor; floor++)
            {
                int archers = Floor<int>("Archers", floor);
                int mages = Floor<int>("Mages", floor);
                int tanks = Floor<int>("Tanks", floor);
                int warriors = Floor<int>("EnemyCount", floor) - archers - mages - tanks;
                int heavyHits = 0;
                foreach (var (type, count) in new[] { ("warrior", warriors), ("tank", tanks), ("archer", archers), ("mag", mages) })
                {
                    object enemy = Enum.Parse(EnemyType, type);
                    for (int index = 0; index < count; index++)
                    {
                        int rank = (int)FloorsType.GetMethod("Rank").Invoke(null, new[] { floor, enemy, index });
                        Assert.That(rank, Is.InRange(1, floor < 7 ? 1 : floor < 12 ? 2 : 3), $"Floor {floor}");
                        if (type == "warrior" && index == 0)
                        {
                            Assert.That(rank, Is.EqualTo(1), $"First warrior on floor {floor}");
                        }
                        if (Stats(enemy, rank).damage == 2)
                        {
                            heavyHits++;
                        }
                        seen.Add((type, rank));
                    }
                }
                Assert.That(heavyHits, Is.LessThanOrEqualTo(floor == 18 ? 2 : 1), $"Floor {floor}");
            }
            Assert.That(seen.Count, Is.EqualTo(12), "All four enemy types should appear at all three ranks");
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
            Assert.That(Shoot(), Is.EqualTo(9));
            Assert.That(Shoot(), Is.EqualTo(2));
            Call("Wait");
            Descend();
            Assert.That(Shoot(), Is.EqualTo(2));
            Descend(boss: true);
            Assert.That(Shoot(), Is.EqualTo(5));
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
            Assert.That(TakeHit(1), Is.Zero);
            Assert.That(TakeHit(1), Is.EqualTo(1));
            Call("Wait");
            Step(true);
            Assert.That(TakeHit(1), Is.EqualTo(1));
        }

        [Test]
        public void BerserkerDoublesDamageBeforeConsumingOnePointOfBlock()
        {
            Choose("Berserker");
            Descend("Block");
            Assert.That(TakeHit(2), Is.EqualTo(3));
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
            Assert.That(Read<int>("HealthUpgrades"), Is.EqualTo(2));
            Assert.That(Read<int>("Reflection"), Is.Zero);
            Assert.That(Call("Attack", 7, true), Is.EqualTo(9));
            Assert.That(Call("Attack", 2, false), Is.EqualTo(2));
            Assert.That(Call("Attack", 5, true), Is.EqualTo(7));
        }

        [Test]
        public void FreeStepOnlyWorksOnceInCombatAndUnusedStrikeExpiresOnDescent()
        {
            Descend("FreeStep");
            Assert.That(Step(false), Is.False);
            Assert.That(Step(true), Is.True);
            Assert.That(Step(true), Is.False);
            Descend("Strike");
            Descend();
            Assert.That(Call("Attack", 5, true), Is.EqualTo(5));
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
