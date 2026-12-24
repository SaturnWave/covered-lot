using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Duels
{
    /// <summary>
    /// What the phone keeps of the player's duels: the rating, the results that wait and the past ones, as the server last gave
    /// them, their own try, whether they have been on the duels' page, which takes the NEW off home's ticket, and whether they
    /// have the ready-made lines switched on (Q232). The server marks a result new once, in the first answer that carries it;
    /// here one stays new until the player has been shown it, and so does a line of an opponent's, of which the server does not
    /// say whether it is new. Immutable; the desk turns it over (<see cref="DuelDesk"/>), and <see cref="DuelBookJson"/> writes
    /// it.
    /// </summary>
    public sealed class DuelBook
    {
        internal DuelBook(
            bool pageSeen,
            LinesSwitch lines,
            Option<ShownRating> rating,
            ReadOnlyArray<DuelWaiting> waiting,
            ReadOnlyArray<DuelResult> results,
            ReadOnlyArray<DuelId> newLines,
            Option<DuelTry> ownTry)
        {
            PageSeen = pageSeen;
            Lines = lines;
            Rating = rating;
            Waiting = waiting;
            Results = results;
            NewLines = newLines;
            Try = ownTry;
        }

        /// <summary>A player's before their first visit.</summary>
        public static DuelBook Empty { get; } = WithNoDuels(pageSeen: false, LinesSwitch.On);

        /// <summary>Whether the player has been on the duels' page.</summary>
        public bool PageSeen { get; }

        /// <summary>Whether the player is shown and offered the ready-made lines after a duel: on at first.</summary>
        public LinesSwitch Lines { get; }

        /// <summary>The player's rating; None until the server first gives it.</summary>
        public Option<ShownRating> Rating { get; }

        /// <summary>The player's results that wait for a rival, the oldest first: at most three (Q193).</summary>
        public ReadOnlyArray<DuelWaiting> Waiting { get; }

        /// <summary>The player's last duels that are over, the newest first: at most 100.</summary>
        public ReadOnlyArray<DuelResult> Results { get; }

        /// <summary>
        /// Those of them in which the opponent has said a line since the phone first had the result, and the player has not been
        /// shown it yet.
        /// </summary>
        public ReadOnlyArray<DuelId> NewLines { get; }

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

        internal DuelBook WithPageSeen() => new(pageSeen: true, Lines, Rating, Waiting, Results, NewLines, Try);

        internal DuelBook WithLines(LinesSwitch lines) => new(PageSeen, lines, Rating, Waiting, Results, NewLines, Try);

        internal DuelBook WithTry(DuelTry next) => new(PageSeen, Lines, Rating, Waiting, Results, NewLines, Option.Some(next));

        internal DuelBook WithoutTry() => new(PageSeen, Lines, Rating, Waiting, Results, NewLines, Option.None<DuelTry>());

        /// <summary>
        /// This book once the servers hold nothing of the player any more: a new player's, who knows the duels' page if this one
        /// did, and has the lines switched as this one has.
        /// </summary>
        internal DuelBook WithNothingOnline() => WithNoDuels(PageSeen, Lines);

        /// <summary>
        /// This book with the server's answer in place of what it held of the rating and the results. The own try stays as it is,
        /// and so does what the answer cannot know yet of what the player has said and whom they have blocked.
        /// </summary>
        internal DuelBook With(DuelsAnswer answer)
        {
            var results = new List<DuelResult>(answer.Results.Count);
            var newLines = new List<DuelId>();
            foreach (DuelResult given in answer.Results)
            {
                DuelResult result = AfterWhatWasKept(given).Marked(IsNews(given));
                results.Add(result);
                if (HasNewLine(result))
                {
                    newLines.Add(result.Duel);
                }
            }

            return new(
                PageSeen, Lines, Option.Some(new ShownRating(answer.Rating, answer.IsProvisional)), answer.Waiting, ReadOnlyArray.CopyOf(results),
                ReadOnlyArray.CopyOf(newLines), Try);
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

            return new(PageSeen, Lines, Rating, ReadOnlyArray.CopyOf(waiting), Results, NewLines, Try);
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
            var newLines = NewLines.Where(duel => results.Any(kept => kept.Duel.Equals(duel)));
            return new(PageSeen, Lines, rating, Waiting, ReadOnlyArray.CopyOf(results), ReadOnlyArray.CopyOf(newLines), Try);
        }

        /// <summary>
        /// This book once the player has seen the list of their results, which tells what came of each. What an opponent has said
        /// it does not tell, so a line stays new until the duel's own page has shown it.
        /// </summary>
        internal DuelBook WithEveryResultSeen() => WithResults(result => result.Marked(isNew: false), NewLines);

        /// <summary>This book once the player has been shown the duel's own page, with its result and, unless they have the lines switched off, the opponent's line.</summary>
        internal DuelBook WithShown(DuelId duel) =>
            WithResults(result => result.Duel.Equals(duel) ? result.Marked(isNew: false) : result, Lines == LinesSwitch.On ? NewLinesBut(duel) : NewLines);

        /// <summary>This book once the player has said the line to the opponent of the duel.</summary>
        internal DuelBook WithSaid(DuelId duel, DuelLine line) => WithResults(Talking(duel, talk => talk.Saying(line)), NewLines);

        /// <summary>This book once the player has blocked the opponent of the duel, whose line there they are shown no more.</summary>
        internal DuelBook WithBlocked(DuelId duel) => WithResults(Talking(duel, talk => talk.Blocking()), NewLinesBut(duel));

        private static DuelBook WithNoDuels(bool pageSeen, LinesSwitch lines) => new(
            pageSeen,
            lines,
            Option.None<ShownRating>(),
            ReadOnlyArray.Empty<DuelWaiting>(),
            ReadOnlyArray.Empty<DuelResult>(),
            ReadOnlyArray.Empty<DuelId>(),
            Option.None<DuelTry>());

        private DuelBook WithResults(Func<DuelResult, DuelResult> change, ReadOnlyArray<DuelId> newLines) =>
            new(PageSeen, Lines, Rating, Waiting, ReadOnlyArray.CopyOf(Results.Select(change)), newLines, Try);

        private ReadOnlyArray<DuelId> NewLinesBut(DuelId shown) => ReadOnlyArray.CopyOf(NewLines.Where(duel => !duel.Equals(shown)));

        /// <summary>The change of what the two have said in the duel, for a result with an opponent; every other result stays as it is.</summary>
        private static Func<DuelResult, DuelResult> Talking(DuelId duel, Func<DuelTalk, DuelTalk> change) => result =>
            result is DuelResult.Played played && played.Duel.Equals(duel) && played.Opponent.HasValue ? played.With(change(played.Talk)) : result;

        /// <summary>What the two have said, as this book has it; None for a duel that is not among its results, or that not both have played.</summary>
        private Option<DuelTalk> TalkIn(DuelId duel) =>
            ResultIn(duel).TryGet(out DuelResult? kept) && kept is DuelResult.Played played ? Option.Some(played.Talk) : Option.None<DuelTalk>();

        /// <summary>The server's result with what this book has of the talk before it. An opponent who has left the game takes all of it along.</summary>
        private DuelResult AfterWhatWasKept(DuelResult given) =>
            given is DuelResult.Played played && played.Opponent.HasValue && TalkIn(played.Duel).TryGet(out DuelTalk kept)
                ? played.With(played.Talk.After(kept))
                : given;

        /// <summary>
        /// Whether the opponent's line in the result is news to the player: this book had the result without it, or had it as new.
        /// One that comes with a result the phone did not have is shown with that result.
        /// </summary>
        private bool HasNewLine(DuelResult result) =>
            result is DuelResult.Played played && played.Talk.Heard.HasValue && TalkIn(played.Duel).TryGet(out DuelTalk kept)
            && (!kept.Heard.HasValue || NewLines.Contains(played.Duel));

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
