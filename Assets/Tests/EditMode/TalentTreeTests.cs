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

        [TestCase(false, "viking", 70)]
        [TestCase(true, "archer", 40)]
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
        public void EveryTalentHasItsOwnSpriteAcrossBothTrees()
        {
            var icons = new Dictionary<string, (string texture, Rect rect)>();
            foreach (bool archer in new[] { false, true })
            {
                var run = Blank(archer);
                Tree.GetMethod("Reveal", Static).Invoke(null, new object[] { _history, run, false });
                foreach (var node in Nodes(run).Values.Where(n => Read<int>(n, "Rank") > 0))
                {
                    string key = Id(node).TrimEnd('1', '2', '3', '4');
                    var icon = Read<Sprite>(node, "Icon");
                    Assert.IsNotNull(icon, Id(node));
                    bool legacy = key is "feat.HuntSeal" or "feat.ThunderRing" or "feat.SmokeTrail" or
                        "feat.ReturnBanner" or "feat.FlameLegacy";
                    Assert.AreEqual(legacy ? "Legacy" : key is "feat.CheatDeath" or "feat.Thor" ? "TempleParts" : "Talents",
                        icon.texture.name, Id(node));
                    var source = (icon.texture.name, icon.rect);
                    if (icons.TryGetValue(key, out var previous))
                    {
                        Assert.AreEqual(previous, source, Id(node));
                    }
                    else
                    {
                        Assert.IsFalse(icons.ContainsValue(source), Id(node));
                        icons.Add(key, source);
                    }
                }
            }
            Assert.AreEqual(52, icons.Count);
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
            Load("{\"Hub\":true,\"Roger\":2,\"RogerPower\":2,\"Passage\":{\"Floor\":21,\"Path\":2,\"Attack\":1,\"Damage\":2}}");
            Assert.IsNotNull(Field<object>("Passage"));
            var nodes = Nodes(Field<object>("Passage"));
            Assert.IsTrue(Active(nodes["riposte1"]));
            Assert.IsFalse(Known(nodes["riposte2"]));
            Assert.AreEqual(2, Read<int>(nodes["roger"], "Count"));
            CollectionAssert.AreEquivalent(new[] { "guardian", "riposte1", "edge", "roger" }, Field<List<string>>("Talents"));
            Campaign.GetMethod("ClearRun", Internal).Invoke(_history, null);
            Load(JsonUtility.ToJson(_history));
            var later = Nodes(Blank());
            Assert.IsTrue(Known(later["riposte1"]));
            Assert.IsNotEmpty(Read<string>(later["riposte1"], "Description"));
            Assert.IsFalse(Active(later["riposte1"]));
            Assert.IsTrue(Known(later["roger"]));
            Assert.IsFalse(Active(later["roger"]));
            Assert.AreEqual(0, Field<int>("RogerUpgrades"));
            var archer = Nodes(Blank(true));
            Assert.IsTrue(Known(archer["edge"]));
            Assert.IsFalse(Active(archer["edge"]));
            Assert.IsFalse(archer.ContainsKey("guardian"));
        }

        [Test]
        public void ClosedArcherDoesNotActivateAnOldCheckpointOrItsRogerCards()
        {
            Load("{\"Hub\":true,\"Roger\":2,\"RogerPower\":2,\"Levels\":[0,1,3],\"Talents\":[\"edge\"]," +
                 "\"Passage\":{\"Floor\":21,\"Archer\":true,\"Path\":5,\"Attack\":1,\"Damage\":2}}");
            Assert.IsNull(Field<object>("Passage"));
            Assert.AreEqual(0, Field<int>("RogerUpgrades"));
            Assert.AreEqual(0, Field<int>("Roger"));
            Assert.AreEqual(0, Field<int>("RogerPower"));
            CollectionAssert.AreEqual(new[] { 0, 1, 3 }, Field<int[]>("Levels"));
            CollectionAssert.AreEqual(new[] { "edge" }, Field<List<string>>("Talents"));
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
            Assert.AreEqual(79, Field<List<string>>("Talents").Count);
            SetUp();
            Assert.AreEqual(1, Nodes(Blank()).Values.Count(Known));
        }

        [Test]
        public void ThrowerRemembersFourAgilityRanksWithoutRevealingAnyOtherPath()
        {
            Load("{\"Passage\":{\"Floor\":21,\"Path\":3,\"Support\":4}}");
            var passage = Field<object>("Passage");
            var nodes = Nodes(passage);
            for (int rank = 1; rank <= 4; rank++)
            {
                var node = nodes["agility" + rank];
                Assert.IsTrue(Known(node) && Active(node));
                Assert.AreEqual(rank == 1 ? "thrower" : "agility" + (rank - 1), Parent(node));
                StringAssert.Contains((6 - rank).ToString(), Read<string>(node, "Effect"));
            }
            CollectionAssert.AreEquivalent(new[] { "thrower", "agility1", "agility2", "agility3", "agility4" },
                Field<List<string>>("Talents"));
            var build = Activator.CreateInstance(Type.GetType("RunBuild, Assembly-CSharp", true));
            build.GetType().GetMethod("Choose").Invoke(build, new[] { Run.GetField("Path").GetValue(passage) });
            build.GetType().GetMethod("Restore", Internal).Invoke(build, new[] { passage });
            Assert.AreEqual(4, Read<int>(build, "SupportRank"));
        }

        [Test]
        public void NewSkillsShareOneNodePerRankedAbilityAndRespectTheChosenPath()
        {
            var run = Activator.CreateInstance(Run, true);
            var path = Run.GetField("Path");
            path.SetValue(run, Enum.Parse(path.FieldType, "Guardian"));
            var skills = Run.GetField("Skills").GetValue(run);
            var learn = skills.GetType().GetMethod("Learn");
            foreach (string key in new[] { "Roll", "Roll", "Thorns", "Thorns", "Thorns" })
            {
                var feat = Enum.Parse(learn.GetParameters()[0].ParameterType, key);
                Assert.IsTrue((bool)learn.Invoke(skills, new[] { feat }));
            }
            var nodes = Nodes(run);
            Assert.AreEqual("guardian", Parent(nodes["feat.Thorns"]));
            Assert.AreEqual(3, Read<int>(nodes["feat.Thorns"], "Rank"));
            Assert.AreEqual(2, Read<int>(nodes["feat.Roll"], "Count"));
            Assert.IsFalse(Known(nodes["feat.Dent"]));
            Assert.IsEmpty(Field<List<string>>("Talents"));
            Tree.GetMethod("Reveal", Static).Invoke(null, new[] { _history, run, true });
            CollectionAssert.AreEquivalent(new[] { "guardian", "feat.Thorns", "feat.Roll" }, Field<List<string>>("Talents"));
            var later = Nodes(Blank(true));
            Assert.IsFalse(later.ContainsKey("feat.Thorns"));
            Assert.IsTrue(Known(later["feat.Roll"]));
            Assert.IsFalse(Active(later["feat.Roll"]));
        }

        [Test]
        public void WeightedPoolRespectsMilestonesAndExclusiveGroups()
        {
            var model = Type.GetType("TalentOffers, Assembly-CSharp", true);
            var skills = Activator.CreateInstance(Type.GetType("RunSkills, Assembly-CSharp", true));
            var learn = skills.GetType().GetMethod("Learn");
            void Pick(string key)
            {
                var feat = Enum.Parse(learn.GetParameters()[0].ParameterType, key);
                Assert.IsTrue((bool)learn.Invoke(skills, new[] { feat }));
            }

            string[] Choices(int floor, string path = "None", bool barrel = false, string chosen = null)
            {
                var role = Enum.Parse(Run.GetField("Path").FieldType, path);
                var selected = Enum.Parse(Run.GetField("Path").FieldType, chosen ?? path);
                var list = (IEnumerable)model.GetMethod("Available", Static)
                    .Invoke(null, new object[] { floor, skills, role, barrel, selected });
                return list.Cast<object>().Select(x => x.ToString()).ToArray();
            }

            Assert.AreEqual(9, Choices(8).Length);
            CollectionAssert.DoesNotContain(Choices(100), "HuntSeal");
            CollectionAssert.IsSubsetOf(new[] { "HuntSeal", "ThunderRing", "SmokeTrail", "ReturnBanner", "FlameLegacy" }, Choices(101));
            CollectionAssert.Contains(Choices(8, barrel: true), "Barrel");
            CollectionAssert.DoesNotContain(Choices(8), "Barrel");
            CollectionAssert.DoesNotContain(Choices(8), "Pierce");
            CollectionAssert.IsSubsetOf(new[] { "Pierce", "Breath", "Gather" }, Choices(9));
            CollectionAssert.DoesNotContain(Choices(16), "Finish");
            CollectionAssert.IsSubsetOf(new[] { "Finish", "Cover", "Retreat" }, Choices(17));
            CollectionAssert.AreEquivalent(new[] { "Thorns", "Dent", "Skin", "Chime", "Call", "Lure" }, Choices(5, "Guardian"));
            Assert.AreEqual(6, Choices(5, "Berserker").Length);
            Pick("Giant");
            CollectionAssert.IsSubsetOf(new[] { "Giant", "Hunger" }, Choices(5, "Berserker"));
            Pick("Lure");
            CollectionAssert.DoesNotContain(Choices(5, "Guardian"), "Call");
            CollectionAssert.Contains(Choices(5, "Guardian"), "Lure");
            Assert.AreEqual(6, Choices(5, "Thrower").Length);
            Assert.IsEmpty(Choices(5, "Scout"));
            Assert.IsEmpty(Choices(5, "Sniper"));
            Pick("Pierce");
            CollectionAssert.Contains(Choices(13), "Pierce");
            CollectionAssert.DoesNotContain(Choices(13), "Gather");
            Pick("Pierce");
            Pick("Pierce");
            CollectionAssert.DoesNotContain(Choices(13), "Pierce");
            CollectionAssert.Contains(Choices(5, "Thrower"), "Bounce");
            CollectionAssert.DoesNotContain(Choices(6, chosen: "Thrower"), "Split");
            CollectionAssert.Contains(Choices(3), "Split");
            Pick("Split");
            CollectionAssert.Contains(Choices(6, chosen: "Berserker"), "Split");
            CollectionAssert.DoesNotContain(Choices(6, chosen: "Thrower"), "Split");
            var split = Enum.Parse(learn.GetParameters()[0].ParameterType, "Split");
            Assert.AreEqual(1, skills.GetType().GetMethod("Rank").Invoke(skills, new[] { split }));
            Pick("Hook");
            Assert.AreEqual(4, Choices(5, "Thrower").Length);
            CollectionAssert.DoesNotContain(Choices(5, "Thrower"), "ReturnHit");
        }
    }
}
#endif
