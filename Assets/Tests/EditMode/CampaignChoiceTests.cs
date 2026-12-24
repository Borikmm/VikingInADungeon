#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Viking.Tests
{
    public sealed class CampaignChoiceTests
    {
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static readonly Type Record = Type.GetType("CampaignRecord, Assembly-CSharp", true);
        private static readonly Type Meeting = Type.GetType("FloorMeeting, Assembly-CSharp", true);
        private static readonly Type Book = Type.GetType("DataBook, Assembly-CSharp", true);

        private static object Load(string json)
        {
            object record = JsonUtility.FromJson(json, Record);
            Record.GetMethod("Restore", Internal).Invoke(record, null);
            return record;
        }

        private static object Get(object target, string field) => target.GetType().GetField(field).GetValue(target);
        private static bool StartAt(object record, int floor) =>
            (bool)Record.GetMethod("Start", Internal).Invoke(record, new object[] { floor });

        private static bool StartArena(object record, int floor, string path) =>
            (bool)Record.GetMethod("StartArena", Internal).Invoke(record, new object[]
            {
                floor, Enum.Parse(Type.GetType("HeroPath, Assembly-CSharp", true), path)
            });

        [Test]
        public void MigrationPreservesContinuationAndRejectedArenaStartsChangeNothing()
        {
            var record = Load(@"{""Hub"":true,""Roger"":5,""Meetings"":[1,2,3,4],""Start50"":{""Damage"":99},
                ""Passage"":{""Floor"":51,""Path"":2,""Damage"":6,""PowerRunes"":2,""ShieldRunes"":1,
                ""Bonus"":1,""Skills"":{""Ranks"":[1,0,0]}}}");
            record = Load(JsonUtility.ToJson(record));
            Assert.AreEqual(50, Get(record, "HighestBoss"));
            var oldRun = Get(record, "Passage");
            Assert.AreEqual(51, Get(oldRun, "Floor"));
            Assert.AreEqual(2, Get(oldRun, "PowerRunes"));
            Assert.AreEqual(1, ((int[])Get(Get(oldRun, "Skills"), "Ranks"))[0]);
            string before = JsonUtility.ToJson(record);
            foreach (int floor in new[] { 20, 50, 100, 21, 51 })
            {
                Assert.IsFalse(StartAt(record, floor));
            }
            foreach (int floor in new[] { 1, 21, 51, 100 })
            {
                Assert.IsFalse(StartArena(record, floor, "Guardian"));
            }
            Assert.IsFalse(StartArena(record, 20, "None"));
            Assert.IsFalse(StartArena(record, 50, "Sniper"));
            Assert.IsFalse(StartArena(record, 20, "Scout"));
            Assert.AreEqual(before, JsonUtility.ToJson(record));

            Assert.IsTrue(StartArena(record, 50, "Thrower"));
            var start = Get(record, "Passage");
            Assert.AreNotSame(oldRun, start);
            Assert.AreEqual(50, Get(start, "Floor"));
            Assert.AreEqual("Thrower", Get(start, "Path").ToString());
            Assert.AreEqual(false, Get(start, "Archer"));
            Assert.AreEqual(0, Get(start, "PowerRunes"));
            Assert.AreEqual(0, Get(start, "ShieldRunes"));
            Assert.AreEqual("None", Get(start, "Bonus").ToString());
            Assert.AreEqual(0, Get(record, "Roger"));
            CollectionAssert.AreEqual(new int[4], (int[])Get(record, "Meetings"));
            Assert.AreEqual(1, ((int[])Get(Get(oldRun, "Skills"), "Ranks"))[0]);
            Assert.IsTrue(StartAt(record, 1));
            Assert.IsNull(Get(record, "Passage"));
            Assert.IsTrue(StartArena(record, 20, "Guardian"));
            Assert.AreEqual(20, Get(Get(Load(JsonUtility.ToJson(record)), "Passage"), "Floor"));
        }

        [Test]
        public void ArenaRequiresVictoryAndFinalIsNeverAStart()
        {
            var fresh = Load("{}");
            Assert.IsFalse(StartArena(fresh, 20, "Berserker"));
            Assert.IsTrue(StartAt(fresh, 1));
            var first = Load(@"{""Hub"":true}");
            Assert.IsFalse(StartArena(first, 50, "Guardian"));
            Assert.IsTrue(StartArena(first, 20, "Guardian"));
            var final = Load(@"{""Hub"":true,""LastBoss"":100,""Levels"":[0,1,0]}");
            Assert.IsFalse(StartArena(final, 100, "Scout"));
            Assert.AreEqual(100, Get(final, "LastBoss"));
            Assert.IsTrue(StartArena(final, 50, "Scout"));
            Assert.AreEqual(0, Get(final, "LastBoss"));
            Assert.AreEqual(true, Get(Get(final, "Passage"), "Archer"));
            Assert.AreEqual("Scout", Get(Get(final, "Passage"), "Path").ToString());
        }

        [TestCase(20, "Guardian", 4, 3, 2, 1)]
        [TestCase(20, "Thrower", 4, 3, 2, 1)]
        [TestCase(20, "Berserker", 5, 3, 3, 1)]
        [TestCase(20, "Sniper", 3, 2, 2, 1)]
        [TestCase(20, "Scout", 3, 2, 2, 1)]
        [TestCase(50, "Guardian", 9, 8, 5, 2)]
        [TestCase(50, "Thrower", 9, 8, 5, 2)]
        [TestCase(50, "Berserker", 10, 8, 6, 2)]
        [TestCase(50, "Sniper", 8, 6, 4, 2)]
        [TestCase(50, "Scout", 8, 6, 4, 2)]
        public void ArenaOffersAFreshKitForEveryPath(int floor, string path, int health, int damage,
            int armor, int rank)
        {
            var record = Load(@"{""Hub"":true,""HighestBoss"":50,""Levels"":[0,1,0],
                ""Passage"":{""Floor"":51,""Path"":1,""PowerRunes"":2,""Skills"":{""Ranks"":[1,1]}}}");
            Assert.IsTrue(StartArena(record, floor, path));
            var kit = Get(record, "Passage");
            Assert.AreEqual(floor, Get(kit, "Floor"));
            Assert.AreEqual(path, Get(kit, "Path").ToString());
            Assert.AreEqual(path is "Sniper" or "Scout", Get(kit, "Archer"));
            Assert.AreEqual(health, Get(kit, "Health"));
            Assert.AreEqual(damage, Get(kit, "Damage"));
            Assert.AreEqual(armor, Get(kit, "Armor"));
            Assert.AreEqual(rank, Get(kit, "Attack"));
            Assert.AreEqual(rank, Get(kit, "Support"));
            Assert.AreEqual(rank, Get(kit, "Speed"));
            Assert.AreEqual(0, Get(kit, "PowerRunes"));
            Assert.AreEqual(0, Get(kit, "ShieldRunes"));
            Assert.IsTrue(Array.TrueForAll((int[])Get(Get(kit, "Skills"), "Ranks"), value => value == 0));
        }

        [Test]
        public void MeetingPriorityBoundariesAndCapsExcludeBossesAndRecruitedHeroes()
        {
            var data = Book.GetField("_data", Static);
            var saved = data.GetValue(null);
            var rng = UnityEngine.Random.state;
            try
            {
                var options = new Dictionary<string, string>
                {
                    ["event.forge.chance"] = "100",
                    ["event.forge.last"] = "36",
                    ["event.forge.limit"] = "1",
                    ["rescue.chance"] = "100"
                };
                data.SetValue(null, options);
                var record = Load(@"{""Hub"":true,""Levels"":[0,1,1]}");
                int Draw(int floor, bool unlocked = true) => (int)Meeting.GetMethod("Draw", Static)
                    .Invoke(null, new object[] { record, floor, unlocked });
                Assert.AreEqual(-1, Draw(24));
                Assert.AreEqual(0, Draw(25));
                Assert.AreEqual(0, Draw(26, false));
                Assert.AreEqual(3, Draw(26));
                Assert.AreEqual(3, Draw(36));
                Assert.AreEqual(0, Draw(37));
                Assert.AreEqual(-1, Draw(50));
                Assert.AreEqual(-1, Draw(100));
                options["event.forge.priority"] = "0";
                Assert.AreEqual(0, Draw(26));
                options["event.bjorn.weight"] = "0";
                Assert.AreEqual(3, Draw(26));
                ((int[])Get(record, "Meetings"))[3] = 1;
                Assert.AreEqual(-1, Draw(26));
                options["event.forge.limit"] = "0";
                options["event.forge.chance"] = "0";
                Assert.AreEqual(-1, Draw(26));
                options["event.bjorn.weight"] = "1";
                options["rescue.chance"] = "0";
                Assert.AreEqual(-1, Draw(26));
            }
            finally
            {
                data.SetValue(null, saved);
                UnityEngine.Random.state = rng;
            }
        }
    }
}
#endif
