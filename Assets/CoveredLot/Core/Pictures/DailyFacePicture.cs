using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// What the Daily Lot's ticket says with its date: the covered lot and its gold before the first try has ended, then the
    /// stamp of how it went. Closed set.
    /// </summary>
    public abstract class DailyFacePicture
    {
        private DailyFacePicture()
        {
        }

        /// <summary>The player has not begun: what the Daily Lot is, beside the covered lot.</summary>
        public sealed class Covered : DailyFacePicture
        {
            internal Covered()
            {
            }

            public string SameForAll { get; } = Copy.DailySameForAll;

            public string FirstTryCounts { get; } = Copy.DailyFirstTryCounts;

            public string LaterTries { get; } = Copy.DailyLaterTries;

            public string GoldTag { get; } = Copy.GoldTag(DailyGold.ADay);
        }

        /// <summary>The first try is open, left to go on with: the covered lot still stands there.</summary>
        public sealed class TryOpen : DailyFacePicture
        {
            internal TryOpen()
            {
            }

            /// <summary>"YOUR FIRST", before the part that stays on one line.</summary>
            public string OpenStart { get; } = Copy.DailyTryOpenStart;

            /// <summary>"TRY IS OPEN"</summary>
            public string OpenEnd { get; } = Copy.DailyTryOpenEnd;

            public string FinishToday { get; } = Copy.DailyFinishToday;

            public string GoldTag { get; } = Copy.GoldTag(DailyGold.ADay);
        }

        /// <summary>The first try solved the lot: the red stamp with the win's stars, the bays it used, the par and the gold.</summary>
        public sealed class Solved : DailyFacePicture
        {
            internal Solved(DailyStanding.Played played)
            {
                DailyResult result = played.Result;
                Stars = Session.Stars.For(result.Peak, result.Par);
                int bays = result.Peak.Bays.Value;
                Bays = Copy.DailyNumber(bays);
                BaysWord = bays == 1 ? Copy.DailyBay : Copy.DailyBays;
                Par = Copy.DailyNumber(result.Par.Bays.Value);
                Gold = Copy.GoldWon(DailyGold.Of(played.Best));
            }

            public string Stamp { get; } = Copy.DailySolved;

            public StarRating Stars { get; }

            /// <summary>The most bays in use at once: "3", before <see cref="BaysWord"/>.</summary>
            public string Bays { get; }

            public string BaysWord { get; }

            public string ParWord { get; } = Copy.DailyPar;

            public string Par { get; }

            /// <summary>What the day has paid so far, "+30", before <see cref="GoldWord"/>.</summary>
            public string Gold { get; }

            public string GoldWord { get; } = Copy.DailyGold;
        }

        /// <summary>The first try did not solve the lot, and no later one has: the quiet stamp, the par, and that a later try still counts for the days.</summary>
        public sealed class NotSolved : DailyFacePicture
        {
            internal NotSolved(DailyResult result) => Par = Copy.DailyNumber(result.Par.Bays.Value);

            public string Stamp { get; } = Copy.DailyNotSolved;

            public string ParWord { get; } = Copy.DailyPar;

            public string Par { get; }

            /// <summary>"A later try still", before the part that stays on one line.</summary>
            public string LaterCountsStart { get; } = Copy.DailyLaterCountsStart;

            /// <summary>"counts for your days."</summary>
            public string LaterCountsEnd { get; } = Copy.DailyLaterCountsEnd;
        }

        /// <summary>A later try solved the lot: the red stamp without stars, which says so, and the par.</summary>
        public sealed class SolvedLater : DailyFacePicture
        {
            internal SolvedLater(DailyStanding.Played played)
            {
                LotBays = played.Bays.Value;
                ParBays = played.Result.Par.Bays.Value;
                Par = Copy.DailyNumber(ParBays);
                ParFlag = Copy.DailyParFlag(ParBays);
            }

            public string Stamp { get; } = Copy.DailySolved;

            /// <summary>"ON A LATER TRY", under the stamp's word.</summary>
            public string Under { get; } = Copy.DailyOnALaterTry;

            public string ParWord { get; } = Copy.DailyPar;

            public string Par { get; }

            /// <summary>How many bays the lot has, which a square window's ticket shows empty, with the flag after par's.</summary>
            public int LotBays { get; }

            /// <summary>How many bays par is.</summary>
            public int ParBays { get; }

            /// <summary>"PAR 3", on that flag.</summary>
            public string ParFlag { get; }
        }

        internal static DailyFacePicture Of(DailyStanding standing) => standing switch
        {
            DailyStanding.NotPlayed => new Covered(),
            DailyStanding.Open => new TryOpen(),
            DailyStanding.Played { Result: { End: DailyEnd.Won } } played => new Solved(played),
            DailyStanding.Played { BestLater: { HasValue: true } } played => new SolvedLater(played),
            DailyStanding.Played played => new NotSolved(played.Result),
            _ => throw new ArgumentOutOfRangeException(nameof(standing), "The ticket has no face for this standing."),
        };
    }
}
