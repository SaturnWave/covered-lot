using System;

namespace CoveredLot.Core.Insights
{
    /// <summary>
    /// The player's Insight charges from the moment they are taught it (Q105): three then, one more for every three covered
    /// levels won and for each Daily Lot solved, and three at most, so one earned beside three is lost. Immutable.
    /// </summary>
    public sealed class InsightStock
    {
        /// <summary>The most charges a player holds, which the teaching gives them at once.</summary>
        public const int Most = 3;

        /// <summary>How many covered levels won earn a charge.</summary>
        public const int WinsPerCharge = 3;

        internal InsightStock(int charges, int winsTowardNext)
        {
            if (charges < 0 || charges > Most)
            {
                throw new ArgumentOutOfRangeException(nameof(charges), charges, "A player holds 0 to 3 charges.");
            }

            if (winsTowardNext < 0 || winsTowardNext >= WinsPerCharge)
            {
                throw new ArgumentOutOfRangeException(nameof(winsTowardNext), winsTowardNext, "0 to 2 wins count toward the next charge.");
            }

            Charges = charges;
            WinsTowardNext = winsTowardNext;
        }

        /// <summary>What the teaching gives.</summary>
        public static InsightStock WhenTaught { get; } = new(Most, 0);

        public int Charges { get; }

        /// <summary>The covered levels won since the last charge they earned, or since the teaching: 0 to 2.</summary>
        public int WinsTowardNext { get; }

        internal InsightStock WithOneMore() => new(Math.Min(Charges + 1, Most), WinsTowardNext);

        /// <summary>The stock after a covered level's win: every third one earns a charge.</summary>
        internal InsightStock WithACoveredWin() =>
            WinsTowardNext + 1 < WinsPerCharge ? new(Charges, WinsTowardNext + 1) : new InsightStock(Charges, 0).WithOneMore();

        /// <summary>The stock with a charge spent. It holds one.</summary>
        internal InsightStock WithOneSpent() => new(Charges - 1, WinsTowardNext);
    }
}
