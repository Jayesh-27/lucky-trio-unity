using System;
using NUnit.Framework;

namespace LuckyTrio.Tests
{
    public class SessionTests
    {
        private sealed class Sequence : Random
        {
            private readonly int[] values;
            private int index;
            public Sequence(params int[] values) => this.values = values;
            public override int Next(int maxValue)
            {
                Assert.AreEqual(24, maxValue);
                int symbol = values[index++ % values.Length];
                return StoppingPoints[symbol];
            }

            private static readonly int[] StoppingPoints = { 0, 5, 15, 20 };
        }

        private sealed class RawDraws : Random
        {
            private readonly int draw;
            public RawDraws(int draw) => this.draw = draw;
            public override int Next(int maxValue)
            {
                Assert.AreEqual(24, maxValue);
                return draw;
            }
        }

        [Test]
        public void EveryLineAtEveryBetHasExactlyOneCorrectSettlement()
        {
            int[] multiples = { 30, 5, 10, 15 };
            int wins = 0;
            for (int betIndex = 0; betIndex < 3; betIndex++)
            for (int left = 0; left < 4; left++)
            for (int mid = 0; mid < 4; mid++)
            for (int right = 0; right < 4; right++)
            {
                var game = new SlotSession(new Sequence(left, mid, right));
                for (int i = 0; i < betIndex; i++) game.ChangeBet(1);
                int stake = new[] { 10, 50, 100 }[betIndex];
                int award = left == mid && mid == right ? stake * multiples[left] : 0;
                if (award > 0) wins++;
                Assert.IsTrue(game.TryBegin(out Spin spin));
                Assert.AreEqual(stake, spin.Bet);
                Assert.AreEqual(SlotSession.StartingCredits - stake, game.Credits);
                Assert.AreEqual((Symbol)left, spin[0]);
                Assert.AreEqual((Symbol)mid, spin[1]);
                Assert.AreEqual((Symbol)right, spin[2]);
                Assert.AreEqual(award, spin.Payout);
                Assert.IsFalse(game.TryBegin(out _));
                Assert.IsFalse(game.ChangeBet(-1));
                Assert.IsFalse(game.Refill());
                Assert.IsTrue(game.Settle(spin));
                Assert.IsFalse(game.Settle(spin));
                Assert.AreEqual(SlotSession.StartingCredits - stake + award, game.Credits);
            }
            Assert.AreEqual(12, wins);
        }

        [Test]
        public void VirtualStripHasTheDocumentedWeights()
        {
            var counts = new int[4];
            for (int stop = 0; stop < 24; stop++)
            {
                var game = new SlotSession(new RawDraws(stop));
                Assert.IsTrue(game.TryBegin(out Spin spin));
                counts[(int)spin[0]]++;
            }
            CollectionAssert.AreEqual(new[] { 5, 10, 5, 4 }, counts);
        }

        [Test]
        public void NoLateCallbackCanSettleAnotherSpin()
        {
            var game = new SlotSession(new Sequence(0, 0, 0, 0, 1, 2));
            Assert.IsFalse(game.Settle(null));
            game.TryBegin(out Spin first);
            game.Settle(first);
            game.TryBegin(out Spin next);
            Assert.IsFalse(game.Settle(first));
            Assert.IsTrue(game.Busy);
            Assert.IsTrue(game.Settle(next));
            Assert.AreEqual(1280, game.Credits);
        }

        [Test]
        public void DepletionSupportsFreeRefillAndNoNegativeBalance()
        {
            var game = new SlotSession(new Sequence(0, 1, 2));
            Assert.IsFalse(game.Refill());
            game.ChangeBet(-1);
            Assert.AreEqual(100, game.Bet);
            for (int i = 0; i < 10; i++)
            {
                Assert.IsTrue(game.TryBegin(out Spin loss));
                Assert.IsFalse(game.Refill());
                game.Settle(loss);
            }
            Assert.IsTrue(game.Empty);
            Assert.IsFalse(game.TryBegin(out _));
            Assert.IsFalse(game.ChangeBet(1));
            Assert.IsTrue(game.Refill());
            Assert.AreEqual(SlotSession.StartingCredits, game.Credits);
            Assert.AreEqual(10, game.Bet);
        }

        [Test]
        public void BetsDropToAffordableValuesWhenCreditsAreLow()
        {
            var game = new SlotSession(new Sequence(0, 1, 2));
            game.TryBegin(out Spin opening);
            game.Settle(opening);
            game.ChangeBet(-1);
            for (int i = 0; i < 9; i++)
            {
                game.TryBegin(out Spin loss);
                game.Settle(loss);
            }
            Assert.AreEqual(90, game.Credits);
            Assert.AreEqual(50, game.Bet);
            game.TryBegin(out Spin final);
            game.Settle(final);
            Assert.AreEqual(10, game.Bet);
            Assert.IsFalse(game.ChangeBet(1));
        }
    }
}
