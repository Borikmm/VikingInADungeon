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
        private static object Read(object target, string name) => target.GetType().GetField(name).GetValue(target);
        private static void Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Internal).Invoke(target, args);

        [Test]
        public void RunePaymentAloneWaitsForDefeatAndDoesNotGrantBossVictory()
        {
            object pack = Activator.CreateInstance(Game("ExpeditionPack"));
            object state = Read(pack, "Journey");
            Call(pack, "Credit", 497);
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
            Call(pack, "Credit", 1);
            Assert.IsFalse(Build(3));
            Assert.IsFalse(Build(-1));
            foreach (int id in new[] { 0, 1, 2 })
            {
                Assert.IsTrue(Build(id));
                Assert.IsFalse(Build(id));
            }
            Assert.AreEqual(50, Read(pack, "Gold"));
            Assert.IsFalse(Build(4));
            Call(pack, "Credit", 250);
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
            Call(pack, "Credit", 800);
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
            Assert.AreEqual(6, Read(pack, "Gold"));
            Assert.AreEqual(6, Read(state, "LastRuneGold"));
            Assert.AreEqual(2, Read(state, "LastRuneCount"));
        }

        [Test]
        public void ValhallaSavesOncePerExpeditionIncludingAfterReload()
        {
            object state = Activator.CreateInstance(Game("CampaignRecord"));
            var rank = state.GetType().GetField("TempleLevel");
            bool SaveHero() => (bool)Game("Temple").GetMethod("TrySaveHero", Static).Invoke(null, new[] { state });
            rank.SetValue(state, 4);
            Assert.IsFalse(SaveHero());
            rank.SetValue(state, 5);
            Assert.IsTrue(SaveHero());
            Assert.AreEqual(false, Read(state, "Revived"), "The temple never spends a video");
            state = JsonUtility.FromJson(JsonUtility.ToJson(state), Game("CampaignRecord"));
            Assert.IsFalse(SaveHero());
            Call(state, "ClearRun");
            Assert.IsTrue(SaveHero());
        }

        [Test]
        public void RareAndChandelierBonusesStackButNoOrdinaryKillBonusIsAdded()
        {
            object pack = Activator.CreateInstance(Game("ExpeditionPack"));
            int Gold(bool rare, bool lamp) => (int)Game("ExpeditionPack").GetMethod("CreditEnemy", Internal)
                .Invoke(pack, new object[] { 9, rare, lamp });
            Assert.AreEqual(9, Gold(false, false));
            Assert.AreEqual(18, Gold(true, false));
            Assert.AreEqual(19, Gold(false, true));
            Assert.AreEqual(28, Gold(true, true));
            var income = Read(Read(pack, "Journey"), "Income");
            Assert.AreEqual(36, Read(income, "Enemies"));
            Assert.AreEqual(18, Read(income, "Rare"));
            Assert.AreEqual(20, Read(income, "Lamp"));
            Assert.AreEqual(74, Read(pack, "Gold"));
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
            Assert.AreEqual(6, Read(income, "Enemies"));
            Assert.AreEqual(6, Read(income, "Rare"));
            Assert.AreEqual(10, Read(income, "Lamp"));
            Call(state, "Start", 1);
            Assert.IsNull(Read(state, "Passage"));
            Assert.AreEqual(1145, Read(pack, "Gold"));
            foreach (string source in new[] { "Enemies", "Rare", "Lamp", "Heart", "Other" })
            {
                Assert.AreEqual(0, Read(Read(state, "Income"), source));
            }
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
            Assert.AreEqual(8, Read(income, "Enemies"));
            Assert.AreEqual(5, Read(income, "Rare"));
            Assert.AreEqual(0, Read(income, "Lamp"));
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
