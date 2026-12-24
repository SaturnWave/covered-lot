using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>A try the player can go on with, and when it must be sent by.</summary>
    public sealed class OpenDuel
    {
        internal OpenDuel(DuelLot lot, NearMoment due)
        {
            Lot = lot;
            Due = due;
        }

        public DuelLot Lot { get; }

        public DuelId Duel => Lot.Duel;

        /// <summary>When the try's day is over (Q193).</summary>
        public NearMoment Due { get; }
    }

    /// <summary>A try that has ended and waits on this phone for the server to count it, and when it must be sent by.</summary>
    public sealed class UnsentDuel
    {
        internal UnsentDuel(DuelId duel, Option<NearMoment> due)
        {
            Duel = duel;
            Due = due;
        }

        public DuelId Duel { get; }

        /// <summary>When the try's day is over; None once it is, when the server counts the try as given up (Q193).</summary>
        public Option<NearMoment> Due { get; }
    }

    /// <summary>A result of the player's that waits for a rival or for a friend, and since when.</summary>
    public sealed class WaitingDuel
    {
        internal WaitingDuel(DuelWaiting result, Option<NearMoment> since)
        {
            Result = result;
            Since = since;
        }

        public DuelWaiting Result { get; }

        public DuelId Duel => Result.Duel;

        /// <summary>When the server counted it; None for a time that is none of the calendar's, which no answer has.</summary>
        public Option<NearMoment> Since { get; }
    }

    /// <summary>The player's duels as their page shows them, and home's ticket in short.</summary>
    public sealed class DuelsPage
    {
        private readonly ReadOnlyArray<DuelId> _newLines;

        private DuelsPage(DuelBook book, Option<OpenDuel> open, Option<UnsentDuel> unsent, ReadOnlyArray<WaitingDuel> waiting)
        {
            Rating = book.Rating;
            Counts = DuelCounts.Of(book.Results);
            Open = open;
            Unsent = unsent;
            Waiting = waiting;
            Results = book.Results;
            IsNew = !book.PageSeen;
            _newLines = book.Lines == LinesSwitch.On ? book.NewLines : ReadOnlyArray.Empty<DuelId>();
        }

        /// <summary>The player's rating; None until the server first gives it.</summary>
        public Option<ShownRating> Rating { get; }

        public DuelCounts Counts { get; }

        /// <summary>The duel whose try the player has open, to go on with; None when there is none, or its day is over.</summary>
        public Option<OpenDuel> Open { get; }

        /// <summary>The duel whose try has ended and is not counted yet; None when there is none.</summary>
        public Option<UnsentDuel> Unsent { get; }

        /// <summary>The results that wait for a rival, the oldest first.</summary>
        public ReadOnlyArray<WaitingDuel> Waiting { get; }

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

        /// <summary>Whether the opponent of one of the results has said a line that the player has not been shown yet (Q232); never with the lines switched off.</summary>
        public bool HasNewLine(DuelId duel) => _newLines.Contains(duel);

        /// <param name="book">The player's duels as the phone keeps them.</param>
        /// <param name="now">The UTC time, which tells whether the player's own try can still be sent.</param>
        /// <param name="near">How the player tells a moment near now.</param>
        internal static DuelsPage Of(DuelBook book, UtcInstant now, Func<UtcInstant, NearMoment> near)
        {
            var waiting = new List<WaitingDuel>(book.Waiting.Count);
            foreach (DuelWaiting result in book.Waiting)
            {
                waiting.Add(new WaitingDuel(
                    result, DuelAnswerJson.InstantOf(result.Since).TryGet(out UtcInstant since) ? Option.Some(near(since)) : Option.None<NearMoment>()));
            }

            return new DuelsPage(
                book,
                book.OpenAt(now).TryGet(out DuelTry.Open? open) ? Option.Some(new OpenDuel(open.Lot, near(open.Lot.Due))) : Option.None<OpenDuel>(),
                book.Try.TryGet(out DuelTry? own) && own is DuelTry.Ended ended
                    ? Option.Some(new UnsentDuel(ended.Duel, ended.Lot.DueAsOf(now, near)))
                    : Option.None<UnsentDuel>(),
                ReadOnlyArray.CopyOf(waiting));
        }
    }
}
