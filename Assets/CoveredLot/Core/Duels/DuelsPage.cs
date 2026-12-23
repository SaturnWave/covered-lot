using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Duels
{
    /// <summary>How many of the player's last duels came out each way: of the 100 the server keeps, those that both have played.</summary>
    public readonly struct DuelCounts
    {
        internal DuelCounts(int won, int drawn, int lost)
        {
            Won = won;
            Drawn = drawn;
            Lost = lost;
        }

        public int Won { get; }

        public int Drawn { get; }

        public int Lost { get; }

        internal static DuelCounts Of(ReadOnlyArray<DuelResult> results)
        {
            int won = 0;
            int drawn = 0;
            int lost = 0;
            foreach (DuelResult result in results)
            {
                if (result is DuelResult.Played played)
                {
                    won += played.Outcome == DuelOutcome.Won ? 1 : 0;
                    drawn += played.Outcome == DuelOutcome.Drawn ? 1 : 0;
                    lost += played.Outcome == DuelOutcome.Lost ? 1 : 0;
                }
            }

            return new DuelCounts(won, drawn, lost);
        }
    }

    /// <summary>The player's duels as their page shows them, and home's ticket in short.</summary>
    public sealed class DuelsPage
    {
        private DuelsPage(DuelBook book, Option<DuelLot> open, bool hasUnsent)
        {
            Rating = book.Rating;
            Counts = DuelCounts.Of(book.Results);
            Open = open;
            HasUnsent = hasUnsent;
            Waiting = book.Waiting;
            Results = book.Results;
            IsNew = !book.PageSeen;
        }

        /// <summary>The player's rating; None until the server first gives it.</summary>
        public Option<ShownRating> Rating { get; }

        public DuelCounts Counts { get; }

        /// <summary>The duel whose try the player has open, to go on with; None when there is none, or its day is over.</summary>
        public Option<DuelLot> Open { get; }

        /// <summary>Whether a try that has ended waits on this phone for the server to count it.</summary>
        public bool HasUnsent { get; }

        /// <summary>The results that wait for a rival, the oldest first.</summary>
        public ReadOnlyArray<DuelWaiting> Waiting { get; }

        /// <summary>The duels that are over, the newest first, each new until the player has been shown it.</summary>
        public ReadOnlyArray<DuelResult> Results { get; }

        /// <summary>Whether the player has never been on the page, which home's ticket says.</summary>
        public bool IsNew { get; }

        /// <summary>How many of the results the player has not been shown yet.</summary>
        public int NewResults
        {
            get
            {
                int count = 0;
                foreach (DuelResult result in Results)
                {
                    count += result.IsNew ? 1 : 0;
                }

                return count;
            }
        }

        /// <param name="book">The player's duels as the phone keeps them.</param>
        /// <param name="now">The UTC time, which tells whether the open try can still be sent.</param>
        internal static DuelsPage Of(DuelBook book, UtcInstant now) => new(
            book,
            book.OpenAt(now).TryGet(out DuelTry.Open? open) ? Option.Some(open.Lot) : Option.None<DuelLot>(),
            hasUnsent: book.Try.TryGet(out DuelTry? own) && own is DuelTry.Ended);
    }
}
