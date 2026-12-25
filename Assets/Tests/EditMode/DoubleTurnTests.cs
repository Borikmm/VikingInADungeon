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
        public void ThrowerAndCommonDoubleTurnKeepIndependentRhythmsWithoutTripleTurns()
        {
            SetRank(2);
            Speed.GetMethod("StartFloor").Invoke(_counter, new object[] { 4 });
            for (int turn = 1; turn <= 12; turn++)
            {
                int next = Math.Min(3 - (turn - 1) % 3, 2 - (turn - 1) % 2);
                Assert.AreEqual(next, Remaining);
                bool extra = turn % 2 == 0 || turn % 3 == 0;
                Assert.AreEqual(extra, Act());
                if (extra)
                {
                    Assert.IsFalse(Act());
                }
            }
        }

        [TestCase(1, 5)]
        [TestCase(2, 4)]
        [TestCase(3, 3)]
        [TestCase(4, 2)]
        public void ThrowerAgilityCountsRegularActionsOnlyAndResetsOnDescent(int rank, int period)
        {
            SetRank(0);
            Speed.GetMethod("StartFloor").Invoke(_counter, new object[] { rank });
            for (int cycle = 0; cycle < 3; cycle++)
            {
                for (int turn = 1; turn <= period; turn++)
                {
                    Assert.AreEqual(period - turn + 1, Remaining);
                    Assert.AreEqual(turn == period, Act());
                }
                Assert.IsTrue(Bonus);
                Assert.IsFalse(Act());
            }
            Assert.IsFalse(Act());
            Speed.GetMethod("ResetRemain").Invoke(_counter, null);
            Assert.AreEqual(period, Remaining);
            SetRank(0);
            Assert.AreEqual(0, Remaining);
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
