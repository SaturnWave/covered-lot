using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>An attempt a bot sent: its record, and the result the module's own code judges it at offline.</summary>
    public sealed record SentAttempt(string Record, DailyResult Result);

    /// <summary>
    /// A duel of the duel bots' run as the answers gave it so far: its board, the bot that opened it, and what each of its two
    /// bots did in it. Closed set, in the order a duel goes through it.
    /// </summary>
    public abstract record BookedDuel
    {
        private BookedDuel(DuelBoard board, RunBot first)
        {
            Board = board;
            First = first;
        }

        public DuelBoard Board { get; }

        public RunBot First { get; }

        /// <summary>The first bot has its attempt open. The duel is offered by the rating the bot showed when it opened it.</summary>
        public sealed record FirstPlaying(DuelBoard Board, RunBot First, int FirstRating) : BookedDuel(Board, First);

        /// <summary>The first bot's result waits for an opponent, since the moment the module gave.</summary>
        public sealed record Waiting(DuelBoard Board, RunBot First, int FirstRating, SentAttempt FirstSent, string Since) : BookedDuel(Board, First);

        /// <summary>The second bot took the result, and has its attempt open.</summary>
        public sealed record SecondPlaying(DuelBoard Board, RunBot First, SentAttempt FirstSent, RunBot Second) : BookedDuel(Board, First);

        /// <summary>Both attempts are in.</summary>
        public sealed record Ended(DuelBoard Board, RunBot First, SentAttempt FirstSent, RunBot Second, SentAttempt SecondSent) : BookedDuel(Board, First)
        {
            public bool IsOf(RunBot bot) => First == bot || Second == bot;

            /// <summary>The outcome for the first bot (Q192).</summary>
            public DuelOutcome FirstOutcome => DuelRules.Compare(new DuelPlay.Counted(FirstSent.Result), new DuelPlay.Counted(SecondSent.Result));
        }
    }

    /// <summary>
    /// What some StartDuel calls came to. Before them this many results waited; of the bots that called, this many took one,
    /// some of them another than the oldest that fits them, and some of them of a bot that took one of theirs in the same
    /// moment; this many opened a duel; and this many had three results waiting. Of the bots that took none, this many left a
    /// result waiting that fits them. That is no fault: StartDuel tries at most five results, which other calls of the same
    /// moment may take first, and it looks only at the hundred that wait longest.
    /// </summary>
    public sealed record StartCounts(int Waited, int Took, int TookNewer, int MetTwice, int Opened, int Full, int LeftFitting)
    {
        /// <summary>These calls and the next ones together, with the results that waited before these.</summary>
        public StartCounts Then(StartCounts next) =>
            new(Waited, Took + next.Took, TookNewer + next.TookNewer, MetTwice + next.MetTwice, Opened + next.Opened, Full + next.Full, LeftFitting + next.LeftFitting);

        public override string ToString() =>
            Shown(Waited) + " results waited; " + Shown(Took) + " bots took one (" + Shown(TookNewer) + " not the oldest that fits, " + Shown(MetTwice)
            + " pairs took each other's), " + Shown(Opened) + " opened a duel, " + Shown(Full) + " had three waiting; " + Shown(LeftFitting)
            + " took none though one that fits was left";

        private static string Shown(int count) => count.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// What the duel bots' run knows of its duels (docs/duel-server.md section 12): each duel as the bots' own answers gave it,
    /// so that every next answer is checked against all those before it. It calls nothing: each method takes the answers to
    /// calls made at once, whose order it does not know, notes what they changed, and gives what is wrong with them, in words
    /// that name bots and duels and never hold a board's text. The run's duels are minutes old, so no result's rating window
    /// has widened, no attempt's time is over, and any two bots that met must not meet again. A bot's rating is known as of its
    /// last GetDuels, so a bot asks for that before each StartDuel.
    /// </summary>
    public sealed class DuelBook
    {
        private readonly Dictionary<DuelId, BookedDuel> _duels = new();
        private readonly HashSet<string> _boards = new(StringComparer.Ordinal);
        private readonly Dictionary<RunBot, int> _ratings = new();
        private readonly Dictionary<RunBot, PlayerBadge> _badges = new();

        /// <summary>Each ended duel with each of its two bots whose GetDuels has not shown its end yet.</summary>
        private readonly HashSet<(DuelId Duel, RunBot Bot)> _unseen = new();

        private IEnumerable<BookedDuel.Waiting> Waiting => _duels.Values.OfType<BookedDuel.Waiting>();

        private IEnumerable<BookedDuel.SecondPlaying> Taken => _duels.Values.OfType<BookedDuel.SecondPlaying>();

        private IEnumerable<BookedDuel.Ended> Ended => _duels.Values.OfType<BookedDuel.Ended>();

        /// <summary>The rating the bot's last GetDuels showed; a new player's before the first.</summary>
        public int RatingOf(RunBot bot) => _ratings.TryGetValue(bot, out int rating) ? rating : DuelCalls.StartShown;

        /// <summary>The bot's duels that ended.</summary>
        public IReadOnlyList<BookedDuel.Ended> EndedOf(RunBot bot) => Ended.Where(duel => duel.IsOf(bot)).ToList();

        /// <summary>
        /// Notes the bots' StartDuel answers. Each must give the bot a waiting result that fits it (another bot's it has not
        /// met, on the first bot's board, within the rating window, given to no other bot), or, when fewer than three of its
        /// results wait, a new duel with a board no other duel has; a bot with three waiting is told so when it takes none.
        /// </summary>
        public (StartCounts Counts, IReadOnlyList<string> Faults) Start(IReadOnlyList<(RunBot Bot, DuelStartAnswer Answer)> answers)
        {
            List<BookedDuel.Waiting> waited = Waiting.ToList();
            List<string> faults = Faults(answers, one => one.Bot, one => NoteStart(one.Bot, one.Answer, waited.Count(duel => duel.First == one.Bot)));
            return (CountsOf(answers, waited), faults);
        }

        /// <summary>
        /// Notes SubmitDuel's answers to the attempts the bots sent. A first bot's result must wait, and a second's must end the
        /// duel, its answer with the first bot's play, name and replay; each play as the module's code judges it offline.
        /// </summary>
        public IReadOnlyList<string> Send(IReadOnlyList<(RunBot Bot, DuelId Duel, SentAttempt Sent, DuelRecordAnswer Answer)> answers) =>
            Faults(answers, one => one.Bot, one => NoteSent(one.Bot, one.Duel, one.Sent, one.Answer));

        /// <summary>
        /// Notes the bots' GetDuels answers, asked while no attempt is open. Each must show the bot's waiting results and its
        /// duels' results as both bots sent them, none missing and none more, those that ended since its last one as new to the
        /// bot that played first; and its rating moved from the last one shown by the change of each of those, in some order.
        /// </summary>
        public IReadOnlyList<string> Show(IReadOnlyList<(RunBot Bot, DuelsAnswer Answer)> answers)
        {
            List<string> faults = Faults(answers, one => one.Bot, one => FaultOfShown(one.Bot, one.Answer));
            foreach ((RunBot bot, DuelsAnswer answer) in answers)
            {
                _ratings[bot] = answer.Rating;
                _ = _unseen.RemoveWhere(end => end.Bot == bot);
            }

            return faults;
        }

        /// <summary>How the ended duels came out by the planners that played them, a line for each pair of planners that met.</summary>
        public IReadOnlyList<string> Outcomes() =>
            Ended.GroupBy(duel => duel.First.Planner == duel.Second.Planner ? BotBoard.NameOf(duel.First.Planner) + " against itself" : "Planner3 against Planner1")
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair =>
                {
                    int drawn = pair.Count(duel => duel.FirstOutcome == DuelOutcome.Drawn);
                    int won = pair.Count(duel => duel.FirstOutcome == (duel.First.Planner == PlannerBot.Planner3 ? DuelOutcome.Won : DuelOutcome.Lost));
                    bool isMixed = pair.First().First.Planner != pair.First().Second.Planner;
                    return pair.Key + ": " + Shown(pair.Count()) + " duels, " + Shown(drawn) + " drawn"
                        + (isMixed ? ", " + Shown(won) + " won and " + Shown(pair.Count() - drawn - won) + " lost by Planner3" : "");
                })
                .ToList();

        /// <summary>What is wrong with each answer that has something wrong, after the name of its bot.</summary>
        private static List<string> Faults<T>(IEnumerable<T> answers, Func<T, RunBot> botOf, Func<T, Option<string>> note)
        {
            var faults = new List<string>();
            foreach (T answer in answers)
            {
                if (note(answer).TryGet(out string? fault))
                {
                    faults.Add(botOf(answer) + " " + fault);
                }
            }

            return faults;
        }

        private Option<string> NoteStart(RunBot bot, DuelStartAnswer answer, int waiting) => answer switch
        {
            DuelStartAnswer.Playing { Attempt.Kind: not DuelKind.Rated } => Option.Some("is given a friend duel"),
            DuelStartAnswer.Playing { Attempt.Seat: DuelSeat.First } opened => NoteOpened(bot, opened.Attempt.Board, waiting),
            DuelStartAnswer.Playing taken => NoteTaken(bot, taken.Attempt.Board),
            DuelStartAnswer.Full => FaultUnless(waiting == DuelRules.MostWaiting, "is told that three of its results wait, and " + Shown(waiting) + " do"),
            DuelStartAnswer.NoBoard => Option.Some("is told that the pool has no board left (fill it with tools/duel-pool.sh)"),
            _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "Not an answer of StartDuel."),
        };

        private Option<string> NoteOpened(RunBot bot, DuelBoard board, int waiting)
        {
            if (waiting >= DuelRules.MostWaiting)
            {
                return Option.Some("opens a duel though three of its results wait");
            }

            if (!_duels.TryAdd(board.Duel, new BookedDuel.FirstPlaying(board, bot, RatingOf(bot))))
            {
                return Option.Some("opens " + NameOf(board.Duel) + ", which the run knows already");
            }

            return FaultUnless(_boards.Add(board.Text), "opens " + NameOf(board.Duel) + " with a board another duel has");
        }

        private Option<string> NoteTaken(RunBot bot, DuelBoard board)
        {
            if (!_duels.TryGetValue(board.Duel, out BookedDuel? known) || known is not BookedDuel.Waiting waiting)
            {
                return Option.Some("takes " + NameOf(board.Duel) + ", which " + (known is BookedDuel.SecondPlaying taken ? taken.Second + " took" : "does not wait in the run"));
            }

            _duels[board.Duel] = new BookedDuel.SecondPlaying(waiting.Board, waiting.First, waiting.FirstSent, bot);
            if (waiting.First == bot || HaveMet(waiting.First, bot))
            {
                return Option.Some("takes a result of " + waiting.First + (waiting.First == bot ? ", its own" : ", which it has met"));
            }

            if (!DuelCalls.SameBoard(board, waiting.Board))
            {
                return Option.Some("is served another board than " + waiting.First + " in " + NameOf(board.Duel));
            }

            // The exact ratings lie within half a point of the shown ones, so the asking one may be a point nearer than shown.
            int asking = RatingOf(bot) + Math.Sign(waiting.FirstRating - RatingOf(bot));
            return FaultUnless(InWindow(waiting.FirstRating, asking),
                "takes a result of " + waiting.First + ", offered at " + Shown(waiting.FirstRating) + ", outside the window of its rating " + Shown(RatingOf(bot)));
        }

        /// <summary>What the answers came to, once they are noted, against the results that waited before them.</summary>
        private StartCounts CountsOf(IReadOnlyList<(RunBot Bot, DuelStartAnswer Answer)> answers, IReadOnlyList<BookedDuel.Waiting> waited)
        {
            ILookup<DuelSeat, (RunBot Bot, DuelId Duel)> playing = answers
                .SelectMany(one => one.Answer is DuelStartAnswer.Playing given ? new[] { (one.Bot, given.Attempt) } : Array.Empty<(RunBot, DuelAttempt)>())
                .ToLookup(one => one.Item2.Seat, one => (one.Item1, one.Item2.Board.Duel));
            var took = playing[DuelSeat.Second].ToList();
            var takers = took.Select(one => one.Bot).ToHashSet();
            return new StartCounts(
                Waited: waited.Count,
                Took: took.Count,
                TookNewer: took.Count(one => waited.Any(older => Fits(older, one.Bot) && IsOlder(older, waited, than: one.Duel))),
                MetTwice: Taken.Count(one => Taken.Any(other => other.First == one.Second && other.Second == one.First)) / 2,
                Opened: playing[DuelSeat.First].Count(),
                Full: answers.Count(one => one.Answer is DuelStartAnswer.Full),
                LeftFitting: answers.Count(one => !takers.Contains(one.Bot) && Waiting.Any(left => Fits(left, one.Bot) && !IsTakenByFirstOf(left, one.Bot))));
        }

        /// <summary>Whether the bot may take the waiting result by all that the run's duels before these calls say.</summary>
        private bool Fits(BookedDuel.Waiting waiting, RunBot bot) =>
            waiting.First != bot && !HaveMet(waiting.First, bot) && InWindow(waiting.FirstRating, RatingOf(bot));

        /// <summary>Whether the first bot of the result now plays one of the bot's own, which keeps the bot from taking it.</summary>
        private bool IsTakenByFirstOf(BookedDuel.Waiting waiting, RunBot bot) => Taken.Any(duel => duel.First == bot && duel.Second == waiting.First);

        private static bool IsOlder(BookedDuel.Waiting waiting, IEnumerable<BookedDuel.Waiting> waited, DuelId than) =>
            waited.Any(taken => taken.Board.Duel.Equals(than) && string.CompareOrdinal(waiting.Since, taken.Since) < 0);

        private bool HaveMet(RunBot one, RunBot other) => Ended.Any(duel => duel.IsOf(one) && duel.IsOf(other));

        private static bool InWindow(int waiting, int asking) => DuelPairing.InWindow(new RatingValue(waiting), new RatingValue(asking), TimeSpan.Zero);

        private Option<string> NoteSent(RunBot bot, DuelId duel, SentAttempt sent, DuelRecordAnswer answer)
        {
            switch (_duels[duel], answer)
            {
                case (BookedDuel.FirstPlaying opened, DuelRecordAnswer.Waiting waiting):
                    _duels[duel] = new BookedDuel.Waiting(opened.Board, opened.First, opened.FirstRating, sent, waiting.Result.Since);
                    return FaultUnless(IsWaitingAs(waiting.Result, sent) && waiting.Result.Duel.Equals(duel),
                        "is not shown its result of " + NameOf(duel) + " waiting as " + DailyResults.Describe(sent.Result));
                case (BookedDuel.SecondPlaying taken, DuelRecordAnswer.Ended ended):
                    var over = new BookedDuel.Ended(taken.Board, taken.First, taken.FirstSent, taken.Second, sent);
                    _duels[duel] = over;
                    _unseen.UnionWith(new[] { (duel, over.First), (duel, over.Second) });
                    return FaultUnless(IsShownAs(ended.Result, over, bot) && ended.TheirReplay.TryGet(out string? replay) && replay == taken.FirstSent.Record,
                        "is not shown the end of " + NameOf(duel) + " as both bots played it, with the first bot's replay");
                default:
                    return Option.Some("sent its attempt at " + NameOf(duel) + ", " + StageOf(_duels[duel]) + ", and it was " + Described(answer));
            }
        }

        private Option<string> FaultOfShown(RunBot bot, DuelsAnswer answer)
        {
            if (answer.Open.HasValue)
            {
                return Option.Some("still has an attempt open");
            }

            Dictionary<DuelId, BookedDuel.Waiting> waiting = Waiting.Where(duel => duel.First == bot).ToDictionary(duel => duel.Board.Duel);
            if (!waiting.Keys.ToHashSet().SetEquals(answer.Waiting.Select(shown => shown.Duel)) || answer.Waiting.Count != waiting.Count)
            {
                return Option.Some("is shown " + Shown(answer.Waiting.Count) + " waiting results, which are not the " + Shown(waiting.Count) + " it has");
            }

            if (answer.Waiting.FirstOrDefault(shown => !IsWaitingAs(shown, waiting[shown.Duel].FirstSent)) is DuelWaiting wrong)
            {
                return Option.Some("is shown its result of " + NameOf(wrong.Duel) + " waiting as another than it sent");
            }

            Dictionary<DuelId, BookedDuel.Ended> ended = EndedOf(bot).ToDictionary(duel => duel.Board.Duel);
            if (!ended.Keys.ToHashSet().SetEquals(answer.Results.Select(shown => shown.Duel)) || answer.Results.Count != ended.Count)
            {
                return Option.Some("is shown " + Shown(answer.Results.Count) + " results, which are not those of the " + Shown(ended.Count) + " duels it finished");
            }

            if (answer.Results.FirstOrDefault(shown => !IsShownAs(shown, ended[shown.Duel], bot)) is DuelResult mistaken)
            {
                return Option.Some("is not shown " + NameOf(mistaken.Duel) + " as both bots played it");
            }

            List<DuelRatingChange> changes = answer.Results.Where(shown => _unseen.Contains((shown.Duel, bot))).Select(ChangeIn).ToList();
            return FaultUnless(Lead(RatingOf(bot), changes, answer.Rating),
                "is shown a rating of " + Shown(answer.Rating) + " after " + Shown(RatingOf(bot)) + ", which its new results' changes do not give: "
                + string.Join(", ", changes.Select(change => Shown(change.Before) + " to " + Shown(change.After))));
        }

        private static bool IsWaitingAs(DuelWaiting shown, SentAttempt sent) =>
            shown.Kind == DuelKind.Rated && DuelCalls.IsCountedAs(shown.Mine, sent.Result) && !shown.Code.HasValue;

        /// <summary>
        /// Whether the result is the bot's side of the duel: both plays, the opponent's badge, a rating change the way the
        /// outcome moves one, and new only to a first bot that no GetDuels has shown it.
        /// </summary>
        private bool IsShownAs(DuelResult shown, BookedDuel.Ended duel, RunBot bot)
        {
            bool isFirst = duel.First == bot;
            (SentAttempt mine, SentAttempt theirs, RunBot opponent) = isFirst
                ? (duel.FirstSent, duel.SecondSent, duel.Second)
                : (duel.SecondSent, duel.FirstSent, duel.First);
            return shown is DuelResult.Played played
                && played.Duel.Equals(duel.Board.Duel)
                && played.Kind == DuelKind.Rated
                && DuelCalls.IsCountedAs(played.Mine, mine.Result)
                && DuelCalls.IsCountedAs(played.Theirs, theirs.Result)
                && played.Opponent.TryGet(out PlayerBadge badge) && IsTheBadgeOf(opponent, badge)
                && played.Rating.TryGet(out DuelRatingChange change) && Moves(change, played.Outcome)
                && played.IsNew == (isFirst && _unseen.Contains((played.Duel, bot)));
        }

        /// <summary>
        /// Whether the badge is the bot's: the first an answer shows for a bot is taken as its badge, and every later one must be the
        /// same, as no bot chooses a sign.
        /// </summary>
        private bool IsTheBadgeOf(RunBot bot, PlayerBadge badge) => _badges.TryAdd(bot, badge) || _badges[bot] == badge;

        /// <summary>Whether the change goes the way the outcome moves a rating: up for a win and down for a loss; a draw may move it either way.</summary>
        private static bool Moves(DuelRatingChange change, DuelOutcome outcome) => outcome switch
        {
            DuelOutcome.Won => change.After > change.Before,
            DuelOutcome.Lost => change.After < change.Before,
            DuelOutcome.Drawn => true,
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Not an outcome of a duel."),
        };

        private static DuelRatingChange ChangeIn(DuelResult shown) =>
            shown is DuelResult.Played played && played.Rating.TryGet(out DuelRatingChange change)
                ? change
                : throw new InvalidOperationException("A rated duel's result that holds changes a rating.");

        /// <summary>
        /// Whether the changes, each once and in some order, lead from one shown rating to the other, each starting where the
        /// one before it ended: a change lost, made twice or made on an old rating leaves no such order. At most four of a bot's
        /// duels end between two of its GetDuels, the one it plays and its three waiting results, so every order is tried.
        /// </summary>
        private static bool Lead(int from, IReadOnlyList<DuelRatingChange> changes, int to) =>
            changes.Count == 0
                ? from == to
                : Enumerable.Range(0, changes.Count).Any(next =>
                    changes[next].Before == from && Lead(changes[next].After, changes.Where((_, index) => index != next).ToList(), to));

        private static Option<string> FaultUnless(bool holds, string fault) => holds ? Option.None<string>() : Option.Some(fault);

        private static string StageOf(BookedDuel duel) => duel switch
        {
            BookedDuel.FirstPlaying => "which it opened",
            BookedDuel.Waiting => "whose first result waits",
            BookedDuel.SecondPlaying => "whose first result it took",
            BookedDuel.Ended => "which is over",
            _ => throw new ArgumentOutOfRangeException(nameof(duel), duel, "Not a stage of a duel."),
        };

        private static string Described(DuelRecordAnswer answer) => answer switch
        {
            DuelRecordAnswer.Waiting => "answered as a first result, which waits",
            DuelRecordAnswer.Ended => "answered as the duel's end",
            DuelRecordAnswer.Refused refused => "refused as " + DuelAnswerJson.NameOf(refused.Reason),
            _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "Not an answer of SubmitDuel."),
        };

        private static string NameOf(DuelId duel) => "duel " + duel.Hex[..8] + "...";

        private static string Shown(int number) => number.ToString(CultureInfo.InvariantCulture);
    }
}
