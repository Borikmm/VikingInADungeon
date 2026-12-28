using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace VikingInADungeon.Tests
{
    public sealed class SkillCopyTests
    {
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp", true);

        private static string Label(object card, string field) =>
            (string)card.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(card);

        private static object Description(string name, int rank) =>
            Game("Feats").GetMethod("Info", Static).Invoke(null, new object[] { Enum.Parse(Game("Feat"), name), rank });

        private static object Guard(int rank) =>
            Game("VikingRewardsManager").GetMethod("TalentInfo", Static).Invoke(null, new object[]
            {
                Enum.Parse(Game("HeroPath"), "Berserker"), Enum.Parse(Game("PathTalent"), "Support"), rank
            });

        [Test]
        public void EditedDescriptionsApplyOnlyToTheSelectedRankAndKeepLiveValues()
        {
            string first = Label(Description("Split", 1), "Description");
            string guard = Label(Guard(1), "Description");
            var field = Game("DataBook").GetField("_data", Static);
            var original = (Dictionary<string, string>)field.GetValue(null);
            try
            {
                field.SetValue(null, new Dictionary<string, string>(original)
                {
                    ["feat.Split.info2"] = "Предел {0}, за этаж {1}",
                    ["feat.Split.power2"] = "12",
                    ["feat.Split.uses2"] = "3",
                    ["card.guard2.info"] = "Урон снижен на {0}."
                });
                Assert.AreEqual("Предел 12, за этаж 3", Plain(Label(Description("Split", 2), "Description")));
                int bonus = (int)Game("RunBuild").GetProperty("GuardBonus").GetValue(null);
                Assert.AreEqual($"Урон снижен на {2 * bonus}.", Plain(Label(Guard(2), "Description")));
                Assert.AreEqual(first, Label(Description("Split", 1), "Description"));
                Assert.AreEqual(guard, Label(Guard(1), "Description"));
            }
            finally
            {
                field.SetValue(null, original);
            }
        }

        [TestCase(1, "1 синее сердце", "1 раз за этаж")]
        [TestCase(2, "2 синих сердца", "1 раз за этаж")]
        [TestCase(3, "2 синих сердца", "2 раза за этаж")]
        [TestCase(4, "3 синих сердца", "2 раза за этаж")]
        public void SteelSkinSeparatesArmorPerPickupFromUsesOnEachFloor(int rank, string armor, string frequency)
        {
            var card = Description("Skin", rank);
            CheckEmphasis(Label(card, "Description"), armor);
            Assert.AreEqual(frequency, Label(card, "Duration"));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void GuardDescriptionIncludesTriggerAndReductionWithoutItsHeading(int rank)
        {
            var card = Guard(rank);
            int amount = rank * (int)Game("RunBuild").GetProperty("GuardBonus").GetValue(null);
            string text = Label(card, "Description");
            StringAssert.Contains("каждом этаже", text);
            StringAssert.Contains("первый удар", text);
            CheckEmphasis(text, $"{amount} урона");
            StringAssert.Contains($"{amount} урона меньше", Plain(text));
        }

        [TestCase(1)]
        [TestCase(4)]
        public void SplitSeparatesTheDamageLimitFromTheTrigger(int rank)
        {
            var feat = Enum.Parse(Game("Feat"), "Split");
            int cap = (int)Game("Feats").GetMethod("Power").Invoke(null, new object[] { feat, rank });
            string text = Label(Description("Split", rank), "Description");
            StringAssert.Contains("убивает врага", text);
            StringAssert.Contains("прямо за ним", text);
            StringAssert.Contains($"\nМаксимум — {cap} урона", Plain(text));
            CheckEmphasis(text, $"{cap} урона");
        }

        [TestCase(1, "1 клетку")]
        [TestCase(3, "1–2 клетки")]
        [TestCase(4, "1–2 клетки")]
        public void PushIncludesTheUnitInTheRange(int rank, string expected)
        {
            CheckEmphasis(Label(Description("Push", rank), "Description"), expected);
        }

        private static string Plain(string text) => Regex.Replace(text, "<[^>]*>", "");

        private static void CheckEmphasis(string text, string expected)
        {
            StringAssert.Contains("<color=", text);
            StringAssert.Contains("<b>", text);
            StringAssert.Contains("<nobr>" + expected + "</nobr>", text);
        }
    }
}
