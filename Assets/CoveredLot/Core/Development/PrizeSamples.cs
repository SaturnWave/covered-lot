using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The players whose prize cards the picked design draws (docs/design-q198/pick/reward.html, Q229), for the captures run
    /// and the screens' tests: each has just solved the lot of the day that brings their total to 7, 30, 100 or 365, has the
    /// grounds that came before, and has the one before last in use, or CONCRETE.
    /// </summary>
    public static class PrizeSamples
    {
        /// <summary>The desks of the sample's player, whose way to the Daily Lot's page leads past the card.</summary>
        /// <param name="texts">Where the shipped levels' texts are read from, one of which is the day's lot.</param>
        public static Desks DesksOf(PrizeSample sample, ILevelTexts texts) => Desks.None
            .With(DailySamples.DeskOnSolving(DaysIn(sample), texts))
            .With(ShopSamples.DeskOver(BookOf(sample)));

        private static int DaysIn(PrizeSample sample) => sample switch
        {
            PrizeSample.Week => 7,
            PrizeSample.Month => 30,
            PrizeSample.Hundred => 100,
            PrizeSample.Year => 365,
            _ => throw new ArgumentOutOfRangeException(nameof(sample), sample, "Not a sample of the prizes."),
        };

        private static ShopBook BookOf(PrizeSample sample) => sample switch
        {
            PrizeSample.Week => BookWith(LotSkin.Concrete, LotSkin.Cobble),
            PrizeSample.Month => BookWith(LotSkin.Concrete, LotSkin.Cobble, LotSkin.Timber),
            PrizeSample.Hundred => BookWith(LotSkin.Timber, LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble),
            PrizeSample.Year => BookWith(LotSkin.Marble, LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble, LotSkin.Brass),
            _ => throw new ArgumentOutOfRangeException(nameof(sample), sample, "Not a sample of the prizes."),
        };

        /// <summary>The book of a player with these grounds, the last of which they have not been shown yet.</summary>
        private static ShopBook BookWith(LotSkin inUse, params LotSkin[] grounds)
        {
            ShopBook book = ShopBook.Empty;
            foreach (LotSkin ground in grounds)
            {
                book = book.WithGround(ground);
            }

            return book.WithInUse(inUse).WithPrize(Option.Some(grounds[^1]));
        }
    }
}
