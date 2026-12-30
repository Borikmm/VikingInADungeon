using System;
using System.Reflection;
using NUnit.Framework;

namespace VikingInADungeon.Tests
{
    public class BossTests
    {
        [Test]
        public void AttackDirectionIsIndependentOfColumnParityAndSpriteScale()
        {
            var killer = Type.GetType("KillerStage, Assembly-CSharp", true);
            var angle = killer.GetMethod("AttackAngle", BindingFlags.Static | BindingFlags.NonPublic);
            // Counter-clockwise ring in doubled-height coordinates. Include both column parities.
            var offsets = new (int x, int y)[]
            {
                (2, 0), (1, 1), (1, 3), (0, 2), (-1, 3), (-1, 1),
                (-2, 0), (-1, -1), (-1, -3), (0, -2), (1, -3), (1, -1)
            };
            for (int x = 4; x <= 5; x++)
            {
                for (int i = 0; i < offsets.Length; i++)
                {
                    int targetX = x + offsets[i].x;
                    int targetY = (6 + (x & 1) + offsets[i].y) / 2;
                    var actual = angle.Invoke(null, new object[] { (x, 3), (targetX, targetY) });
                    Assert.That(actual, Is.EqualTo(i * 30), $"From ({x}, 3) to ({targetX}, {targetY})");
                }
            }
        }

        [TestCase(20, 55, 40, 15)]
        [TestCase(50, 135, 90, 40)]
        [TestCase(100, 360, 240, 120)]
        public void PhaseDependsOnRemainingHealth(int floor, int hp, int shield, int fury)
        {
            var current = Type.GetType("Campaign, Assembly-CSharp", true).GetProperty("CurrentFloor");
            var before = current.GetValue(null);
            var boss = Type.GetType("DungeonBoss, Assembly-CSharp", true);
            var phase = boss.GetMethod("PhaseAt", BindingFlags.Static | BindingFlags.NonPublic);
            string At(int health) => phase.Invoke(null, new object[] { health }).ToString();
            try
            {
                current.SetValue(null, floor);
                Assert.AreEqual(hp, boss.GetProperty("MaxHealth", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null));
                Assert.AreEqual("Standart", At(shield + 1));
                Assert.AreEqual("Tank", At(shield));
                Assert.AreEqual("Tank", At(fury + 1));
                Assert.AreEqual("Killer", At(fury));
                Assert.AreEqual("Killer", At(1));
            }
            finally
            {
                current.SetValue(null, before);
            }
        }

        [TestCase(30, 40, 55, 42)]
        [TestCase(43, 86, 135, 68)]
        [TestCase(25, 155, 360, 59)]
        [TestCase(155, 155, 360, 360)]
        public void MigrateUnfinishedFightRoundsUp(int hp, int oldLimit, int newLimit, int expected)
        {
            var boss = Type.GetType("DungeonBoss, Assembly-CSharp", true);
            var migrate = boss.GetMethod("MigrateHealth", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.AreEqual(expected, migrate.Invoke(null, new object[] { hp, oldLimit, newLimit }));
        }
    }
}
