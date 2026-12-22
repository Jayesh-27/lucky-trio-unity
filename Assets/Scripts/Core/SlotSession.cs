using System;
using System.Collections.Generic;

namespace LuckyTrio
{
    /// <summary>Owns virtual credits and transaction state, independent of Unity timing.</summary>
    public sealed class SlotSession
    {
        public const int StartingCredits = 1000;
        private static readonly int[] Bets = { 10, 50, 100, 250, 500 };
        private static readonly (Symbol Left, Symbol Middle, Symbol Right)[] LosingLines = BuildLosingLines();
        private readonly Random random;
        private int betIndex;
        private int testStep;
        public int SpinsToWin => 3 - testStep;
        private Spin pending;

        public bool TestMode { get; }
        public int Credits { get; private set; } = StartingCredits;
        public int Bet => Bets[betIndex];
        public bool Busy => pending != null;
        public bool Empty => Credits < Bets[0];

        // One PRNG per session. Presentation effects never consume outcome draws.
        public SlotSession(Random random, bool testMode = false)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            TestMode = testMode;
        }

        public bool ChangeBet(int direction)
        {
            if (Busy || Empty || direction == 0) return false;
            int original = betIndex;
            do
            {
                betIndex = (betIndex + Math.Sign(direction) + Bets.Length) % Bets.Length;
            } while (Bet > Credits);
            return betIndex != original;
        }

        public bool TryBegin(out Spin spin) => Begin(false, out spin);

        public bool TryTestWin(out Spin spin) => Begin(true, out spin);

        private bool Begin(bool forceWin, out Spin spin)
        {
            spin = null;
            if ((forceWin && !TestMode) || Busy || Credits < Bet) return false;

            // The manual test button leaves the loss, loss, win cycle untouched.
            if (TestMode && !forceWin) testStep = (testStep + 1) % 3;
            bool match = TestMode ? forceWin || testStep == 0 : random.Next(6) == 0;
            spin = DrawSpin(match);
            pending = spin;
            Credits -= spin.Bet;
            return true;
        }

        private Spin DrawSpin(bool match)
        {
            if (match)
            {
                Symbol symbol = DrawWinningSymbol();
                return new Spin(Bet, symbol, symbol, symbol);
            }

            var line = LosingLines[random.Next(LosingLines.Length)];
            return new Spin(Bet, line.Left, line.Middle, line.Right);
        }

        private Symbol DrawWinningSymbol()
        {
            // Split 20 equally likely tickets among cherries, bells, BARs and sevens.
            int ticket = random.Next(20);
            if (ticket < 12) return Symbol.Cherries;
            if (ticket < 17) return Symbol.Bell;
            return ticket < 19 ? Symbol.Bars : Symbol.Seven;
        }

        private static (Symbol, Symbol, Symbol)[] BuildLosingLines()
        {
            // Enumerate once so all 60 nonmatching lines have the same probability.
            var symbols = (Symbol[])Enum.GetValues(typeof(Symbol));
            var lines = new List<(Symbol, Symbol, Symbol)>();
            foreach (Symbol left in symbols)
            foreach (Symbol middle in symbols)
            foreach (Symbol right in symbols)
            {
                if (left != middle || middle != right)
                    lines.Add((left, middle, right));
            }
            return lines.ToArray();
        }

        public bool Settle(Spin finished)
        {
            // Only the current receipt may complete this spin. Late callbacks from
            // an earlier spin and double-clicks cannot award the same prize twice.
            if (pending == null || !ReferenceEquals(pending, finished)) return false;
            Credits += finished.Payout;
            pending = null;
            while (betIndex > 0 && Bet > Credits) betIndex--;
            return true;
        }

        public bool Refill()
        {
            if (Busy || !Empty) return false;
            Credits = StartingCredits;
            betIndex = 0;
            return true;
        }
    }
}
