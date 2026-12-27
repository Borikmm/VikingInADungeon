using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace VikingInADungeon.Tests
{
    public sealed class EndlessProgressionTests
    {
        private static readonly Type Build = Type.GetType("RunBuild, Assembly-CSharp", true);
        private static readonly Type Record = Type.GetType("Descent, Assembly-CSharp", true);
        private static readonly Type Path = Type.GetType("HeroPath, Assembly-CSharp", true);
        private static readonly PropertyInfo Floor = Type.GetType("Campaign, Assembly-CSharp", true)
            .GetProperty("CurrentFloor");

        private static int Stat(string name, object hero = null) => (int)Build.GetProperty(name).GetValue(hero);

        private static int Rule(string method, params object[] args) =>
            (int)Type.GetType("Endless, Assembly-CSharp", true)
                .GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);

        [TestCase(101, 91, 6, 0, 1)]
        [TestCase(104, 94, 7, 0, 1)]
        [TestCase(110, 91, 9, 0, 1)]
        [TestCase(121, 93, 12, 1, 1)]
        [TestCase(140, 94, 19, 1, 1)]
        [TestCase(141, 95, 19, 2, 2)]
        [TestCase(10001, 91, 3306, 495, 248)]
        public void OnlyTheRosterResetsAfterNineFloors(int floor, int wave, int health, int damage, int heal)
        {
            Assert.AreEqual(wave, Rule("Wave", floor));
            Assert.AreEqual(health, Rule("HealthBonus", floor));
            Assert.AreEqual(damage, Rule("DamageBonus", floor));
            Assert.AreEqual(heal, Rule("KillRecovery", floor, false));
            Assert.AreEqual(heal * 2, Rule("KillRecovery", floor, true));
        }

        [Test]
        public void RecoveryDoesNotHealBeforeEndlessOrOverflowWithLargeHealth()
        {
            Assert.AreEqual(0, Rule("KillRecovery", 100, true));
            Assert.AreEqual(0, Rule("Recovery", 101, 15));
            Assert.AreEqual(8, Rule("Recovery", 102, 15));
            Assert.AreEqual(1073741824, Rule("Recovery", int.MaxValue, int.MaxValue));
            Assert.AreEqual((int.MaxValue - 101) / 3 + 6, Rule("HealthBonus", int.MaxValue));
        }

        [TestCase(94, 104)]
        [TestCase(98, 108)]
        [TestCase(98, 117)]
        public void ExcessArcherBecomesAWarriorOfSameRank(int wave, int floor)
        {
            var floors = Type.GetType("RunFloors, Assembly-CSharp", true);
            var enemy = Type.GetType("EnemyType, Assembly-CSharp", true);
            int Count(string name, int stage) => (int)floors.GetMethod(name).Invoke(null, new object[] { stage });
            int Rank(int stage, string kind, int index) => (int)floors.GetMethod("Rank")
                .Invoke(null, new[] { (object)stage, Enum.Parse(enemy, kind), index });
            Assert.AreEqual(2, Count("Archers", wave));
            Assert.AreEqual(1, Count("Archers", floor));
            Assert.AreEqual(Count("EnemyCount", wave), Count("EnemyCount", floor));
            int warriors = Count("EnemyCount", wave) - Count("Archers", wave) - Count("Mages", wave)
                - Count("Assassins", wave) - Count("Brutes", wave) - Count("Tanks", wave);
            for (int i = 0; i < warriors; i++)
            {
                Assert.AreEqual(Rank(wave, "warrior", i), Rank(floor, "warrior", i));
            }
            Assert.AreEqual(Rank(wave, "archer", 1), Rank(floor, "warrior", warriors));
        }

        [TestCase("Berserker")]
        [TestCase("Guardian")]
        [TestCase("Thrower")]
        [TestCase("Sniper")]
        [TestCase("Scout")]
        public void OnlyEndlessLiftsTheCapsForBothWeaponsAndHealth(string path)
        {
            object original = Floor.GetValue(null);
            object hero = Activator.CreateInstance(Build);
            Build.GetMethod("Choose").Invoke(hero, new[] { Enum.Parse(Path, path) });
            void Upgrade()
            {
                Build.GetMethod("UpgradeHealth").Invoke(hero, null);
                Build.GetMethod("UpgradeDamage").Invoke(hero, null);
            }
            int Attack() => path is "Sniper" or "Scout"
                ? Stat("ShotDamage", hero)
                : (int)Build.GetMethod("PreviewAttack").Invoke(hero, new object[] { 1, true });
            try
            {
                int damage = Stat("MaxDamageUpgrades");
                int health = Stat("MaxHealthUpgrades");
                Floor.SetValue(null, 99);
                for (int i = 0; i <= Math.Max(damage, health); i++) Upgrade();
                Assert.AreEqual(damage, Stat("DamageUpgrades", hero));
                Assert.AreEqual(health, Stat("HealthUpgrades", hero));
                int attack = Attack();
                Floor.SetValue(null, 101);
                Upgrade();
                Assert.AreEqual(attack + 1, Attack());
                Assert.AreEqual(health + 1, Stat("HealthUpgrades", hero));

                // Loading a different passage must use its floor, even before a scene change.
                object Passage(int floor) => JsonUtility.FromJson(
                    $"{{\"Floor\":{floor},\"Damage\":2508,\"Health\":5000}}", Record);
                var restore = Build.GetMethod("Restore", BindingFlags.Instance | BindingFlags.NonPublic);
                restore.Invoke(hero, new[] { Passage(100) });
                Assert.AreEqual(damage, Stat("DamageUpgrades", hero));
                Assert.AreEqual(health, Stat("HealthUpgrades", hero));
                Floor.SetValue(null, 1);
                restore.Invoke(hero, new[] { Passage(10001) });
                Assert.AreEqual(2508, Stat("DamageUpgrades", hero));
                Assert.AreEqual(5000, Stat("HealthUpgrades", hero));
                Assert.AreEqual(attack + 2508 - damage, Attack());
            }
            finally
            {
                Floor.SetValue(null, original);
            }
        }
    }
}
