using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// What the try that solved a day's lot came to, on the day's ticket: the stamp's word with its stars, the bays it used
    /// beside par, and the gold the day has paid for those stars (Q227).
    /// </summary>
    public sealed class DailyWinPicture
    {
        internal DailyWinPicture(DailyResult win)
        {
            Stars = Session.Stars.For(win.Peak, win.Par);
            int bays = win.Peak.Bays.Value;
            Bays = Copy.DailyNumber(bays);
            BaysWord = bays == 1 ? Copy.DailyBay : Copy.DailyBays;
            Par = Copy.DailyNumber(win.Par.Bays.Value);
            Gold = Copy.GoldWon(DailyGold.Of(win));
        }

        public string Stamp { get; } = Copy.DailySolved;

        public StarRating Stars { get; }

        /// <summary>The most bays in use at once: "3", before <see cref="BaysWord"/>.</summary>
        public string Bays { get; }

        public string BaysWord { get; }

        /// <summary>"PAR", before <see cref="Par"/>.</summary>
        public string ParWord { get; } = Copy.DailyPar;

        public string Par { get; }

        /// <summary>"+30", before <see cref="GoldWord"/>.</summary>
        public string Gold { get; }

        public string GoldWord { get; } = Copy.DailyGold;
    }
}
