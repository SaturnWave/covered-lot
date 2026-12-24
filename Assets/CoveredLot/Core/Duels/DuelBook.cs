using System;
using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Duels
{
    /// <summary>
    /// What the phone keeps of the player's duels: the rating, the results that wait and the past ones, as the server last gave
    /// them, their own try, and whether they have been on the duels' page, which takes the NEW off home's ticket. The server
    /// marks a result new once, in the first answer that carries it; here one stays new until the player has been shown it.
    /// Immutable; the desk turns it over (<see cref="DuelDesk"/>), and <see cref="DuelBookJson"/> writes it.
    /// </summary>
    public sealed class DuelBook
    {
        internal DuelBook(
            bool pageSeen,
            Option<ShownRating> rating,
            ReadOnlyArray<DuelWaiting> waiting,
            ReadOnlyArray<DuelResult> results,
            Option<DuelTry> ownTry)
        {
            PageSeen = pageSeen;
            Rating = rating;
            Waiting = waiting;
            Results = results;
            Try = ownTry;
        }

        /// <summary>A player's before their first visit.</summary>
        public static DuelBook Empty { get; } = new(
            pageSeen: false,
            Option.None<ShownRating>(),
            ReadOnlyArray.Empty<DuelWaiting>(),
            ReadOnlyArray.Empty<DuelResult>(),
            Option.None<DuelTry>());

        /// <summary>Whether the player has been on the duels' page.</summary>
        public bool PageSeen { get; }

        /// <summary>The player's rating; None until the server first gives it.</summary>
        public Option<ShownRating> Rating { get; }

        /// <summary>The player's results that wait for a rival, the oldest first: at most three (Q193).</summary>
        public ReadOnlyArray<DuelWaiting> Waiting { get; }

        /// <summary>The player's last duels that are over, the newest first: at most 100.</summary>
        public ReadOnlyArray<DuelResult> Results { get; }

        /// <summary>The player's own try, open or ended; None when they have none.</summary>
        public Option<DuelTry> Try { get; }

        /// <summary>The player's try that they can go on with now; None when they have none open, or its day is over, when the server counts it as given up (Q193).</summary>
        internal Option<DuelTry.Open> OpenAt(UtcInstant now) =>
            Try.TryGet(out DuelTry? own) && own is DuelTry.Open open && now.UnixSeconds < open.Lot.Due.UnixSeconds
                ? Option.Some(open)
                : Option.None<DuelTry.Open>();

        /// <summary>The result of the duel, among those that wait for a rival; None when it is not one of them.</summary>
        internal Option<DuelWaiting> WaitingIn(DuelId duel)
        {
            foreach (DuelWaiting waiting in Waiting)
            {
                if (waiting.Duel.Equals(duel))
                {
                    return Option.Some(waiting);
                }
            }

            return Option.None<DuelWaiting>();
        }

        /// <summary>The result of the duel, among those that are over; None when it is not one of them.</summary>
        internal Option<DuelResult> ResultIn(DuelId duel)
        {
            foreach (DuelResult result in Results)
            {
                if (result.Duel.Equals(duel))
                {
                    return Option.Some(result);
                }
            }

            return Option.None<DuelResult>();
        }

        internal DuelBook WithPageSeen() => new(pageSeen: true, Rating, Waiting, Results, Try);

        internal DuelBook WithTry(DuelTry next) => new(PageSeen, Rating, Waiting, Results, Option.Some(next));

        internal DuelBook WithoutTry() => new(PageSeen, Rating, Waiting, Results, Option.None<DuelTry>());

        /// <summary>This book once the servers hold nothing of the player any more: a new player's, who knows the duels' page if this one did.</summary>
        internal DuelBook WithNothingOnline() => PageSeen ? Empty.WithPageSeen() : Empty;

        /// <summary>This book with the server's answer in place of what it held of the rating and the results. The own try stays as it is.</summary>
        internal DuelBook With(DuelsAnswer answer)
        {
            var results = new List<DuelResult>(answer.Results.Count);
            foreach (DuelResult result in answer.Results)
            {
                results.Add(result.Marked(IsNews(result)));
            }

            return new(PageSeen, Option.Some(new ShownRating(answer.Rating, answer.IsProvisional)), answer.Waiting, ReadOnlyArray.CopyOf(results), Try);
        }

        /// <summary>
        /// This book with a result that waits from now on, after the others. When three waited before, a rival has taken one of
        /// them since the server last told, or this one could not wait: the oldest, the likeliest, leaves the list until the
        /// server tells which.
        /// </summary>
        internal DuelBook WithWaiting(DuelWaiting result)
        {
            var waiting = new List<DuelWaiting>(Waiting) { result };
            if (waiting.Count > DuelRules.MostWaiting)
            {
                waiting.RemoveAt(0);
            }

            return new(PageSeen, Rating, ReadOnlyArray.CopyOf(waiting), Results, Try);
        }

        /// <summary>
        /// This book with a duel that the player's own record has ended, the newest, and new until the player has been shown it,
        /// and with the rating it left them. Whether that rating is settled now, only the server's next answer tells.
        /// </summary>
        internal DuelBook WithResult(DuelResult.Played result)
        {
            var results = new List<DuelResult> { result.Marked(isNew: true) };
            foreach (DuelResult past in Results)
            {
                if (results.Count < DuelRules.ResultsKept)
                {
                    results.Add(past);
                }
            }

            Option<ShownRating> rating = result.Rating.TryGet(out DuelRatingChange change)
                ? Option.Some(new ShownRating(change.After, !Rating.TryGet(out ShownRating before) || before.IsProvisional))
                : Rating;
            return new(PageSeen, rating, Waiting, ReadOnlyArray.CopyOf(results), Try);
        }

        /// <summary>This book once the player has been shown the results that <paramref name="wasShown"/> tells of.</summary>
        internal DuelBook WithShown(Func<DuelResult, bool> wasShown)
        {
            var results = new List<DuelResult>(Results.Count);
            foreach (DuelResult result in Results)
            {
                results.Add(result.IsNew && wasShown(result) ? result.Marked(isNew: false) : result);
            }

            return new(PageSeen, Rating, Waiting, ReadOnlyArray.CopyOf(results), Try);
        }

        /// <summary>
        /// Whether the player has yet to be shown a result the server gives: it marks one in the first answer that carries it.
        /// The answer to a record may be that first one and get lost, so a result in the duel of the own try is new as well.
        /// </summary>
        private bool IsNews(DuelResult result) =>
            result.IsNew
            || (ResultIn(result.Duel).TryGet(out DuelResult? kept) && kept.IsNew)
            || (Try.TryGet(out DuelTry? own) && own.Duel.Equals(result.Duel));
    }
}
