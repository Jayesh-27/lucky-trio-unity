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
            public int FirstBound { get; private set; }
            public Sequence(params int[] values) => this.values = values;
            public override int Next(int maxValue)
            {
                if (index == 0) FirstBound = maxValue;
                int value = values[index++ % values.Length];
                Assert.That(value, Is.InRange(0, maxValue - 1));
                return value;
            }
        }

        [TestCase(false, 6, 1)]

        public void EachModeUsesTheAdvertisedTicketOdds(bool testMode, int ticketCount, int winners)
        {
            int wins = 0;
            for (int ticket = 0; ticket < ticketCount; ticket++)
            {
                var draws = new Sequence(ticket, 0);
                var game = new SlotSession(draws, testMode);
                Assert.AreEqual(testMode, game.TestMode);
                Assert.IsTrue(game.TryBegin(out Spin spin));
                Assert.AreEqual(ticketCount, draws.FirstBound);
                if (spin.Payout > 0) wins++;
            }
            Assert.AreEqual(winners, wins);
        }

        [Test]
        public void TestWinsAreIsolatedAndManualWinsDoNotAdvanceTheCycle()
        {
            var normal = new SlotSession(new Sequence(1, 0));
            Assert.IsFalse(normal.TryTestWin(out _));
            var test = new SlotSession(new Sequence(0), true);
            for (int i = 1; i <= 12; i++)
            {
                Assert.IsTrue(test.TryBegin(out var spin));
                Assert.IsFalse(test.TryTestWin(out _));
                Assert.AreEqual(i % 3 == 0, spin.Payout > 0);
                Assert.IsTrue(test.Settle(spin));
                Assert.IsTrue(test.TryTestWin(out var win));
                Assert.Greater(win.Payout, 0);
                Assert.IsTrue(test.Settle(win));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EveryLineAtEveryBetHasExactlyOneCorrectSettlement(bool testMode)
        {
            int[] bets = { 10, 50, 100, 250, 500 };
            int[] multiples = { 30, 5, 10, 15 };
            int winTicket = testMode ? 1 : 0;
            int lossTicket = testMode ? 0 : 1;
            for (int betIndex = 0; betIndex < bets.Length; betIndex++)
            {
                var lines = new bool[4, 4, 4];
                var winCounts = new int[4];
                // One pass over the 60 equally likely losses and 20 weighted win tickets.
                for (int ticket = 0; ticket < 80; ticket++)
                {
                    bool win = ticket >= 60;
                    int index = win ? ticket - 60 : ticket;
                    var draws = testMode ? new Sequence(index) : new Sequence(win ? winTicket : lossTicket, index);
                    var game = new SlotSession(draws, testMode);
                    for (int i = 0; i < betIndex; i++) game.ChangeBet(1);
                    int stake = bets[betIndex];
                    Spin spin;
                    Assert.IsTrue(testMode && win ? game.TryTestWin(out spin) : game.TryBegin(out spin));
                    int left = (int)spin[0];
                    int middle = (int)spin[1];
                    int right = (int)spin[2];
                    Assert.AreEqual(win, left == middle && middle == right);
                    lines[left, middle, right] = true;
                    if (win) winCounts[left]++;

                    int award = win ? stake * multiples[left] : 0;
                    Assert.AreEqual(stake, spin.Bet);
                    Assert.AreEqual(SlotSession.StartingCredits - stake, game.Credits);
                    Assert.AreEqual(award, spin.Payout);
                    Assert.IsFalse(game.TryBegin(out _));
                    Assert.IsFalse(game.ChangeBet(-1));
                    Assert.IsFalse(game.Refill());
                    Assert.IsTrue(game.Settle(spin));
                    Assert.IsFalse(game.Settle(spin));
                    Assert.AreEqual(SlotSession.StartingCredits - stake + award, game.Credits);
                }

                foreach (bool seen in lines) Assert.IsTrue(seen);
                CollectionAssert.AreEqual(new[] { 1, 12, 5, 2 }, winCounts);
            }
        }

        [Test]
        public void TestCreditsStayInTheTestSession()
        {
            var live = new SlotSession(new Sequence(1, 0));
            var test = new SlotSession(new Sequence(19), testMode: true);
            Assert.IsFalse(live.TestMode);
            Assert.IsTrue(test.TryTestWin(out Spin win));
            Assert.IsFalse(live.Settle(win));
            Assert.IsTrue(test.Settle(win));
            Assert.AreEqual(1290, test.Credits);
            Assert.AreEqual(SlotSession.StartingCredits, live.Credits);
        }

        [Test]
        public void NoLateCallbackCanSettleAnotherSpin()
        {
            var game = new SlotSession(new Sequence(0, 19, 1, 0));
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
            var game = new SlotSession(new Sequence(1, 0));
            Assert.IsFalse(game.Refill());
            game.ChangeBet(1);
            game.ChangeBet(1);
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
            var game = new SlotSession(new Sequence(1, 0));
            game.TryBegin(out Spin opening);
            game.Settle(opening);
            game.ChangeBet(1);
            game.ChangeBet(1);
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
