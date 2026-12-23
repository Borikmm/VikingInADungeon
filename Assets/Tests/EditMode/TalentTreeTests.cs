#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Viking.Tests
{
    public sealed class TalentTreeTests
    {
        private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly Type Tree = Type.GetType("TalentTree, Assembly-CSharp", true);
        private static readonly Type Campaign = Type.GetType("CampaignRecord, Assembly-CSharp", true);
        private static readonly Type Run = Type.GetType("Descent, Assembly-CSharp", true);
        private object _history;

        [SetUp]
        public void SetUp()
        {
            _history = Activator.CreateInstance(Campaign);
        }

        private T Field<T>(string name) => (T)Campaign.GetField(name).GetValue(_history);
        private static T Read<T>(object node, string name) => (T)node.GetType().GetProperty(name).GetValue(node);
        private static string Id(object node) => Read<string>(node, "Id");
        private static bool Known(object node) => Read<bool>(node, "Known");
        private static bool Active(object node) => Read<bool>(node, "Active");
        private static string Parent(object node) => Read<string>(node, "ParentId");
        private static object Blank(bool archer = false) => JsonUtility.FromJson(archer ? "{\"Archer\":true}" : "{}", Run);

        private Dictionary<string, object> Nodes(object run)
        {
            var entries = (IEnumerable)Tree.GetMethod("Build", Static).Invoke(null, new[] { run, _history });
            return entries.Cast<object>().ToDictionary(Id);
        }

        private void Load(string data)
        {
            _history = JsonUtility.FromJson(data, Campaign);
            Campaign.GetMethod("Restore", Internal).Invoke(_history, null);
        }

        [TestCase(false, "viking", 22)]
        [TestCase(true, "archer", 17)]
        public void PreviewShowsOnlyTheHeroAndDoesNotSaveAnything(bool archer, string hero, int total)
        {
            var nodes = Nodes(Blank(archer));
            Assert.AreEqual(total, nodes.Count);
            Assert.IsNull(Parent(nodes[hero]));
            Assert.IsTrue(Known(nodes[hero]) && Active(nodes[hero]));
            foreach (var node in nodes.Values.Where(n => Id(n) != hero))
            {
                Assert.IsTrue(nodes.ContainsKey(Parent(node)));
                Assert.IsFalse(Known(node) || Active(node));
                foreach (string key in new[] { "Name", "Effect", "Description", "Duration", "Warning", "Icon" })
                {
                    Assert.IsNull(Read<object>(node, key), Id(node) + " " + key);
                }
            }
            Assert.IsEmpty(Field<List<string>>("Talents"));
        }

        [Test]
        public void IndependentBranchesAndRanksKeepOnlyActualChoices()
        {
            var run = JsonUtility.FromJson("{\"Path\":2,\"Support\":2,\"Speed\":1,\"Health\":3,\"Armor\":2,\"Damage\":4}", Run);
            var nodes = Nodes(run);
            CollectionAssert.AreEquivalent(new[] { "viking", "guardian", "bastion1", "bastion2", "speed1", "heart", "armor", "edge" },
                nodes.Values.Where(Active).Select(Id).ToArray());
            Assert.AreEqual("guardian", Parent(nodes["riposte1"]));
            Assert.AreEqual("guardian", Parent(nodes["bastion1"]));
            Assert.AreEqual("bastion1", Parent(nodes["bastion2"]));
            Assert.AreEqual(2, Read<int>(nodes["bastion2"], "Rank"));
            Assert.AreEqual("speed1", Parent(nodes["speed2"]));
            Assert.AreEqual(3, Read<int>(nodes["heart"], "Count"));
            Assert.AreEqual(2, Read<int>(nodes["armor"], "Count"));
            Assert.AreEqual(4, Read<int>(nodes["edge"], "Count"));
            Assert.IsFalse(Known(nodes["riposte1"]));
            Assert.IsFalse(Known(nodes["speed2"]));
            Assert.IsFalse(nodes.ContainsKey("ward") || nodes.ContainsKey("dash") || nodes.ContainsKey("heal2"));
        }

        [Test]
        public void OldCheckpointRestoresProvenChoicesAndLosingTheRunKeepsKnowledge()
        {
            Load("{\"Hub\":true,\"Roger\":2,\"RogerPower\":2,\"Passage\":{\"Floor\":21,\"Archer\":true,\"Path\":5,\"Attack\":1,\"Damage\":2}}");
            var nodes = Nodes(Field<object>("Passage"));
            Assert.IsTrue(Active(nodes["movingShot1"]));
            Assert.IsFalse(Known(nodes["movingShot2"]));
            Assert.IsTrue(Active(nodes["roger"]));
            CollectionAssert.AreEquivalent(new[] { "scout", "movingShot1", "edge", "roger" }, Field<List<string>>("Talents"));
            Campaign.GetMethod("ClearRun", Internal).Invoke(_history, null);
            Load(JsonUtility.ToJson(_history));
            var later = Nodes(Blank(true));
            Assert.IsTrue(Known(later["movingShot1"]));
            Assert.IsNotEmpty(Read<string>(later["movingShot1"], "Description"));
            Assert.IsFalse(Active(later["movingShot1"]));
            Assert.IsTrue(Known(later["roger"]));
            Assert.IsFalse(Active(later["roger"]));
            Assert.AreEqual(0, Field<int>("RogerUpgrades"));
            var viking = Nodes(Blank());
            Assert.IsTrue(Known(viking["edge"]));
            Assert.IsFalse(Active(viking["edge"]));
            Assert.IsFalse(viking.ContainsKey("scout"));
        }

        [Test]
        public void InvalidCheckpointDoesNotRevealTalentNames()
        {
            Load("{\"Hub\":true,\"Passage\":{\"Floor\":105,\"Path\":2,\"Attack\":1}}");
            Assert.IsEmpty(Field<List<string>>("Talents"));
            Assert.IsFalse(Known(Nodes(Blank())["riposte1"]));
        }

        [Test]
        public void DemoRevealsBothHeroesOnceWithoutGivingAnyCombatUpgrades()
        {
            var reveal = Tree.GetMethod("Reveal", Static);
            foreach (bool archer in new[] { false, true })
            {
                var run = Blank(archer);
                var args = new object[] { _history, run, false };
                Assert.IsTrue((bool)reveal.Invoke(null, args));
                Assert.IsFalse((bool)reveal.Invoke(null, args));
                var nodes = Nodes(run);
                Assert.IsTrue(nodes.Values.All(Known));
                Assert.AreEqual(1, nodes.Values.Count(Active));
            }
            Assert.AreEqual(31, Field<List<string>>("Talents").Count);
            SetUp();
            Assert.AreEqual(1, Nodes(Blank()).Values.Count(Known));
        }
    }
}
#endif
