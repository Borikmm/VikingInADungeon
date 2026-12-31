using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Viking.Tests
{
    public sealed class FieldRuleTests
    {
        private static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private const BindingFlags Internal = BindingFlags.Static | BindingFlags.NonPublic;

        [TestCase(11, 8)]
        [TestCase(8, 6)]
        [TestCase(4, 4)]
        public void FieldInteriorExcludesEveryEdgeAndTopThreeRows(int width, int height)
        {
            var allowed = GameType("FieldLayout").GetMethod("IsInterior", Internal);
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    bool edge = x == 0 || y == 0 || x == width - 1 || height - y <= 3;
                    Assert.AreEqual(!edge, allowed.Invoke(null, new object[] { x, y, width, height }), $"{x}, {y}");
                }
            }
        }

        [TestCase(18, 2)]
        [TestCase(31, 3)]
        [TestCase(51, 4)]
        [TestCase(71, 6)]
        [TestCase(99, 7)]
        [TestCase(101, 7)]
        [TestCase(102, 7)]
        [TestCase(109, 7)]
        [TestCase(110, 8)]
        [TestCase(141, 14)]
        [TestCase(1001, 207)]
        [TestCase(int.MaxValue, 479604664)]
        public void ChandelierFollowsHealthWithoutDroppingAfterTheFinalBoss(int floor, int expected)
        {
            var damage = GameType("FieldEvents").GetMethod("LampDamage", Internal);
            Assert.AreEqual(expected, damage.Invoke(null, new object[] { floor }));
        }

        [Test]
        public void PlatesFollowTheConfiguredInterval()
        {
            var paired = GameType("FieldEvents").GetMethod("PairedFloor", Internal);
            var floors = Enumerable.Range(1, 100).Where(f => (bool)paired.Invoke(null, new object[] { f }));
            CollectionAssert.AreEqual(new[] { 11, 21, 31, 41, 51, 61, 71, 81, 91 }, floors);
        }

        [TestCase("Power", "StrikeRunes", "Shield", "ShieldRunes")]
        [TestCase("Shield", "ShieldRunes", "Power", "StrikeRunes")]
        public void ForgeExchangesOnlyACompletePairWithEnoughRoom(string source, string sourceCount,
            string target, string targetCount)
        {
            var type = GameType("RunBuild");
            var build = Activator.CreateInstance(type);
            bool Store(string name) => (bool)type.GetMethod("TryStoreRune").Invoke(build,
                new[] { Enum.Parse(GameType("FloorObject"), name) });
            bool Trade() => (bool)type.GetMethod("ExchangeRune", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(build, new[] { Enum.Parse(GameType("FloorObject"), source) });
            int Count(string key) => (int)type.GetProperty(key).GetValue(build);
            Assert.IsFalse(Trade());
            Assert.IsTrue(Store(source));
            Assert.IsFalse(Trade());
            Assert.AreEqual(1, Count(sourceCount));
            Assert.IsTrue(Store(source));
            Assert.IsTrue(Trade());
            Assert.AreEqual(0, Count(sourceCount));
            Assert.AreEqual(1, Count(targetCount));
            Assert.IsTrue(Store(source));
            Assert.IsTrue(Store(source));
            Assert.IsTrue(Store(target));
            Assert.IsFalse(Trade());
            Assert.AreEqual(2, Count(sourceCount));
            Assert.AreEqual(2, Count(targetCount));
        }

        [TestCase("Barrel", 7)]
        [TestCase("Ice", 12)]
        [TestCase("Chandelier", 18)]
        [TestCase("Horn", 5)]
        [TestCase("Forge", 16)]
        public void AchievementHasUnlockArtAndAReadableTip(string suffix, int floor)
        {
            var type = GameType("AchievementData");
            var asset = Resources.Load("Assets/Achivements/Field" + suffix, type);
            Assert.IsNotNull(asset);
            Assert.AreEqual(floor, type.GetProperty("RecommendedFloor").GetValue(asset));
            var pages = (Array)type.GetField("unlockPages").GetValue(asset);
            Assert.AreEqual(1, pages.Length);
            var page = pages.GetValue(0);
            Assert.IsNotNull(page.GetType().GetProperty("Icon").GetValue(page));
            var text = (string)page.GetType().GetField("tip").GetValue(page);
            Assert.LessOrEqual(text.Split('\n').Max(line => line.Length), 45);
        }
    }
}
