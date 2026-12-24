using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// What the Daily Lot's ticket says with its date: the covered lot and its gold before the first try has ended, then the
    /// stamp of the day's best try. Closed set.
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

            public string GoldTag { get; } = Copy.GoldTag(DailyGold.AStar);
        }

        /// <summary>The first try is open, left to go on with: the covered lot still stands there.</summary>
        public sealed class TryOpen : DailyFacePicture
        {
            internal TryOpen()
            {
            }

            /// <summary>"YOUR FIRST", before the part that stays on one line.</summary>
            public string OpenStart { get; } = Copy.DailyTryOpenLines[0];

            /// <summary>"TRY IS OPEN"</summary>
            public string OpenEnd { get; } = Copy.DailyTryOpenLines[1];

            public string FinishToday { get; } = Copy.DailyFinishToday;

            public string GoldTag { get; } = Copy.GoldTag(DailyGold.AStar);
        }

        /// <summary>The first try solved the lot, and no later one has earned more stars: the red stamp, and what the win came to.</summary>
        public sealed class Solved : DailyFacePicture
        {
            internal Solved(DailyResult first) => Win = new DailyWinPicture(first);

            public DailyWinPicture Win { get; }
        }

        /// <summary>The first try did not solve the lot, and no later one has: the quiet stamp, the par, and that a later try still earns the day.</summary>
        public sealed class NotSolved : DailyFacePicture
        {
            internal NotSolved(DailyResult result) => Par = Copy.DailyNumber(result.Par.Bays.Value);

            public string Stamp { get; } = Copy.DailyNotSolved;

            public string ParWord { get; } = Copy.DailyPar;

            public string Par { get; }

            /// <summary>"A later try still earns the day and its gold.": on three lines on a square window, on two on a wide one, and on one on the hanging ticket.</summary>
            public static ReadOnlyArray<string> LaterEarnsOn(TicketForm form) => form switch
            {
                TicketForm.Square => Copy.DailyLaterEarnsInThree,
                TicketForm.Wide => Copy.DailyLaterEarnsInTwo,
                _ => ReadOnlyArray.Of(Copy.InOneLine(Copy.DailyLaterEarnsInTwo)),
            };
        }

        /// <summary>
        /// A later try earned the day's stars, since the first did not solve the lot, or earned fewer: the red stamp, which says
        /// so, and what that win came to.
        /// </summary>
        public sealed class SolvedLater : DailyFacePicture
        {
            internal SolvedLater(DailyResult best) => Win = new DailyWinPicture(best);

            public DailyWinPicture Win { get; }

            /// <summary>"ON A LATER TRY", under the stamp's stars.</summary>
            public string Under { get; } = Copy.DailyOnALaterTry;
        }

        internal static DailyFacePicture Of(DailyStanding standing) => standing switch
        {
            DailyStanding.NotPlayed => new Covered(),
            DailyStanding.Open => new TryOpen(),
            DailyStanding.Played { BestLater: { HasValue: true } } played => new SolvedLater(played.Best),
            DailyStanding.Played { Result: { End: DailyEnd.Won } } played => new Solved(played.Result),
            DailyStanding.Played played => new NotSolved(played.Result),
            _ => throw new ArgumentOutOfRangeException(nameof(standing), "The ticket has no face for this standing."),
        };
    }
}
