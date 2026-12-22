using System;

namespace LuckyTrio
{
    // Keep these IDs in the same order as Underpin's slot-symbol1..4 sprites.
    public enum Symbol { Seven, Cherries, Bell, Bars }

    public static class Paytable
    {
        public static int Multiplier(Symbol symbol) => symbol switch
        {
            Symbol.Cherries => 5,
            Symbol.Bell => 10,
            Symbol.Bars => 15,
            Symbol.Seven => 30,
            _ => throw new ArgumentOutOfRangeException(nameof(symbol))
        };
    }

    /// <summary>An immutable receipt shared by the balance and all three reels.</summary>
    public sealed class Spin
    {
        private readonly Symbol[] stops;
        public int Bet { get; }
        public int Payout { get; }
        public Symbol this[int reel] => stops[reel];

        internal Spin(int bet, Symbol left, Symbol middle, Symbol right)
        {
            Bet = bet;
            stops = new[] { left, middle, right };
            // Payout is the full credit award. The stake has already been deducted.
            Payout = left == middle && middle == right ? bet * Paytable.Multiplier(left) : 0;
        }
    }
}
