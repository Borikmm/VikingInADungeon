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
        [TestCase("Grit", "1/0 1/0 1/0")]
        [TestCase("Press", "1/0 2/0 3/0 0/0")]
        [TestCase("Gather", "1/1 2/2 2/3")]
        [TestCase("Overflow", "1/1 1/2 2/2")]
        [TestCase("Wall", "2/0 3/0 4/0 5/0")]
        [TestCase("Roll", "1/1 1/2 2/3")]
        [TestCase("Call", "0/1 0/2 1/2")]
        [TestCase("Giant", "1/0 1/0 1/0")]
        [TestCase("Hunger", "1/0 1/0")]
        [TestCase("Rest", "1/1 2/1 3/1")]
        [TestCase("Chase", "1/1 1/2 1/3 1/4")]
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
        public void StockUsesThePowerAndChargesImportedFromTheCurrentWorkbook()
        {
            var read = Game("DataBook").GetMethod("Int", BindingFlags.Static | BindingFlags.Public);
            int Value(string key, int rank) => (int)read.Invoke(null, new object[] { "feat.Stock." + key + rank, -1 });
            var tiers = new string[3];
            for (int i = 1; i <= tiers.Length; i++)
            {
                int power = Value("power", i), uses = Value("uses", i);
                Assert.That(power, Is.InRange(0, 999));
                Assert.That(uses, Is.InRange(0, 100));
                tiers[i-1] = $"{power}/{uses}";
            }
            PowerAndChargesSurviveOnlyAsRanks("Stock", string.Join(" ", tiers));
        }

        [TestCase("Guardian", 2, 2)]
        [TestCase("Thrower", 2, 3)]
        [TestCase("Berserker", 3, 3)]
        public void WeaponBonusIsSpecificToPathAndKind(string path, int melee, int thrown)
        {
            Call(_hero, "Choose", Enum.Parse(Game("HeroPath"), path));
            Assert.AreEqual(melee, Call(_hero, "PreviewAttack", 2, true));
            Assert.AreEqual(thrown, Call(_hero, "PreviewThrow", 2));
            Assert.AreEqual(melee, Call(_hero, "Attack", 2, true));
            Assert.AreEqual(thrown, Call(_hero, "Throw", 2));
        }

        [TestCase("Call", "Lure")]
        [TestCase("Lure", "Call")]
        public void ShieldBranchesExcludeEachOtherInBothOrders(string taken, string other)
        {
            Assert.AreEqual(true, Call(_skills, "Learn", Feat(taken)));
            Assert.AreEqual(false, Call(_skills, "CanLearn", Feat(other)));
            Assert.AreEqual(false, Call(_skills, "Learn", Feat(other)));
            Assert.AreEqual(true, Call(_skills, "Learn", Feat(taken)));
            Assert.AreEqual(0, Call(_skills, "Rank", Feat(other)));
        }

        [TestCase("Guardian", 2)]
        [TestCase("Berserker", 2)]
        [TestCase("Thrower", 4)]
        public void LegacyPassageKeepsPathSupportAndExistingSkillRanks(string path, int support)
        {
            var choice = Enum.Parse(Game("HeroPath"), path);
            var oldRanks = new int[30];
            oldRanks[10] = 2;  // Roll in the old append-only enum.
            oldRanks[7] = 1;   // Split can predate Thrower.
            string data = "{\"Passage\":{\"Floor\":21,\"Path\":" +
                Convert.ToInt32(choice) + ",\"Support\":" + support + ",\"Skills\":{\"Ranks\":[" +
                string.Join(",", oldRanks) + "]}}}";
            var profile = JsonUtility.FromJson(data, Game("CampaignRecord"));
            Call(profile, "Restore");
            var run = profile.GetType().GetField("Passage").GetValue(profile);
            Call(_hero, "Choose", run.GetType().GetField("Path").GetValue(run));
            Call(_hero, "Restore", run);
            _skills = Game("RunBuild").GetProperty("Skills").GetValue(_hero);
            Assert.AreEqual(choice, Game("RunBuild").GetProperty("Path").GetValue(_hero));
            Assert.AreEqual(support, Game("RunBuild").GetProperty("SupportRank").GetValue(_hero));
            Assert.AreEqual(2, Call(_skills, "Rank", Feat("Roll")));
            Assert.AreEqual(1, Call(_skills, "Rank", Feat("Split")));
            foreach (string added in new[] { "Giant", "Hunger", "Lure", "Call" })
            {
                Assert.AreEqual(0, Call(_skills, "Rank", Feat(added)));
            }
            Assert.AreEqual(path is "Guardian" or "Berserker", Call(_hero, "CanUpgrade", Enum.Parse(Game("PathTalent"), "Support")));
        }

        [Test]
        public void GrowthCountsFromAcquisitionCarriesPastCapAndRecalculatesAfterSave()
        {
            int Amount(string field) => (int)_skills.GetType().GetField(field, Instance).GetValue(_skills);
            int Left(string feat = "Giant") => (int)Call(_skills, "UntilGrowth", Feat(feat));
            void Kill(int count)
            {
                for (int i = 0; i < count; i++) Call(_skills, "RecordKill");
            }

            Call(_hero, "Choose", Enum.Parse(Game("HeroPath"), "Berserker"));
            Kill(17);
            Call(_skills, "Learn", Feat("Giant"));
            Kill(3);
            Call(_skills, "Learn", Feat("Hunger"));
            Assert.AreEqual(24, Left("Hunger"));
            Kill(1);
            Assert.AreEqual(23, Left("Hunger"));
            Kill(23);
            Assert.AreEqual(24, Left("Hunger"));
            Assert.AreEqual(2, Amount("GiantHealth"));
            Assert.AreEqual(0, Left());
            Assert.AreEqual(1, Amount("HungerDamage"));
            Assert.AreEqual(27, Amount("GiantKills"));
            Assert.AreEqual(24, Amount("HungerKills"));

            object saved = JsonUtility.FromJson(JsonUtility.ToJson(Call(_skills, "Copy")), Game("RunSkills"));
            var passage = Activator.CreateInstance(Game("Descent"), true);
            passage.GetType().GetField("Skills").SetValue(passage, saved);
            passage.GetType().GetField("Floor").SetValue(passage, 101);
            Call(_hero, "Restore", passage);
            _skills = Game("RunBuild").GetProperty("Skills").GetValue(_hero);
            Call(_skills, "Learn", Feat("Giant"));
            Assert.AreEqual(3, Amount("GiantHealth"));
            Assert.AreEqual(5, Left());
            Assert.AreEqual(4, Call(_hero, "PreviewAttack", 2, true));
            Assert.AreEqual(4, Call(_hero, "PreviewThrow", 2));
            Assert.AreEqual(1, Call(_hero, "PreviewAttack", 2, false));
            Call(_skills, "OnFloor");
            Kill(12);
            Call(_skills, "Learn", Feat("Hunger"));
            Assert.AreEqual(2, Amount("HungerDamage"));
            Assert.AreEqual(4, Amount("GiantHealth"));
            Call(_skills, "Learn", Feat("Giant"));
            Assert.AreEqual(6, Amount("GiantHealth"));
            Kill(66);
            Assert.AreEqual(6, Amount("GiantHealth"));
            Assert.AreEqual(3, Amount("HungerDamage"));
            Assert.AreEqual(0, Left("Hunger"));
            Assert.AreEqual(0, Left());
            Assert.AreEqual(6, Call(_hero, "PreviewThrow", 2));
        }

        [Test]
        public void BastionStopsAsManyHitsAsBeforeAndCallAddsItsOwnExtraBlock()
        {
            Call(_hero, "Choose", Enum.Parse(Game("HeroPath"), "Guardian"));
            var slot = Enum.Parse(Game("PathTalent"), "Support");
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(true, Call(_hero, "CanUpgrade", slot));
                Call(_hero, "Upgrade", slot);
            }
            Assert.AreEqual(false, Call(_hero, "CanUpgrade", slot));
            var empty = Enum.Parse(Game("FloorBonus"), "None");
            Call(_hero, "Descend", false, empty);
            Assert.AreEqual(0, Call(_hero, "TakeHit", 200));
            Assert.AreEqual(0, Call(_hero, "TakeHit", 70));
            Assert.AreEqual(70, Call(_hero, "TakeHit", 70));
            for (int i = 0; i < 3; i++) Call(_skills, "Learn", Feat("Call"));
            Call(_hero, "Descend", false, empty);
            Call(_hero, "TryStoreRune", Enum.Parse(Game("FloorObject"), "Shield"));
            for (int i = 0; i < 3; i++) Assert.AreEqual(0, Call(_hero, "TakeHit", 50));
            Assert.AreEqual(49, Call(_hero, "TakeHit", 50), "The shield rune survived all three full blocks.");
        }

        [Test]
        public void LureRecoversOneBlockPerShieldAndOlderRanksRemainCompatible()
        {
            var old = JsonUtility.FromJson("{\"Ranks\":[1,0,0]}", Game("RunSkills"));
            Assert.AreEqual(1, Call(old, "Rank", Feat("Pierce")));
            Assert.AreEqual(0, Call(old, "Rank", Feat("Lure")));
            Assert.AreEqual(true, Call(old, "Learn", Feat("Lure")));
            Assert.AreEqual(1, Call(old, "Rank", Feat("Pierce")));
            Call(_hero, "Choose", Enum.Parse(Game("HeroPath"), "Guardian"));
            Call(_hero, "Upgrade", Enum.Parse(Game("PathTalent"), "Support"));
            Call(_skills, "Learn", Feat("Lure"));
            Call(_hero, "Descend", false, Enum.Parse(Game("FloorBonus"), "None"));
            Assert.AreEqual(0, Call(_hero, "TakeHit", 1));
            Assert.AreEqual(true, Call(_hero, "RecoverShield"));
            Assert.AreEqual(false, Call(_hero, "RecoverShield"));
            Call(_hero, "TakeHit", 1);
            Call(_hero, "TakeHit", 1);
            Assert.AreEqual(true, Call(_hero, "RecoverShield"));
            Assert.AreEqual(true, Call(_hero, "RecoverShield"));
            Assert.AreEqual(false, Call(_hero, "RecoverShield"));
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

        [TestCase(1, 1, 1)]
        [TestCase(2, 2, 1)]
        [TestCase(3, 2, 2)]
        [TestCase(4, 3, 3)]
        public void GuardProtectsFirstHitsAfterDoublingAndResets(int rank, int hits, int reduction)
        {
            Call(_hero, "Choose", Enum.Parse(Game("HeroPath"), "Berserker"));
            for (int i = 0; i < rank; i++)
                Call(_hero, "Upgrade", Enum.Parse(Game("PathTalent"), "Support"));
            int Read(string name) => (int)Game("RunBuild").GetProperty(name, Instance).GetValue(_hero);
            var empty = Enum.Parse(Game("FloorBonus"), "None");
            Call(_hero, "Descend", false, empty);
            Assert.AreEqual(0, Call(_hero, "TakeHit", 0));
            Assert.AreEqual(2, Call(_hero, "ResolveHazard", 1, false));
            Assert.AreEqual(hits, Read("Guard"));
            for (int i = 0; i < hits; i++)
                Assert.AreEqual(4 - reduction, Call(_hero, "TakeHit", 2));
            Assert.AreEqual(0, Read("Guard"));
            Assert.AreEqual(4, Call(_hero, "TakeHit", 2));
            Call(_hero, "Descend", false, empty);
            Assert.AreEqual(hits, Read("Guard"));
            Call(_hero, "AddArmor", 1);
            Assert.AreEqual(0, Call(_hero, "TakeHit", 1));
            Assert.AreEqual(reduction >= 2 ? 1 : 0, Read("Ward"));
        }

        [TestCase(1, 4)]
        [TestCase(2, 6)]
        [TestCase(3, 10)]
        public void GritStacksOnlyRedLossAndWaitsForAnArmedSwing(int rank, int cap)
        {
            Call(_hero, "Choose", Enum.Parse(Game("HeroPath"), "Berserker"));
            for (int i = 0; i < rank; ++i) Call(_skills, "Learn", Feat("Grit"));
            Call(_hero, "AddArmor", 2);
            Call(_hero, "TakeHit", 1);
            Assert.AreEqual(2, Call(_hero, "PreviewAttack", 1, true));
            for (int i = 1; i <= 6; i++)
            {
                Call(_hero, "TakeHit", 1);
                Assert.AreEqual(2 + Math.Min(cap, 2 * i), Call(_hero, "PreviewAttack", 1, true));
            }
            Assert.AreEqual(3, Call(_hero, "Throw", 2));
            Assert.AreEqual(1, Call(_hero, "Attack", 1, false));
            Assert.AreEqual(2 + cap, Call(_hero, "Attack", 1, true));
            Assert.AreEqual(2, Call(_hero, "Attack", 1, true));
        }

        [Test]
        public void LegacyFourthOverflowIsClampedAndNoLongerOffered()
        {
            var ranks = (int[])Game("RunSkills").GetField("Ranks").GetValue(_skills);
            ranks[Convert.ToInt32(Feat("Overflow"))] = 4;
            Assert.AreEqual(3, Call(_skills, "Rank", Feat("Overflow")));
            Assert.AreEqual(false, Call(_skills, "CanLearn", Feat("Overflow")));
            Assert.AreEqual(3, Call(Call(_skills, "Copy"), "Rank", Feat("Overflow")));
        }

        [Test]
        public void WardArmsChargeAndCoverWhileRedDamageArmsGritAfterCrowd()
        {
            Call(_hero, "Choose", Enum.Parse(Game("HeroPath"), "Berserker"));
            foreach (string id in new[] { "Charge", "Cover", "Grit", "Crowd" })
            {
                Call(_skills, "Learn", Feat(id));
            }
            bool Flag(string key) => key == "Grit"
                ? (bool)_skills.GetType().GetProperty(key, Instance).GetValue(_skills)
                : (bool)_skills.GetType().GetField(key, Instance).GetValue(_skills);
            Call(_hero, "AddArmor", 1);
            Assert.AreEqual(0, Call(_hero, "ResolveHit", 1, true));
            Assert.IsTrue(Flag("Charged") && Flag("Covered") && !Flag("Grit"));
            Assert.AreEqual(2, Game("RunBuild").GetProperty("BeforeCrowd", Instance).GetValue(_hero));
            Assert.AreEqual(3, Call(_hero, "ResolveHit", 2, true));
            Assert.IsTrue(Flag("Grit") && !Flag("Covered"));
            Assert.AreEqual(1, Call(_hero, "PreviewAttack", 1, false), "Fists ignore both prepared effects");
            Assert.AreEqual(4, Call(_hero, "PreviewThrow", 2), "A throw uses Charge without Grit");
            Assert.AreEqual(6, Call(_hero, "PreviewAttack", 1, true), "The swing combines Charge and three lost hearts");
            Assert.IsTrue(Flag("Charged") && Flag("Grit"), "A preview never spends an effect");
            Call(_hero, "Descend", false, Enum.Parse(Game("FloorBonus"), "None"));
            Assert.IsFalse(Flag("Grit") || Flag("Charged") || Flag("Covered"));
            Assert.AreEqual(1, Call(_hero, "ResolveHit", 1, true));
        }
    }
}
