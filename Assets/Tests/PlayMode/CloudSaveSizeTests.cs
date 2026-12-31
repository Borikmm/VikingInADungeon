#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator LateGameCloudSaveFitsYandexBudget()
        {
            const int floor = 10001;
            const BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
            yield return LoadEndlessFloor(floor, 3308, 4000);
            var profile = ProfileForParty();
            var pack = Read(profile, "Pack");
            var journey = Read(pack, "Journey");
            yield return Until(() => (bool)Read(journey, "InProgress"), "saved endless turn");
            StringAssert.Contains("\"Floor\":" + floor, (string)Read(journey, "Checkpoint"));

            var achievements = Find("AchievementsManager");
            var progress = (IDictionary)Read(achievements, "progress");
            foreach (var quest in (IEnumerable)Read(achievements, "Catalog"))
            {
                string id = (string)Read(quest, "id");
                progress[id] = Read(quest, "maxProgress");
                Call(achievements, "Grant", quest);
                int reward = (int)Read(quest, "GoldReward");
                if (reward > 0) Call(profile, "SaveQuestGold", id, reward);
            }
            Call(achievements, "SaveProgress");
            int paid = ((IList)Read(Read(journey, "Income"), "Quests")).Count;
            Assert.Greater(paid, 0);

            GameType("TalentTree").GetMethod("RevealAll", hidden).Invoke(null, null);
            int talents = ((IList)Read(journey, "Talents")).Count;
            Assert.Greater(talents, 0);
            foreach (var enemy in Enum.GetValues(GameType("EnemyType")))
            {
                Call(profile, "RecordEncounter", enemy);
            }
            var stats = Read(pack, "Stats");
            stats.GetType().GetField("Floors").SetValue(stats, (long)floor - 1);
            stats.GetType().GetField("Rewards").SetValue(stats, (long)floor - 1);
            pack.GetType().GetField("HubName").SetValue(pack, "Ледяная гавань");
            var write = GameType("Expedition").GetMethod("WritePack", hidden);
            write.Invoke(null, null);
            int baseline = CloudPayloadBytes();

            // Receipts grow independently of the floor. Never use a real purchase token.
            var receipts = (IList)Read(pack, "PurchaseReceipts");
            for (int i = 0; i < 100; i++)
            {
                receipts.Add($"test-{i:D3}".PadRight(128, 'x'));
            }
            write.Invoke(null, null);
            int withReceipts = CloudPayloadBytes();
            Debug.Log($"Cloud save UTF-8: floor={floor}, achievements={progress.Count}, paid={paid}, " +
                $"talents={talents}, bytes={baseline}, with 100 synthetic 128-byte receipts={withReceipts}");
            Assert.GreaterOrEqual(withReceipts - baseline, 100 * 128);
            Assert.LessOrEqual(withReceipts, 200_000);
        }

        private int CloudPayloadBytes()
        {
            var read = GameType("GameInfoManager").GetMethod("ReadProfile", BindingFlags.Static | BindingFlags.NonPublic);
            var files = (Dictionary<string, string>)read.Invoke(null, new object[] { _profile });
            CollectionAssert.AreEquivalent(new[] { "gameInfo", "achievements", "achievementsOpen", "rewards" }, files.Keys);

            // Match JSON.stringify(JSON.parse(file)), including integral quest progress written as 1.0.
            var json = Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json", true);
            var parse = json.GetMethod("DeserializeObject", new[] { typeof(string), typeof(Type) });
            var serialize = json.GetMethod("SerializeObject", new[] { typeof(object) });
            string Compact(object value) => (string)serialize.Invoke(null, new[] { value });
            foreach (string key in files.Keys.ToArray())
            {
                var data = (Dictionary<string, object>)parse.Invoke(null,
                    new object[] { files[key], typeof(Dictionary<string, object>) });
                Assert.IsNotEmpty(data, key);
                foreach (string id in data.Keys.ToArray())
                {
                    if (data[id] is double number && number == Math.Truncate(number)) data[id] = (long)number;
                }
                files[key] = Compact(data);
            }
            StringAssert.Contains("Ледяная гавань", files["gameInfo"]);
            var vikingSave = new { schema = 1, id = Guid.NewGuid(), parent = Guid.NewGuid(), at = 1324567890000L, files };
            return Encoding.UTF8.GetByteCount(Compact(new { vikingSave }));
        }
    }
}
#endif
