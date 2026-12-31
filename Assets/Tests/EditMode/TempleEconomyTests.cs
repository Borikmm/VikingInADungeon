#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Viking.Tests
{
    public sealed class TempleEconomyTests
    {
        private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static int Cost(int id) => (int)Game("HubConstruction").GetMethod("Cost", Static)
            .Invoke(null, new object[] { id });
        private static object Read(object target, string name) => target.GetType().GetField(name).GetValue(target);
        private static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Internal).Invoke(target, args);

        [Test]
        public void RunePaymentAloneWaitsForDefeatAndDoesNotGrantBossVictory()
        {
            object pack = Activator.CreateInstance(Game("ExpeditionPack"));
            object state = Read(pack, "Journey");
            Call(pack, "Credit", 498);
            Assert.AreEqual(false, Read(state, "Hub"));
            Call(pack, "SettleRunes", 1);
            Assert.AreEqual(500, Read(pack, "Gold"));
            Assert.AreEqual(false, Read(state, "Hub"));
            Call(pack, "Restore");
            Assert.AreEqual(false, Read(state, "Hub"));
            Assert.AreEqual(false, Read(state, "HubIntroduction"));
            Assert.AreEqual(0, Read(state, "HighestBoss"));
            var boss = JsonUtility.FromJson(@"{""SeparateHubAccess"":true,""HighestBoss"":20,""Passage"":{""Floor"":21}}",
                Game("CampaignRecord"));
            Call(boss, "Restore");
            Assert.AreEqual(false, Read(boss, "Hub"));
            Assert.AreEqual(21, Read(Read(boss, "Passage"), "Floor"));
        }

        [Test]
        public void ConstructionIsPermanentAndOldHeroKeepsExistingGifts()
        {
            object pack = Activator.CreateInstance(Game("ExpeditionPack"));
            bool Build(int id) => (bool)Game("HubConstruction").GetMethod("TryBuild", Static)
                .Invoke(null, new object[] { pack, id });
            Call(pack, "Credit", 499);
            Assert.IsFalse(Build(0));
            pack = JsonUtility.FromJson(@"{""Gold"":499,""Stock"":[""axe1""],""Axe"":""axe1"",
                ""Journey"":{""TempleLevel"":2,""SeparateHubAccess"":true}}", Game("ExpeditionPack"));
            Call(pack, "Restore");
            Assert.AreEqual(0, Read(pack, "Buildings"));
            Assert.AreEqual(2, Read(Read(pack, "Journey"), "TempleLevel"));
            Assert.AreEqual(true, Read(Read(pack, "Journey"), "Hub"));
            Assert.AreEqual("axe1", Read(pack, "Axe"));
            int shops = Cost(0) + Cost(1) + Cost(2);
            Call(pack, "Credit", shops + 50 - 499);
            Assert.IsFalse(Build(3));
            Assert.IsFalse(Build(-1));
            foreach (int id in new[] { 0, 1, 2 })
            {
                Assert.IsTrue(Build(id));
                Assert.IsFalse(Build(id));
            }
            Assert.AreEqual(50, Read(pack, "Gold"));
            Assert.IsFalse(Build(4));
            Call(pack, "Credit", Cost(4) - 50);
            Assert.IsTrue(Build(4));
            pack = JsonUtility.FromJson(JsonUtility.ToJson(pack), Game("ExpeditionPack"));
            Call(pack, "Restore");
            Assert.AreEqual(15, Read(pack, "Buildings"));
            Assert.AreEqual(0, Read(pack, "Gold"));
            Assert.AreEqual(2, Read(Read(pack, "Journey"), "TempleLevel"));
        }

        [Test]
        public void TempleRequiresBothPricesAndOnlyAllowsTheNextLevel()
        {
            object pack = Activator.CreateInstance(Game("ExpeditionPack"));
            object state = Read(pack, "Journey");
            bool Raise(int level) => (bool)Game("Temple").GetMethod("TryRaise", Static)
                .Invoke(null, new object[] { pack, level });
            Call(pack, "Credit", Cost(4) + 500);
            Assert.IsFalse((bool)Game("HubConstruction").GetMethod("TryBuild", Static)
                .Invoke(null, new object[] { pack, 4 }), "A full wallet alone does not grant access");
            state.GetType().GetField("Hub").SetValue(state, true);
            Assert.IsFalse(Raise(1));
            Assert.IsTrue((bool)Game("HubConstruction").GetMethod("TryBuild", Static)
                .Invoke(null, new object[] { pack, 4 }));
            Assert.IsFalse(Raise(2));
            Assert.IsTrue(Raise(1));
            Assert.AreEqual(0, Read(pack, "Gold"));
            Call(pack, "Restore");
            Assert.AreEqual(true, Read(state, "Hub"));
            Call(pack, "Credit", 8800);
            Assert.IsFalse(Raise(2));
            Assert.AreEqual(8800, Read(pack, "Gold"));
            state.GetType().GetField("Gems").SetValue(state, 25);
            for (int level = 2; level <= 5; level++)
            {
                Assert.IsTrue(Raise(level));
                Assert.IsFalse(Raise(level));
            }
            Assert.IsFalse(Raise(6));
            Assert.AreEqual(0, Read(pack, "Gold"));
            Assert.AreEqual(0, Read(state, "Gems"));
            Call(pack, "SettleRunes", 2);
            Assert.AreEqual(4, Read(pack, "Gold"));
            Assert.AreEqual(4, Read(state, "LastRuneGold"));
            Assert.AreEqual(2, Read(state, "LastRuneCount"));
        }

        [Test]
        public void ExistingRerollIsCountedOnceAndTheOldRescueDoesNotGrantAnotherLife()
        {
            var state = JsonUtility.FromJson(@"{""TempleLevel"":5,""RerollUsed"":true,""ValhallaUsed"":true,
                ""HighestBoss"":20,""Passage"":{""Floor"":21}}", Game("CampaignRecord"));
            Call(state, "Restore");
            Assert.AreEqual(1, Read(state, "RerollsSpent"));
            Assert.AreEqual(false, Read(state, "Revived"));
            var oldSkills = Read(Read(state, "Passage"), "Skills");
            Assert.AreEqual(0, Rescue(oldSkills, 21));
            state = JsonUtility.FromJson(JsonUtility.ToJson(state), Game("CampaignRecord"));
            Call(state, "Restore");
            Assert.AreEqual(1, Read(state, "RerollsSpent"));
            Call(state, "ClearRun");
            Assert.AreEqual(0, Read(state, "RerollsSpent"));
        }

        private static int Rescue(object skills, int floor) => (int)Game("RunSkills").GetMethod("Rescue", Internal)
            .Invoke(skills, new object[] { floor, 9 });

        [TestCase(2, 0, 0, 1)]
        [TestCase(3, 0, 0, 1)]
        [TestCase(4, 3, 0, 1)]
        [TestCase(5, 5, 1, 2)]
        public void GiftsAreAppliedOnceAndThorCannotSpendMoreThanOneChargePerFloor(int level, int charges,
            int rescue, int rerolls)
        {
            var state = Activator.CreateInstance(Game("CampaignRecord"));
            state.GetType().GetField("TempleLevel").SetValue(state, level);
            var skills = Activator.CreateInstance(Game("RunSkills"));
            var thor = Enum.Parse(Game("Feat"), "Thor");
            var cheat = Enum.Parse(Game("Feat"), "CheatDeath");
            bool Strike() => (bool)Game("RunSkills").GetMethod("Spend").Invoke(skills, new[] { thor });
            Game("Temple").GetMethod("Bless", Static).Invoke(null, new[] { skills, state });
            Assert.AreEqual(rerolls, Game("Temple").GetMethod("Rerolls", Static).Invoke(null, new object[] { level }));
            Assert.AreEqual(rescue, Game("RunSkills").GetMethod("Rank").Invoke(skills, new[] { cheat }));
            Assert.AreEqual(charges, Read(skills, "ThorLeft"));
            for (int i = 0; i < charges; i++)
            {
                Assert.IsTrue(Strike());
                Assert.IsFalse(Strike());
                skills = Game("RunSkills").GetMethod("Copy").Invoke(skills, null);
                Call(skills, "OnFloor");
                Assert.AreEqual(charges - 1 - i, Read(skills, "ThorLeft"));
            }
            Assert.IsFalse(Strike(), "A descent cannot replenish spent charges");
        }

        [Test]
        public void RescueUsesRedMaximumAndPreservesTheOriginalDeadlineOnUpgrade()
        {
            var skills = Activator.CreateInstance(Game("RunSkills"));
            var feat = Enum.Parse(Game("Feat"), "CheatDeath");
            void Learn() => Game("RunSkills").GetMethod("Learn").Invoke(skills, new[] { feat });
            Learn();
            Assert.AreEqual(1, Rescue(skills, 60));
            Assert.AreEqual(65, Read(skills, "RescueFloor"));
            Call(skills, "OnFloor");
            Learn();
            Assert.AreEqual(0, Rescue(skills, 61));
            skills = JsonUtility.FromJson(JsonUtility.ToJson(skills), Game("RunSkills"));
            Assert.AreEqual(0, Rescue(skills, 64));
            Assert.AreEqual(3, Rescue(skills, 65));
            Assert.AreEqual(68, Read(skills, "RescueFloor"));
            Call(skills, "OnFloor");
            Learn();
            Assert.AreEqual(5, Rescue(skills, 68));
            Assert.AreEqual(71, Read(skills, "RescueFloor"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EpicSurvivesARepeatAndCountsAsATalentOnlyIfItIsOne(bool epicTalent)
        {
            var deck = Game("TalentOffers");
            var pool = Activator.CreateInstance(deck, true);
            deck.GetProperty("GuaranteeEpic", Internal).SetValue(pool, true);
            deck.GetProperty("Rejected", Internal).SetValue(pool, new[] { "edge", "heart", "epic", "old" });
            var picked = new List<string>();
            void Add(string id, string rarity, bool talent) =>
                Call(pool, "Add", id, Enum.Parse(Game("Rarity"), rarity), talent, (Action)(() => picked.Add(id)));
            Add("epic", "Epic", epicTalent);
            Add("old", "Rare", true);
            Add("first", "Legendary", true);
            Add("second", "Rare", true);
            Add("ordinary", "Common", false);
            // Two slots are already taken by edge and heart on floor 105.
            Call(pool, "Deal", 105, 3);
            CollectionAssert.AreEquivalent(new[] { "epic", "first", "second" }, picked);
        }

        [Test]
        public void RareAndChandelierBonusesStackButNoOrdinaryKillBonusIsAdded()
        {
            object pack = Activator.CreateInstance(Game("ExpeditionPack"));
            int Gold(bool rare, bool lamp) => (int)Game("ExpeditionPack").GetMethod("CreditEnemy", Internal)
                .Invoke(pack, new object[] { 9, rare, lamp });
            Assert.AreEqual(7, Gold(false, false));
            Assert.AreEqual(14, Gold(true, false));
            Assert.AreEqual(15, Gold(false, true));
            Assert.AreEqual(23, Gold(true, true));
            var income = Read(Read(pack, "Journey"), "Income");
            Assert.AreEqual(29, Read(income, "Enemies"));
            Assert.AreEqual(14, Read(income, "Rare"));
            Assert.AreEqual(16, Read(income, "Lamp"));
            Assert.AreEqual(59, Read(pack, "Gold"));
        }

        [Test]
        public void SavedIncomeContinuesOnlyTheCurrentRunAndNeverRecreditsTheWallet()
        {
            object pack = JsonUtility.FromJson(@"{""Gold"":1123,""Journey"":{""Passage"":{""Floor"":21},
                ""StartingGold"":1000,""SeparateHubAccess"":true,""HighestBoss"":20}}", Game("ExpeditionPack"));
            Call(pack, "Restore");
            Assert.AreEqual(123, Read(Read(Read(pack, "Journey"), "Income"), "Other"));
            Call(pack, "CreditEnemy", 6, true, true);
            pack = JsonUtility.FromJson(JsonUtility.ToJson(pack), Game("ExpeditionPack"));
            Call(pack, "Restore");
            object state = Read(pack, "Journey");
            object income = Read(state, "Income");
            Assert.AreEqual(123, Read(income, "Other"));
            Assert.AreEqual(4, Read(income, "Enemies"));
            Assert.AreEqual(5, Read(income, "Rare"));
            Assert.AreEqual(8, Read(income, "Lamp"));
            Call(state, "Start", 1);
            Assert.IsNull(Read(state, "Passage"));
            Assert.AreEqual(1140, Read(pack, "Gold"));
            foreach (string source in new[] { "Enemies", "Rare", "Lamp", "Heart", "Other", "Fraction" })
            {
                Assert.AreEqual(0, Read(Read(state, "Income"), source));
            }
        }

        [Test]
        public void RunPercentageCarriesAcrossReloadAndSkipsPaymentsAndQuests()
        {
            object pack = JsonUtility.FromJson(@"{""Journey"":{""Passage"":{""Floor"":21},
                ""SeparateHubAccess"":true,""HighestBoss"":20}}", Game("ExpeditionPack"));
            Call(pack, "Restore");
            Call(pack, "Deposit", 499);
            Assert.AreEqual(0, Call(pack, "CreditLoot", 1));
            Assert.AreEqual(1, Call(pack, "PreviewLoot", 1));
            Assert.AreEqual(499, Read(pack, "Gold"));
            pack = JsonUtility.FromJson(JsonUtility.ToJson(pack), Game("ExpeditionPack"));
            Call(pack, "Restore");
            Assert.AreEqual(1, Call(pack, "CreditLoot", 1));
            Assert.AreEqual(500, Read(pack, "Gold"));
            Assert.AreEqual(1L, Read(Read(pack, "Stats"), "Gold"));
            Call(pack, "Credit", 10);
            Call(pack, "CreditLoot", 3);
            Assert.AreEqual(513, Read(pack, "Gold"));
            Assert.AreEqual(0, Read(Read(Read(pack, "Journey"), "Income"), "Fraction"));
        }

        [Test]
        public void ARecordedZeroBalanceDiffersFromAnUnknownWallet()
        {
            int Other(string json)
            {
                var pack = JsonUtility.FromJson(json, Game("ExpeditionPack"));
                Call(pack, "Restore");
                return (int)Read(Read(Read(pack, "Journey"), "Income"), "Other");
            }
            Assert.AreEqual(0, Other(@"{""Gold"":500,""Journey"":{""Passage"":{""Floor"":21}}}"));
            Assert.AreEqual(500, Other(@"{""Gold"":500,""Journey"":{""Passage"":{""Floor"":21},
                ""StartingGold"":0,""SeparateHubAccess"":true}}"));
            Assert.AreEqual(0, Other(@"{""Gold"":500,""Journey"":{""Passage"":{""Floor"":20},
                ""StartingGold"":0,""SeparateHubAccess"":true}}"));
        }

        [Test]
        public void GoldCapAppliesToActualBonusesAndRunePayment()
        {
            object pack = Activator.CreateInstance(Game("ExpeditionPack"));
            Call(pack, "Credit", int.MaxValue - 13);
            Call(pack, "CreditEnemy", 8, true, true);
            Call(pack, "SettleRunes", 2);
            var state = Read(pack, "Journey");
            var income = Read(state, "Income");
            Assert.AreEqual(6, Read(income, "Enemies"));
            Assert.AreEqual(6, Read(income, "Rare"));
            Assert.AreEqual(1, Read(income, "Lamp"));
            Assert.AreEqual(0, Read(state, "LastRuneGold"));
            Assert.AreEqual(int.MaxValue, Read(pack, "Gold"));
        }

        [Test]
        public void EveryFifthDealGuaranteesThreeDifferentTalentsAcrossAllHandSizes()
        {
            var random = Random.state;
            try
            {
                Random.InitState(1701);
                var deck = Game("TalentOffers");
                int Count(bool boss, int level) => (int)deck.GetMethod("Count", Static)
                    .Invoke(null, new object[] { boss, level });
                Assert.AreEqual(3, Count(false, 0));
                Assert.AreEqual(4, Count(false, 1));
                Assert.AreEqual(4, Count(true, 0));
                Assert.AreEqual(5, Count(true, 5));
                var common = Enum.Parse(Game("Rarity"), "Common");
                for (int floor = 5; floor < 100; floor += 5)
                {
                    for (int count = 3; count <= 5; count++)
                    {
                        var pool = Activator.CreateInstance(deck, true);
                        var picked = new List<int>();
                        for (int i = 0; i < 10; i++)
                        {
                            int id = i;
                            Call(pool, "Add", "card" + id, common, id < 5, (Action)(() => picked.Add(id)));
                        }
                        Call(pool, "Deal", floor, count);
                        Assert.AreEqual(count, picked.Count);
                        CollectionAssert.AllItemsAreUnique(picked);
                        Assert.GreaterOrEqual(picked.FindAll(id => id < 5).Count, 3);
                    }
                }
            }
            finally
            {
                Random.state = random;
            }
        }
    }
}
#endif
