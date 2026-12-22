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

        [TestCase(40, "Standart")]
        [TestCase(27, "Standart")]
        [TestCase(26, "Tank")]
        [TestCase(14, "Tank")]
        [TestCase(13, "Killer")]
        [TestCase(1, "Killer")]
        public void PhaseDependsOnRemainingHealth(int health, string expected)
        {
            var boss = Type.GetType("DungeonBoss, Assembly-CSharp", true);
            var phase = boss.GetMethod("PhaseAt", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(phase.Invoke(null, new object[] { health }).ToString(), Is.EqualTo(expected));
        }
    }
}
