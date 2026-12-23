using System;
using NUnit.Framework;

namespace VikingInADungeon.Tests
{
    public sealed class DoubleTurnTests
    {
        private static readonly Type Speed = Type.GetType("SpeedManager, Assembly-CSharp", true);
        private object _counter;

        [SetUp]
        public void SetUp()
        {
            _counter = Activator.CreateInstance(Speed);
        }

        private bool Act() => (bool)Speed.GetMethod("CheckDoubleMove").Invoke(_counter, null);
        private int Remaining => (int)Speed.GetProperty("Remaining").GetValue(_counter);
        private bool Bonus => (bool)Speed.GetProperty("BonusTurn").GetValue(_counter);
        private void SetRank(int rank) => Speed.GetMethod("Init").Invoke(_counter, new object[] { rank });

        [TestCase(1, 4)]
        [TestCase(2, 3)]
        public void DoubleTurnGrantsExactlyOneExtraActionAtTheShownInterval(int rank, int period)
        {
            SetRank(rank);
            for (int cycle = 0; cycle < 3; cycle++)
            {
                for (int turn = period; turn > 1; turn--)
                {
                    Assert.AreEqual(turn, Remaining);
                    Assert.IsFalse(Act());
                    Assert.IsFalse(Bonus);
                }
                Assert.AreEqual(1, Remaining);
                Assert.IsTrue(Act());
                Assert.IsTrue(Bonus);
                Assert.IsFalse(Act(), "No extra charge from a bonus action");
                Assert.IsFalse(Bonus);
                Assert.AreEqual(period, Remaining);
            }
        }

        [Test]
        public void FloorRestartsCountdownAndNewRunLosesUpgrade()
        {
            SetRank(1);
            Assert.IsFalse(Act());
            Speed.GetMethod("ResetRemain").Invoke(_counter, null);
            Assert.AreEqual(4, Remaining);
            Speed.GetMethod("AddSpeed").Invoke(_counter, new object[] { 1 });
            Assert.AreEqual(3, Remaining);
            Assert.IsFalse(Act());
            Assert.IsFalse(Act());
            Assert.IsTrue(Act());
            SetRank(0);
            Assert.IsFalse(Bonus);
            for (int i = 0; i < 10; i++)
            {
                Assert.IsFalse(Act());
                Assert.Zero(Remaining);
            }
        }
    }
}
