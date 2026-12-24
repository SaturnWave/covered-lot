using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Daily
{
    /// <summary>How the player stands with a day's lot, which its page and the home's ticket show. Closed set.</summary>
    public abstract class DailyStanding
    {
        private DailyStanding()
        {
        }

        /// <summary>The player has not begun their first try, as far as the phone knows.</summary>
        public sealed class NotPlayed : DailyStanding
        {
            internal NotPlayed()
            {
            }
        }

        /// <summary>The first try is open, left to go on with.</summary>
        public sealed class Open : DailyStanding
        {
            internal Open()
            {
            }
        }

        /// <summary>The first try has ended.</summary>
        public sealed class Played : DailyStanding
        {
            internal Played(DailyResult result, BayCount bays, Option<DailyResult> bestLater, DailyFigures figures)
            {
                Result = result;
                Bays = bays;
                BestLater = bestLater;
                Figures = figures;
            }

            /// <summary>How the first try ended.</summary>
            public DailyResult Result { get; }

            /// <summary>The lot's bays, the most a win can have in use.</summary>
            public BayCount Bays { get; }

            /// <summary>The best later try, once one has solved the lot with more stars than the first try earned (Q227); None before.</summary>
            public Option<DailyResult> BestLater { get; }

            /// <summary>The best try so far, whose stars the day's gold goes by: the first, unless a later one earned more.</summary>
            public DailyResult Best => BestLater.Or(Result);

            public DailyFigures Figures { get; }
        }
    }

    /// <summary>What the phone has of everyone's figures of a day the player has played. Closed set.</summary>
    public abstract class DailyFigures
    {
        private DailyFigures()
        {
        }

        /// <summary>The figures as the server last gave them; they count the player's own first try.</summary>
        public sealed class Given : DailyFigures
        {
            internal Given(DailyTally tally) => Tally = tally;

            public DailyTally Tally { get; }
        }

        /// <summary>The server has not counted the player's try yet: the phone sends its record when it next can.</summary>
        public sealed class Awaited : DailyFigures
        {
            internal Awaited()
            {
            }
        }

        /// <summary>The server refused the player's try, so the phone gets no figures of the day.</summary>
        public sealed class Refused : DailyFigures
        {
            internal Refused()
            {
            }
        }

        /// <summary>The player had their online data deleted, this day's with it, so the phone gets no figures of the day.</summary>
        public sealed class Deleted : DailyFigures
        {
            internal Deleted()
            {
            }
        }
    }
}
