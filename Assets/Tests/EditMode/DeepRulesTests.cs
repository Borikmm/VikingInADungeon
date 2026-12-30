#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Random = UnityEngine.Random;

namespace VikingInADungeon.Tests
{
    public sealed class DeepRulesTests
    {
        private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static object Rule(string name, params object[] args) =>
            Game("DeepRules").GetMethod(name, Static).Invoke(null, args);
        private static object Call(object owner, string method, params object[] args) =>
            owner.GetType().GetMethod(method, Internal | BindingFlags.Public).Invoke(owner, args);

        [TestCase(99, "None", false)]
        [TestCase(100, "None", false)]
        [TestCase(101, "None", false)]
        [TestCase(104, "None", false)]
        [TestCase(105, "None", true)]
        [TestCase(110, "Bearer", true)]
        [TestCase(120, "Rain", true)]
        [TestCase(121, "None", false)]
        [TestCase(130, "Hunt", true)]
        [TestCase(140, "Bearer", true)]
        [TestCase(141, "None", false)]
        [TestCase(150, "Rain", true)]
        [TestCase(200, "Bearer", true)]
        [TestCase(1001, "None", false)]
        public void EventsUseTheActualFloor(int floor, string trial, bool guaranteed)
        {
            Assert.AreEqual(trial, Rule("Trial", floor).ToString());
            Assert.AreEqual(guaranteed, Rule("Guaranteed", floor));
            Assert.AreEqual(6, Rule("Guard", 8));
            Assert.AreEqual(7, Rule("Guard", 9));
            Assert.AreEqual(1610612736, Rule("Guard", int.MaxValue));
        }

        [TestCase("HuntSeal", 2, 3)]
        [TestCase("ThunderRing", 2, 2)]
        [TestCase("SmokeTrail", 1, 3)]
        [TestCase("ReturnBanner", 3, 1)]
        [TestCase("FlameLegacy", 3, 2)]
        public void OneWorkbookRowScalesOnlyPower(string id, int factor, int uses)
        {
            var feat = Enum.Parse(Game("Feat"), id);
            var skills = JsonUtility.FromJson("{\"Ranks\":[1,0]}", Game("RunSkills"));
            for (int i = 1; i <= 20; i++)
            {
                Assert.IsTrue((bool)Call(skills, "Learn", feat));
                Assert.AreEqual(factor * i, Call(skills, "Power", feat));
                Assert.AreEqual(uses, Call(skills, "Remaining", feat));
            }
            for (int left = uses; left > 0; left--) Assert.IsTrue((bool)Call(skills, "Spend", feat));
            Assert.IsFalse((bool)Call(skills, "Spend", feat));
            var copy = Call(skills, "Copy");
            Assert.AreEqual(20, Call(copy, "Rank", feat));
            Assert.AreEqual(uses, Call(copy, "Remaining", feat));
            ((int[])Game("RunSkills").GetField("Ranks").GetValue(copy))[Convert.ToInt32(feat)] = int.MaxValue;
            Assert.AreEqual(int.MaxValue, Call(copy, "Power", feat));
            Assert.IsFalse((bool)Call(copy, "Learn", feat));
            Assert.AreEqual("X", Game("Feats").GetMethod("RankText", Static).Invoke(null, new object[] { 10 }));
            Assert.AreEqual("11", Game("Feats").GetMethod("RankText", Static).Invoke(null, new object[] { 11 }));
        }

        [Test]
        public void RerollOnlySwapsUnseenLegacyAndDoesNotAdvanceTheCycle()
        {
            var state = Random.state;
            try
            {
                Random.InitState(714);
                var skills = Activator.CreateInstance(Game("RunSkills"));
                var order = Game("RunSkills").GetField("LegacyOrder");
                var index = Game("RunSkills").GetField("LegacyIndex");
                string Current() => ((Array)order.GetValue(skills)).GetValue((int)index.GetValue(skills)).ToString();
                var seen = new HashSet<string>();
                for (int i = 0; i < 5; i++)
                {
                    int floor = 105 + i * 5;
                    Rule("Prepare", skills, floor, false);
                    string old = Current();
                    Rule("Prepare", skills, floor, true);
                    string now = Current();
                    Assert.AreEqual(i == 4, now == old);
                    Assert.IsTrue(seen.Add(now));
                    Assert.AreEqual(i, index.GetValue(skills));
                    skills = JsonUtility.FromJson(JsonUtility.ToJson(Call(skills, "Copy")), Game("RunSkills"));
                    Rule("Prepare", skills, floor, false);
                    Assert.AreEqual(now, Current());

                    var deck = Activator.CreateInstance(Game("TalentOffers"), true);
                    Game("TalentOffers").GetProperty("Skills", Internal).SetValue(deck, skills);
                    Game("TalentOffers").GetProperty("GuaranteeEpic", Internal).SetValue(deck, true);
                    var picked = new List<string>();
                    foreach (var legacy in (Array)order.GetValue(skills))
                    {
                        var tier = Game("Feats").GetMethod("RarityOf").Invoke(null, new[] { legacy, 1 });
                        Call(deck, "Add", "feat." + legacy, tier, true, (Action)(() => picked.Add(legacy.ToString())));
                    }
                    Call(deck, "Deal", floor, 3);
                    Assert.AreEqual(now, picked[0]);
                    Assert.AreEqual(3, new HashSet<string>(picked).Count);
                    Assert.IsTrue(picked.Contains("HuntSeal") || picked.Contains("ThunderRing"));
                    Rule("Advance", skills, floor);
                    Rule("Prepare", skills, floor + 1, false);
                }
                Assert.IsNull(order.GetValue(skills));
                Assert.AreEqual(0, index.GetValue(skills));
            }
            finally { Random.state = state; }
        }
    }
}
#endif
