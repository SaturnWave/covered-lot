using System;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// The greybox's test gold (P12 item 5; docs/grilling/p12/design.md decision 6, Q93): a player starts with none and earns
    /// it as the brief's starting economy pays it, 10 for a plain level won, 20 for a covered one and 5 for each star, and
    /// for a level won again only 5 for each star the new win adds (Q125); the fail screen sells the spare bay for 150 and a
    /// rewind for 50. No real money buys it, and it buys nothing else.
    /// </summary>
    public static class TestGold
    {
        public static Gold PlainWin => new(10);

        public static Gold CoveredWin => new(20);

        public static Gold PerStar => new(5);

        /// <summary>The price of the spare bay on the fail screen.</summary>
        public static Gold SparePrice => new(150);

        /// <summary>The price of a rewind on the fail screen, whatever its length.</summary>
        public static Gold RewindPrice => new(50);

        /// <summary>
        /// What a win of the entry's level with these stars pays: for a level not won before, the reward of its kind (covered
        /// when a vehicle starts under a cover) and 5 for each star; for one whose wins have earned
        /// <paramref name="kept"/>, 5 for each star the win adds to them, so nothing when it adds none (Q125).
        /// </summary>
        public static Gold ForWin(CatalogueEntry entry, StarRating stars, Option<StarRating> kept)
        {
            if (kept.TryGet(out StarRating before))
            {
                return new(PerStar.Value * Math.Max(0, (int)stars - (int)before));
            }

            return ForTheFirstWin(entry.HasCovers, stars);
        }

        /// <summary>
        /// What the wins of a level have paid together once the best of them has these stars, whatever the others had. A slot
        /// that has no level any more pays as a plain one.
        /// </summary>
        internal static Gold PaidInAll(SlotKind kind, StarRating best) => ForTheFirstWin(kind == SlotKind.Covered, best);

        private static Gold ForTheFirstWin(bool hasCovers, StarRating stars) => new((hasCovers ? CoveredWin : PlainWin).Value + (PerStar.Value * (int)stars));
    }
}
