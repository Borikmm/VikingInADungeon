#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Viking.Tests
{
    public sealed partial class DungeonFlowTests
    {
        [UnityTest]
        public IEnumerator TextStylesPreserveWorkbookValuesAndTalentKeys()
        {
            yield return LoadDamageHero("{}", false);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var book = GameType("DataBook");
            var data = (IDictionary)book.GetField("_data", flags).GetValue(null);
            var styles = GameType("GameTextStyle");
            string Key(object value) => (string)styles.GetMethod("Key", flags).Invoke(null, new[] { value });
            string Description()
            {
                var entry = ((string, string, string))GameType("EnemyAlmanac").GetMethod("ReadEntry", flags)
                    .Invoke(null, new[] { Enum.Parse(GameType("EnemyType"), "brute") });
                return entry.Item2;
            }
            const string line = "EnemyAlmanac.19";
            try
            {
                string original = Description();
                data[line] = original + "!";
                foreach (var key in new[] { line, "feat.Hunger.info1", "card.fury1.info" })
                {
                    data["size." + key] = "43";
                    data["color." + key] = "#37BBC0";
                }
                styles.GetMethod("Load", flags).Invoke(null, new object[] { data });
                Assert.AreEqual(original + "!", Description());
                Assert.AreEqual(line, Key(Description()));
                Assert.IsNull(Key(new string(Description().ToCharArray())), "An unrelated identical label must keep its style");
                var area = new GameObject("Style", typeof(RectTransform)).GetComponent<RectTransform>();
                area.SetParent(GameObject.Find("Canvas").transform, false);
                area.sizeDelta = new Vector2(1920, 640);
                var label = (Component)GameType("SagaMenu").GetMethod("Label", flags)
                    .Invoke(null, new object[] { area, Description(), 28f, Color.white });
                yield return null;
                var characters = (Array)Read(Read(label, "textInfo"), "characterInfo");
                Assert.That((float)Read(characters.GetValue(0), "pointSize"), Is.EqualTo(43f).Within(.1f));
                Assert.AreEqual(new Color32(55, 187, 192, 255), Read(characters.GetValue(0), "color"));
                Assert.AreEqual(data[line], Read(label, "text"));
                var filter = Read(label, "textPreprocessor");
                var feat = GameType("Feats").GetMethod("Info", flags).Invoke(null,
                    new[] { Enum.Parse(GameType("Feat"), "Hunger"), 1 });
                var card = GameType("VikingRewardsManager").GetMethod("TalentInfo", flags).Invoke(null,
                    new[] { Enum.Parse(GameType("HeroPath"), "Berserker"), Enum.Parse(GameType("PathTalent"), "Attack"), 1 });
                foreach (var (value, key) in new[] { (feat, "feat.Hunger.info1"), (card, "card.fury1.info") })
                {
                    string description = (string)Read(value, "Description");
                    Assert.AreEqual(key, Key(description));
                    StringAssert.DoesNotContain("{0}", description);
                    StringAssert.StartsWith("<size=43><color=#37BBC0>", (string)Call(filter, "PreprocessText", description));
                }
                data.Remove("size." + line);
                data.Remove("color." + line);
                styles.GetMethod("Register", flags).Invoke(null, new object[] { data, line });
                Assert.AreEqual(data[line], Call(filter, "PreprocessText", Description()));
                UnityEngine.Object.Destroy(area.gameObject);
            }
            finally
            {
                book.GetMethod("Reload").Invoke(null, null);
            }
        }
    }
}
#endif
