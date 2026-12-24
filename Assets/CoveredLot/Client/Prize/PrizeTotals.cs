using System;
using CoveredLot.Core.Shop;

namespace CoveredLot.Client.Prize
{
    /// <summary>The four totals of days solved at which the Daily Lot gives a ground (Q103), each known by the ground it gives.</summary>
    internal static class PrizeTotals
    {
        /// <summary>The one of these four that is for this ground's total: 7 days give COBBLE, 30 TIMBER, 100 MARBLE and 365 BRASS.</summary>
        public static T Pick<T>(LotSkin ground, T week, T month, T hundred, T year) => ground switch
        {
            LotSkin.Cobble => week,
            LotSkin.Timber => month,
            LotSkin.Marble => hundred,
            LotSkin.Brass => year,
            _ => throw new ArgumentOutOfRangeException(nameof(ground), ground, "The Daily Lot gives no such ground."),
        };
    }
}
