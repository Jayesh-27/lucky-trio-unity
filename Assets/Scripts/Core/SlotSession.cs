using System;

namespace LuckyTrio
{
    /// <summary>Owns virtual credits and transaction state, independent of Unity timing.</summary>
    public sealed class SlotSession
    {
        public const int StartingCredits = 1000;
        private static readonly int[] Bets = { 10, 50, 100 };
        private readonly Random random;
        private int betIndex;
        private Spin pending;

        public int Credits { get; private set; } = StartingCredits;
        public int Bet => Bets[betIndex];
        public bool Busy => pending != null;
        public bool Empty => Credits < Bets[0];

        // One PRNG per session. Presentation effects never consume outcome draws.
        public SlotSession(Random random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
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

        public bool TryBegin(out Spin spin)
        {
            spin = null;
            if (Busy || Credits < Bet) return false;

            spin = new Spin(Bet, Draw(), Draw(), Draw());
            pending = spin;
            Credits -= spin.Bet;
            return true;
        }

        private Symbol Draw()
        {
            // Each independent draw uses the same virtual strip weights:
            // 5 sevens, 10 cherries, 5 bells and 4 BAR symbols out of 24.
            int stop = random.Next(24);
            if (stop < 5) return Symbol.Seven;
            if (stop < 15) return Symbol.Cherries;
            return stop < 20 ? Symbol.Bell : Symbol.Bars;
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
