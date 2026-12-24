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

        [Test]
        public void MigrationPreservesARealContinuationAndCopiesOnlyTheBuildToTheArena()
        {
            var record = Load(@"{""Hub"":true,""Roger"":5,""Meetings"":[1,2,3,4],""Passage"":
                {""Floor"":51,""Path"":2,""Damage"":6,""PowerRunes"":2,""ShieldRunes"":1,""Bonus"":1,
                ""Skills"":{""Ranks"":[1,0,0]}}}");
            record = Load(JsonUtility.ToJson(record));
            Assert.AreEqual(50, Get(record, "HighestBoss"));
            Assert.AreEqual(51, Get(Get(record, "Passage"), "Floor"));
            Assert.AreEqual(2, Get(Get(record, "Passage"), "PowerRunes"));
            Assert.IsFalse(StartAt(record, 100));
            Assert.IsFalse(StartAt(record, 51));
            Assert.IsFalse(StartAt(record, 21));
            Assert.AreEqual(5, Get(record, "Roger"));
            Assert.IsTrue(StartAt(record, 50));
            var start = Get(record, "Passage");
            Assert.AreEqual(50, Get(start, "Floor"));
            Assert.AreEqual(6, Get(start, "Damage"));
            Assert.AreEqual(0, Get(start, "PowerRunes"));
            Assert.AreEqual(0, Get(start, "ShieldRunes"));
            Assert.AreEqual("None", Get(start, "Bonus").ToString());
            Assert.AreEqual(0, Get(record, "Roger"));
            CollectionAssert.AreEqual(new int[4], (int[])Get(record, "Meetings"));
            int[] ranks = (int[])Get(Get(start, "Skills"), "Ranks");
            Assert.AreEqual(1, ranks[0]);
            ranks[0] = 0;
            Assert.AreEqual(1, ((int[])Get(Get(Get(record, "Start50"), "Skills"), "Ranks"))[0]);
            Assert.IsTrue(StartAt(record, 1));
            Assert.IsNull(Get(record, "Passage"));
            Assert.IsTrue(StartAt(record, 20));
            Assert.AreEqual(20, Get(Get(record, "Passage"), "Floor"));
            Assert.AreEqual(20, Get(Get(Load(JsonUtility.ToJson(record)), "Passage"), "Floor"));
        }

        [Test]
        public void ArenaRequiresVictoryAndFinalIsNeverAStart()
        {
            var fresh = Load("{}");
            Assert.IsFalse(StartAt(fresh, 20));
            Assert.IsTrue(StartAt(fresh, 1));
            var first = Load(@"{""Hub"":true}");
            Assert.IsFalse(StartAt(first, 50));
            Assert.IsTrue(StartAt(first, 20));
            var final = Load(@"{""Hub"":true,""LastBoss"":100}");
            Assert.IsFalse(StartAt(final, 100));
            Assert.IsTrue(StartAt(final, 50));
            Assert.AreEqual(0, Get(final, "LastBoss"));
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
