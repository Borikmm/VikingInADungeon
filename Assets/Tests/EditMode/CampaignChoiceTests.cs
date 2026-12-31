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
            foreach (int floor in new[] { 0, 20, 50, 100, 21, 51, 101, 10001 })
            {
                Assert.IsFalse(StartAt(record, floor));
                Assert.AreEqual(before, JsonUtility.ToJson(record));
            }
            Assert.IsTrue(StartAt(record, 1));
            Assert.IsNull(Get(record, "Passage"));
            Assert.AreEqual(0, Get(record, "Roger"));
            Assert.AreEqual(50, Get(record, "HighestBoss"));
        }

        [TestCase(21)]
        [TestCase(51)]
        public void OldPreparationKeepsOnlyEarnedUpgrades(int floor)
        {
            var record = Load(@"{""DraftStep"":5,""HighestBoss"":50,""Passage"":{""Floor"":" + floor +
                @",""Path"":2,""Damage"":3,""Health"":1}}");
            var kit = Get(record, "Passage");
            Assert.AreEqual(floor, Get(kit, "Floor"));
            Assert.AreEqual(3, Get(kit, "Damage"));
            Assert.AreEqual(1, Get(kit, "Health"));
            Assert.AreEqual("Guardian", Get(kit, "Path").ToString());
            StringAssert.DoesNotContain("DraftStep", JsonUtility.ToJson(record));
        }

        [Test]
        public void FavoritePathIgnoresClosedPathsAndUsesLastAvailableChoiceForATie()
        {
            var type = Type.GetType("SagaStats, Assembly-CSharp", true);
            var path = Type.GetType("HeroPath, Assembly-CSharp", true);
            var stats = Activator.CreateInstance(type);
            string Favorite() => type.GetProperty("FavoritePath", Internal).GetValue(stats).ToString();
            void Choose(string name) => type.GetMethod("Choose", Internal).Invoke(stats, new[] { Enum.Parse(path, name) });
            for (int i = 0; i < 10; i++) type.GetMethod("Begin", Internal).Invoke(stats, new object[] { false });
            Choose("None");
            Assert.AreEqual("None", Favorite());
            Choose("Guardian");
            Choose("Scout");
            Assert.AreEqual("Guardian", Favorite());
            Choose("Scout");
            Choose("Thrower");
            stats = JsonUtility.FromJson(JsonUtility.ToJson(stats), type);
            Assert.AreEqual("Thrower", Favorite());
            Choose("Guardian");
            Assert.AreEqual("Guardian", Favorite());
        }

        [Test]
        public void FavoriteIgnoresArcherRunsWithoutErasingThem()
        {
            var type = Type.GetType("SagaStats, Assembly-CSharp", true);
            var stats = Activator.CreateInstance(type);
            bool Archer() => (bool)type.GetProperty("FavoriteArcher", Internal).GetValue(stats);
            void Start(bool bow) => type.GetMethod("Begin", Internal).Invoke(stats, new object[] { bow });
            Start(false);
            Start(true);
            Assert.IsFalse(Archer());
            Start(true);
            Start(false);
            Assert.IsFalse(Archer());
            Start(true);
            Start(true);
            Start(false);
            stats = JsonUtility.FromJson(JsonUtility.ToJson(stats), type);
            Assert.IsFalse(Archer());
            Assert.AreEqual(3L, Get(stats, "Vikings"));
            Assert.AreEqual(4L, Get(stats, "Archers"));
        }

        [TestCase(true, 0)]
        [TestCase(false, 4)]
        [TestCase(false, 5)]
        public void ClosedClassCannotResumeEvenWithAnUnlockedCompanion(bool archer, int path)
        {
            var record = Load(@"{""HighestBoss"":100,""BestFloor"":101,""Gems"":12,""LastBoss"":100,
                ""Levels"":[0,3,0],""Selected"":1,""Checkpoint"":""old turn"",
                ""Passage"":{""Floor"":101,""Path"":" + path + @",""Archer"":" +
                (archer ? "true" : "false") + "}}");
            Assert.IsNull(Get(record, "Passage"));
            Assert.IsNull(Get(record, "Checkpoint"));
            Assert.AreEqual(0, Get(record, "LastBoss"));
            Assert.AreEqual(101, Get(record, "BestFloor"));
            Assert.AreEqual(12, Get(record, "Gems"));
            Assert.AreEqual(1, Get(record, "Selected"));
            Assert.AreEqual(3, ((int[])Get(record, "Levels"))[1]);
        }

        [Test]
        public void EndlessSaveAndCompanionTimerOutliveTheFinalArena()
        {
            var record = Load(@"{""HighestBoss"":100,""BestFloor"":12003,""Ready"":[12010,0,0],
                ""Passage"":{""Floor"":12004,""Path"":2,""Health"":415}}");
            Assert.AreEqual(12003, Get(record, "BestFloor"));
            Assert.AreEqual(12004, Get(Get(record, "Passage"), "Floor"));
            Assert.AreEqual(12010, ((int[])Get(record, "Ready"))[0]);
            Assert.AreEqual(true, Get(record, "Hub"));
            Assert.IsTrue(StartAt(record, 1));
            Assert.AreEqual(12003, Get(record, "BestFloor"));
            Assert.IsNull(Get(record, "Passage"));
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
