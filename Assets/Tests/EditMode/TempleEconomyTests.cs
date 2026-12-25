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
        public void RunePaymentCanOpenTheHubWithoutPretendingABossWasDefeated()
        {
            object pack = Activator.CreateInstance(Game("ExpeditionPack"));
            object state = Read(pack, "Journey");
            Call(pack, "Credit", 497);
            Assert.AreEqual(false, Read(state, "Hub"));
            Call(pack, "SettleRunes", 1);
            Assert.AreEqual(500, Read(pack, "Gold"));
            Assert.AreEqual(true, Read(state, "Hub"));
            Call(pack, "Restore");
            Assert.AreEqual(0, Read(state, "HighestBoss"));
            var boss = JsonUtility.FromJson(@"{""SeparateHubAccess"":true,""HighestBoss"":20,""Passage"":{""Floor"":21}}",
                Game("CampaignRecord"));
            Call(boss, "Restore");
            Assert.AreEqual(false, Read(boss, "Hub"));
            Assert.AreEqual(21, Read(Read(boss, "Passage"), "Floor"));
        }

        [Test]
        public void TempleRequiresBothPricesAndOnlyAllowsTheNextLevel()
        {
            object pack = Activator.CreateInstance(Game("ExpeditionPack"));
            object state = Read(pack, "Journey");
            bool Raise(int level) => (bool)Game("Temple").GetMethod("TryRaise", Static)
                .Invoke(null, new object[] { pack, level });
            Call(pack, "Credit", 500);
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
            Assert.AreEqual(12, Read(pack, "Gold"));
            Assert.AreEqual(12, Read(state, "LastRuneGold"));
            Assert.AreEqual(2, Read(state, "LastRuneCount"));
        }

        [Test]
        public void RareAndChandelierBonusesStackButNoOrdinaryKillBonusIsAdded()
        {
            int Gold(bool rare, bool lamp) => (int)Game("ScoreManager").GetMethod("Bounty", Static)
                .Invoke(null, new object[] { 9, rare, lamp });
            Assert.AreEqual(9, Gold(false, false));
            Assert.AreEqual(18, Gold(true, false));
            Assert.AreEqual(19, Gold(false, true));
            Assert.AreEqual(28, Gold(true, true));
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
