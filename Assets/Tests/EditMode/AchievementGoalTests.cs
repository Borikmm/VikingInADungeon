using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace VikingInADungeon.Tests
{
    public sealed class AchievementGoalTests
    {
        private static readonly Type Data = Type.GetType("AchievementData, Assembly-CSharp", true);
        private static readonly Type Goal = Type.GetType("AchievementGoal, Assembly-CSharp", true);
        private static readonly Type Path = Type.GetType("HeroPath, Assembly-CSharp", true);
        private readonly Dictionary<string, float> _progress = new();
        private readonly Dictionary<string, bool> _open = new();
        private Array _catalog;

        [SetUp]
        public void LoadCatalog()
        {
            _progress.Clear();
            _open.Clear();
            var assets = Resources.LoadAll("Assets/Achivements", Data);
            _catalog = Array.CreateInstance(Data, assets.Length);
            for (int i = 0; i < assets.Length; i++)
            {
                var asset = assets[i];
                _catalog.SetValue(asset, i);
                string id = (string)Data.GetField("id").GetValue(asset);
                _progress.Add(id, 0);
                _open.Add(id, (bool)Data.GetField("startArchivement").GetValue(asset));
            }
        }

        private string[] Goals(int floor, string path = "None", bool isArcher = false)
        {
            var recommend = Goal.GetMethod("Recommend", BindingFlags.Static | BindingFlags.NonPublic);
            var args = new object[] { _catalog, _progress, _open, isArcher, Enum.Parse(Path, path), floor };
            var result = (IEnumerable)recommend.Invoke(null, args);
            return result.Cast<object>().Select(item => (string)Goal.GetProperty("Id").GetValue(item)).ToArray();
        }

        [Test]
        public void FreshProfileHasThreeActionableGoalsWithoutSpoilers()
        {
            CollectionAssert.AreEqual(new[] { "FirstBlood", "Stage4", "Stage5" }, Goals(1));
            _progress["FirstBlood"] = 1;
            _open["BreakCrate"] = true;
            CollectionAssert.DoesNotContain(Goals(1), "BreakCrate");
            CollectionAssert.AreEqual(new[] { "BreakCrate", "Stage4", "Stage5" }, Goals(2));
            _progress["BreakCrate"] = 1;
            _open["FirstLoot"] = true;
            _progress["FirstLoot"] = 2;
            Assert.AreEqual("FirstLoot", Goals(2).First());
            Assert.IsEmpty(Goals(20));
        }

        [Test]
        public void PathReminderComesAfterThrowAndLastsThroughFloorFour()
        {
            _progress["FirstBlood"] = 1;
            CollectionAssert.DoesNotContain(Goals(3), "RewardScroll");
            _progress["Stage4"] = 1;
            CollectionAssert.Contains(Goals(4), "RewardScroll");
            CollectionAssert.DoesNotContain(Goals(5), "RewardScroll");
        }

        [Test]
        public void HeroAndWeaponFilterOutUnusableActions()
        {
            _open["ArcherKnife"] = true;
            _progress["FirstBlood"] = _progress["RewardScroll"] = 1;
            var guardian = Goals(4, "Guardian");
            CollectionAssert.DoesNotContain(guardian, "DoubleStrike");
            CollectionAssert.DoesNotContain(guardian, "ArcherKnife");
            CollectionAssert.DoesNotContain(guardian, "Kill10Range");
            CollectionAssert.Contains(Goals(4, "Berserker"), "DoubleStrike");
            _progress["Stage4"] = 1;
            CollectionAssert.Contains(Goals(2), "Kill10Range");
            CollectionAssert.Contains(Goals(2), "Stage5");
            _progress["Stage5"] = 1;
            CollectionAssert.DoesNotContain(Goals(5, "Thrower"), "Kill10Range");
            Assert.AreEqual("ArcherKnife", Goals(2, "None", true).First());
        }

        [TestCase("Berserker", "BerserkerAxe", "DoubleStrike")]
        [TestCase("Guardian", "GuardianBlock", "GuardianShield")]
        [TestCase("Thrower", "ThrowerReturn", "ThrowerHit")]
        [TestCase("Sniper", "SniperAim", "SniperShot")]
        [TestCase("Scout", "ScoutArrow", "ScoutShot")]
        public void AfterChoiceOnlyThisPathsFiveAchievementsAreShown(string path, string first, string second)
        {
            bool archer = path is "Sniper" or "Scout";
            var talent = path + "Talent";
            var kills = path + "Kills";
            var boss = path + "Boss";
            CollectionAssert.AreEqual(new[] { first, second, talent }, Goals(4, path, archer));
            _progress[first] = _progress[second] = 100;
            _progress[talent] = 1;
            CollectionAssert.AreEqual(new[] { talent, kills, boss }, Goals(9, path, archer));
            _progress[talent] = 2;
            _progress[kills] = 60;
            CollectionAssert.AreEqual(new[] { boss }, Goals(19, path, archer));
            Assert.IsEmpty(Goals(20, path, archer));
            _progress[boss] = 1;
            Assert.IsEmpty(Goals(4, path, archer));
            CollectionAssert.DoesNotContain(Goals(2, "None", archer), talent);
        }

        [Test]
        public void AlmostCompleteCounterOutranksDistantMilestoneAndRollsOver()
        {
            _progress["FirstBlood"] = _progress["RewardScroll"] = _progress["Stage4"] = _progress["Stage5"] = 1;
            _open["Stage10"] = true;
            _progress["Kill20"] = _progress["Kill50"] = _progress["Kill100"] = 19;
            var goals = Goals(6);
            Assert.AreEqual("Kill20", goals.First());
            CollectionAssert.DoesNotContain(goals, "Kill50");
            _progress["Kill20"] = _progress["Kill50"] = _progress["Kill100"] = 20;
            goals = Goals(6);
            CollectionAssert.Contains(goals, "Kill50");
            CollectionAssert.DoesNotContain(goals, "Kill20");
            CollectionAssert.DoesNotContain(goals, "Kill100");
        }

        [Test]
        public void CompletedProfileDoesNotSuggestDamageOrRepeatAchievements()
        {
            foreach (var id in _open.Keys.ToArray())
            {
                _open[id] = true;
                _progress[id] = id.StartsWith("Get", StringComparison.Ordinal) ? 0 : 100;
            }
            Assert.IsEmpty(Goals(12, "Berserker"));
        }
    }
}
