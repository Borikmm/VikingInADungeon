using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace VikingInADungeon.Tests
{
    public sealed class RunSkillsTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static object Feat(string name) => Enum.Parse(Game("Feat"), name);
        private static object Call(object owner, string method, params object[] args) =>
            owner.GetType().GetMethod(method, Instance).Invoke(owner, args);

        private object _hero, _skills;

        [SetUp]
        public void SetUp()
        {
            _hero = Activator.CreateInstance(Game("RunBuild"));
            _skills = Game("RunBuild").GetProperty("Skills").GetValue(_hero);
        }

        [TestCase("Intercept", "1/1 1/2 2/2 3/3")]
        [TestCase("Split", "2/1 2/2 3/2 4/3")]
        [TestCase("Charge", "1/0 2/0 3/0 4/0")]
        [TestCase("Wall", "2/0 3/0 4/0 5/0")]
        [TestCase("Roll", "1/0 2/0")]
        [TestCase("Rest", "1/1 2/1 3/1")]
        [TestCase("Chase", "1/1 1/2 1/3 1/4")]
        [TestCase("Stock", "1/1 2/1 3/1")]
        [TestCase("Chips", "1/1 2/1 3/2")]
        [TestCase("Bounce", "1/2 2/2 3/3")]
        [TestCase("Push", "0/1 1/1 1/2 -1/2")]
        public void PowerAndChargesSurviveOnlyAsRanks(string id, string tiers)
        {
            var feat = Feat(id);
            Assert.IsFalse((bool)Call(_skills, "Spend", feat));
            foreach (var tier in tiers.Split(' '))
            {
                var values = tier.Split('/');
                int uses = int.Parse(values[1]);
                Assert.IsTrue((bool)Call(_skills, "Learn", feat));
                Call(_skills, "OnFloor");
                Assert.AreEqual(int.Parse(values[0]), Call(_skills, "Power", feat));
                for (int i = 0; i < (uses == 0 ? 20 : uses); i++)
                {
                    Assert.IsTrue((bool)Call(_skills, "Spend", feat));
                }
                Assert.AreEqual(uses == 0, Call(_skills, "Ready", feat));
                var copy = JsonUtility.FromJson(JsonUtility.ToJson(_skills), Game("RunSkills"));
                Assert.AreEqual(uses == 0 ? int.MaxValue : uses, Call(copy, "Remaining", feat));
            }
            Assert.IsFalse((bool)Call(_skills, "Learn", feat));
        }

        [Test]
        public void AllArtAndDescriptionsResolveAtEveryRank()
        {
            var rules = Game("Feats");
            foreach (var feat in Enum.GetValues(Game("Feat")))
            {
                Assert.IsNotNull(rules.GetMethod("Icon").Invoke(null, new[] { feat }), feat.ToString());
                int max = (int)rules.GetMethod("Max").Invoke(null, new[] { feat });
                for (int rank = 1; rank <= max; rank++)
                {
                    var card = rules.GetMethod("Info", BindingFlags.Static | BindingFlags.NonPublic)
                        .Invoke(null, new[] { feat, rank });
                    string description = (string)card.GetType().GetField("Description", Instance).GetValue(card);
                    StringAssert.DoesNotContain("{", description, feat.ToString());
                }
            }
        }

        [TestCase(1, 1)]
        [TestCase(2, 0)]
        public void GuardAppliesToOneDoubledHitBeforeArmorThenReturnsOnDescent(int rank, int blueLost)
        {
            Call(_hero, "Choose", Enum.Parse(Game("HeroPath"), "Berserker"));
            for (int i = 0; i < rank; i++)
            {
                Call(_hero, "Upgrade", Enum.Parse(Game("PathTalent"), "Support"));
            }
            int Read(string name) => (int)Game("RunBuild").GetProperty(name, Instance).GetValue(_hero);
            var empty = Enum.Parse(Game("FloorBonus"), "None");
            Call(_hero, "Descend", false, empty);
            Call(_hero, "AddArmor", 1);
            Assert.AreEqual(0, Call(_hero, "TakeHit", 0));
            Assert.AreEqual(rank, Read("Guard"));
            Assert.AreEqual(0, Call(_hero, "TakeHit", 1));
            Assert.AreEqual(2, Read("Incoming"));
            Assert.AreEqual(0, Read("Guard"));
            Assert.AreEqual(1 - blueLost, Read("Ward"));
            Assert.AreEqual(1 + blueLost, Call(_hero, "TakeHit", 1));
            Call(_hero, "Descend", false, empty);
            Assert.AreEqual(rank, Read("Guard"));
            Assert.AreEqual(2, Call(_hero, "ResolveHazard", 1, false));
            Assert.AreEqual(rank, Read("Guard"), "Ice and chandeliers are not enemy hits");
            Assert.AreEqual(2 - rank, Call(_hero, "TakeHit", 1));
        }

        [Test]
        public void WardArmsChargeAndCoverWhileRedDamageArmsGritAfterCrowd()
        {
            Call(_hero, "Choose", Enum.Parse(Game("HeroPath"), "Berserker"));
            foreach (string id in new[] { "Charge", "Cover", "Grit", "Crowd" })
            {
                Call(_skills, "Learn", Feat(id));
            }
            bool Flag(string key) => (bool)_skills.GetType().GetField(key, Instance).GetValue(_skills);
            Call(_hero, "AddArmor", 1);
            Assert.AreEqual(0, Call(_hero, "ResolveHit", 1, true));
            Assert.IsTrue(Flag("Charged") && Flag("Covered") && !Flag("Grit"));
            Assert.AreEqual(2, Game("RunBuild").GetProperty("BeforeCrowd", Instance).GetValue(_hero));
            Assert.AreEqual(3, Call(_hero, "ResolveHit", 2, true));
            Assert.IsTrue(Flag("Grit") && !Flag("Covered"));
            Assert.AreEqual(1, Call(_hero, "PreviewAttack", 1, false), "Fists ignore both prepared effects");
            Assert.AreEqual(4, Call(_hero, "PreviewThrow", 2), "A throw uses Charge without Grit");
            Assert.AreEqual(4, Call(_hero, "PreviewAttack", 1, true), "The swing combines Charge and Grit");
            Assert.IsTrue(Flag("Charged") && Flag("Grit"), "A preview never spends an effect");
            Call(_hero, "Descend", false, Enum.Parse(Game("FloorBonus"), "None"));
            Assert.IsFalse(Flag("Grit") || Flag("Charged") || Flag("Covered"));
            Assert.AreEqual(1, Call(_hero, "ResolveHit", 1, true));
        }
    }
}
