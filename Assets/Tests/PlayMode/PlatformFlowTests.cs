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
        public IEnumerator DecliningRevivalSettlesWithoutOfferingExtraLoot()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            var hook = GameType("YandexGameBridge").GetField("TestVideo", BindingFlags.Static | BindingFlags.NonPublic);
            hook.SetValue(null, (Action<Action<bool>>)(_ => Assert.Fail("Unrequested video")));
            try
            {
                GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 70 });
                Damage(Hero, 999);
                yield return Until(() => CanPress("EndRun"), "end without video");
                Click("EndRun");
                yield return Until(() => CanPress("GameOverPanel/Return"), "result after decline");
                Assert.IsNull(GameObject.Find("DoubleLoot"));
                Assert.IsFalse((bool)Read(ExpeditionState(), "Revived"));
                Assert.AreEqual(70, ExpeditionValue("Gold"));
            }
            finally
            {
                hook.SetValue(null, null);
            }
        }

        [UnityTest]
        public IEnumerator RewardedReturnPreservesCellThenDoublesOnlyEarnedCurrenciesOnce()
        {
            yield return LoadDamageHero(@"{""FirstBlood"":1}", false);
            var bridge = GameType("YandexGameBridge");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            bool Grant(string id, string token) =>
                (bool)bridge.GetMethod("Deliver", flags).Invoke(null, new object[] { id, token });
            Assert.IsFalse(Grant("gold_-100", "malformed"));
            Assert.IsFalse(Grant("gems_0", "empty"));
            Assert.IsFalse(Grant("gold_100", ""));
            Assert.IsTrue(Grant("gems_12", "paid1"));
            Assert.IsTrue(Grant("gems_12", "paid1"));
            Assert.IsTrue(Grant("gold_300", "paid2"));
            Assert.AreEqual(300, ExpeditionValue("Gold"));
            var journey = ExpeditionState();
            Assert.AreEqual(12, Read(journey, "Gems"));
            var loaded = Activator.CreateInstance(GameType("GameInfoManager"));
            Call(loaded, "Init");
            var durable = Read(loaded, "Pack");
            Assert.AreEqual(300, Read(durable, "Gold"));
            Assert.AreEqual(12, Read(Read(durable, "Journey"), "Gems"));
            Assert.AreEqual(2, ((IList)Read(durable, "PurchaseReceipts")).Count);
            GameType("Expedition").GetMethod("Collect").Invoke(null, new object[] { 105 });
            GameType("Fellowship").GetMethod("CreditStones", flags).Invoke(null, new object[] { 3, true });
            var hook = bridge.GetField("TestVideo", flags);
            Action<bool> reply = null;
            hook.SetValue(null, (Action<Action<bool>>)(callback => reply = callback));
            try
            {
                var cell = Cell(Hero);
                Damage(Hero, 999);
                yield return Until(() => CanPress("Revive"), "revival offered");
                yield return Snapshot("revive");
                Click("Revive");
                reply(false);
                Assert.AreEqual(0, Read(Hero, "XP"));
                Assert.AreEqual(false, Read(journey, "Revived"));
                Click("Revive");
                reply(true);
                yield return Ready();
                Assert.AreSame(cell, Cell(Hero));
                Assert.AreEqual(Read(Hero, "MaxHealth"), Read(Hero, "XP"));
                Assert.AreEqual(true, Read(Hero, "IsAlife"));
                Assert.AreEqual(true, Read(journey, "Revived"));
                Damage(Hero, 999);
                yield return Until(() => CanPress("DoubleLoot"), "one more video after final death");
                Assert.IsNull(GameObject.Find("Revive"));
                Assert.IsFalse(CanPress("VisitHub"));
                Assert.AreEqual(405, ExpeditionValue("Gold"));
                yield return Until(() => TreeText("LootSummary").EndsWith("+105"), "gold tallied");
                yield return Snapshot("defeat-before-video");
                Click("DoubleLoot");
                reply(false);
                Assert.AreEqual(405, ExpeditionValue("Gold"));
                Click("DoubleLoot");
                reply(true);
                reply(true);
                yield return null;
                Assert.AreEqual(510, ExpeditionValue("Gold"));
                Assert.AreEqual(18, Read(journey, "Gems"));
                Assert.AreEqual("+6", TreeText("GemSummary"));
                Assert.IsTrue(CanPress("VisitHub"));
                Assert.IsNull(GameObject.Find("HubUnlock"));
                Assert.IsFalse(CanPress("DoubleLoot"));
                yield return Snapshot("defeat-doubled");
            }
            finally
            {
                hook.SetValue(null, null);
            }
        }
    }
}
#endif
