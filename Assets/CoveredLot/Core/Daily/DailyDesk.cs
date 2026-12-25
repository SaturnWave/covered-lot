using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// The player's Daily Lot on the phone (Q182): it fetches each day's lot from the server, gives out the tries at it,
    /// keeps what comes of them (<see cref="DailyBook"/>), and passes the first try's record on to the server, which alone
    /// counts it.
    /// <list type="bullet">
    /// <item><description>The server is asked for a lot only when the player wants to play it, since its answer opens the
    /// first try there. A try that was left goes on from the phone, with no server. For the figures of a day that has been
    /// counted, the desk only looks (<see cref="IDailyServer.LookAtDaily"/>).</description></item>
    /// <item><description>The first try counts, for the league and everyone's figures. Once it has ended, the lot can be
    /// tried as often as the player likes: a later try can still solve the day, and pays for the stars it adds
    /// (<see cref="DailyGold"/>).</description></item>
    /// <item><description>A record the server has not answered for is sent again whenever the player comes by
    /// (<see cref="SendWaiting"/>).</description></item>
    /// <item><description>Gold is earned when the phone sees the end itself, or hears from the server that the player solved
    /// the lot on another phone of theirs. The book is kept before the gold is paid, so a game stopped between the two may lose
    /// the gold, and never pays it twice.</description></item>
    /// </list>
    /// </summary>
    public sealed class DailyDesk
    {
        private readonly IDailyBooks _books;
        private readonly IDailyServer _server;
        private readonly Func<UtcInstant> _now;
        private readonly IPlayClock _clock;

        private DailyBook _book;

        /// <summary>The try in play; None when none is.</summary>
        private Option<DailyPlay> _inPlay;

        /// <summary>Whether a record is on its way to the server: one goes at a time.</summary>
        private bool _isSending;

        /// <param name="books">Where the book is kept.</param>
        /// <param name="server">The game's module on Unity Cloud.</param>
        /// <param name="now">The UTC time, as well as the phone knows it (<see cref="CorrectedClock"/>).</param>
        /// <param name="clock">The play clock the records take their times from.</param>
        public DailyDesk(IDailyBooks books, IDailyServer server, Func<UtcInstant> now, IPlayClock clock)
        {
            _books = books;
            _server = server;
            _now = now;
            _clock = clock;
            _book = books.Read().TryGet(out DailyBook? kept) ? kept : DailyBook.Empty;
        }

        /// <summary>What to do when an answer of the server changed what a page shows. Nothing by default.</summary>
        public Action Changed { get; set; } = () => { };

        /// <summary>What to do with gold the player has just earned. Nothing by default.</summary>
        public Action<Gold> Earned { get; set; } = _ => { };

        /// <summary>What to do when a day's lot is solved, on the first try or a later one, once its gold is earned: once a day. Nothing by default.</summary>
        public Action DaySolved { get; set; } = () => { };

        /// <summary>
        /// What to do when the sending of records has come to an end: the server has answered for each, or gave no answer to one,
        /// which waits on (<see cref="IsWaiting"/>). The league asks for its table then. Nothing by default.
        /// </summary>
        public Action RecordsSent { get; set; } = () => { };

        /// <summary>The day whose lot the player plays now: today, or the day of the newest lot served when the phone's clock is behind it.</summary>
        public UtcDay Today
        {
            get
            {
                UtcDay today = _now().Day;
                return _book.Newest.TryGet(out DailyTry? newest) && newest.Day > today ? newest.Day : today;
            }
        }

        /// <summary>Whether the player has come to know the Daily Lot: they have been on its page, or have played a day's lot.</summary>
        public bool IsKnown => _book.PageSeen || !_book.Days.IsEmpty;

        /// <summary>What each of the player's days has come to.</summary>
        public DailyDays Days => _book.Days;

        /// <summary>What their days have come to by today.</summary>
        public DailyCounts Counts => _book.Days.CountsOn(Today);

        /// <summary>Whether the page shows the player their streak (Q103).</summary>
        public StreakSwitch Streak => _book.Streak;

        /// <summary>Whether a record is on its way to the server.</summary>
        public bool IsSending => _isSending;

        /// <summary>Whether the server has not answered for a first try of the player's that has ended, on its way or not.</summary>
        public bool IsWaiting => NextToSend().HasValue;

        /// <summary>The day as its page shows it.</summary>
        public DailyPage PageOf(UtcDay day) => DailyPage.Of(day, StandingOn(day), _book);

        /// <summary>
        /// The player comes to the day's page: its ticket is new no more, a record that waits for the server is sent, and
        /// today's figures are asked for again when the server has given them before, as others have played since.
        /// </summary>
        public void PageShown(UtcDay day)
        {
            bool hasFigures = day == Today && TryOn(day).TryGet(out DailyTry? attempt) && attempt is DailyTry.Counted;
            if (!_book.PageSeen)
            {
                Keep(_book.WithPageSeen());
            }

            SendWaiting();
            if (hasFigures)
            {
                LookAt(day);
            }
        }

        /// <summary>Shows the player's streak on the page from now on, or hides it. Their days are counted either way.</summary>
        public void SwitchStreak(StreakSwitch to)
        {
            if (to != _book.Streak)
            {
                Keep(_book.WithStreak(to));
            }
        }

        /// <summary>
        /// Asks the server for today's lot, and says what came of it. An answer is kept even when the player has gone on to
        /// another screen meanwhile, as it has opened their first try.
        /// </summary>
        public void AskForToday(Action<DailyAsk> answered) => _server.GetDaily(answer => answered(TakeIn(answer)));

        /// <summary>
        /// Begins a try at the day's lot, when the phone has it: the first, from where it was left, or a later one once the
        /// first has ended. None while the phone has no lot of the day: the server is asked first
        /// (<see cref="AskForToday"/>).
        /// </summary>
        public Option<DailyPlay> Begin(UtcDay day)
        {
            if (!TryOn(day).TryGet(out DailyTry? attempt))
            {
                return Option.None<DailyPlay>();
            }

            DailyPlay play = attempt is DailyTry.Open open ? FirstTry(open) : LaterTry(attempt.Lot);
            _inPlay = Option.Some(play);
            return _inPlay;
        }

        /// <summary>Keeps the first try in play as it stands, for the game may be stopped at any moment now; a later one is not kept.</summary>
        public void KeepTheTry()
        {
            if (_inPlay.TryGet(out DailyPlay? play) && play.Counts && IsUnfinished(play.Session))
            {
                play.MovesKept = play.Session.MovesMade;
                Keep(_book.WithTry(new DailyTry.Open(play.Lot, play.Session.Kept)));
            }
        }

        /// <summary>The same once a move was made since the try was last kept: so it goes on from there even after a crash (Q182).</summary>
        public void KeepTheMoves()
        {
            if (_inPlay.TryGet(out DailyPlay? play) && play.Session.MovesMade != play.MovesKept)
            {
                KeepTheTry();
            }
        }

        /// <summary>The player leaves the try: the first stays open, to go on with, and a later one is over.</summary>
        public void Leave()
        {
            KeepTheTry();
            _inPlay = Option.None<DailyPlay>();
        }

        /// <summary>
        /// The player gives the first try up: it has ended, unsolved, and the server counts it so. A later try has nothing to
        /// give up, nor has one that has ended. Returns whether it was given up.
        /// </summary>
        public bool GiveUp()
        {
            if (!_inPlay.TryGet(out DailyPlay? play) || !play.Counts || !play.Session.Concede())
            {
                return false;
            }

            Ended(play, DailyEnd.Conceded);
            return true;
        }

        /// <summary>
        /// Sends the records the server has not answered for, the earlier day's first. Called whenever the player comes by:
        /// with no answer, a record waits for the next time.
        /// </summary>
        public void SendWaiting()
        {
            if (!_isSending && NextToSend().TryGet(out DailyTry.Ended? next))
            {
                _isSending = true;
                _server.SubmitDaily(next.Record, answer => Sent(next, answer));
            }
        }

        /// <summary>The days the player has played on all their phones together. What those have paid came with their gold (docs/play-games.md).</summary>
        internal void TakeIn(DailyDays days)
        {
            DailyDays joined = _book.Days.JoinedWith(days);
            if (!joined.Equals(_book.Days))
            {
                Keep(_book.WithDays(joined));
            }
        }

        /// <summary>
        /// The servers hold nothing of the player any more, at their own wish (Q115): no record is sent, and a first try still
        /// open is over. Their days, their streak and the results stay, which the phone counts itself.
        /// </summary>
        public void OnlineDataDeleted()
        {
            _inPlay = Option.None<DailyPlay>();
            Keep(_book.WithNothingOnline());
        }

        private DailyStanding StandingOn(UtcDay day)
        {
            if (!TryOn(day).TryGet(out DailyTry? attempt))
            {
                return new DailyStanding.NotPlayed();
            }

            return attempt switch
            {
                DailyTry.Open => new DailyStanding.Open(),
                DailyTry.Ended ended => Played(ended.Lot, ended.Result, new DailyFigures.Awaited()),
                DailyTry.Counted counted => Played(counted.Lot, counted.Result, new DailyFigures.Given(counted.Figures)),
                DailyTry.Refused refused => Played(refused.Lot, refused.Result, new DailyFigures.Refused()),
                DailyTry.Deleted deleted => Played(deleted.Lot, deleted.Result, new DailyFigures.Deleted()),
                _ => throw new ArgumentOutOfRangeException(nameof(day), "The desk has no standing for this kind of try."),
            };
        }

        private DailyStanding.Played Played(DailyLot lot, DailyResult result, DailyFigures figures) =>
            new(result, lot.Entry.Level.Bays, _book.BestLater, figures);

        /// <summary>The first try at the day's lot; None when the phone has no lot of the day.</summary>
        private Option<DailyTry> TryOn(UtcDay day) => _book.HoldsTheLotOf(day) ? _book.Newest : Option.None<DailyTry>();

        private DailyPlay FirstTry(DailyTry.Open open)
        {
            DailyPlay? made = null;
            GameSession session = GameSession.Continued(
                open.Lot.Entry, PlayMode.DailyProof, _clock, outcome => EndedAtATap(made, outcome), open.SoFar);
            made = new DailyPlay(open.Lot, session, counts: true);
            return made;
        }

        /// <summary>A later try is played in the first one's mode, so it helps the player no more than that did; its record goes nowhere.</summary>
        private DailyPlay LaterTry(DailyLot lot)
        {
            DailyPlay? made = null;
            var session = new GameSession(lot.Entry, PlayMode.DailyProof, _clock, outcome => EndedAtATap(made, outcome));
            made = new DailyPlay(lot, session, counts: false);
            return made;
        }

        /// <summary>The try in play was won or failed at a tap; a try the player has left is the desk's no more.</summary>
        private void EndedAtATap(DailyPlay? play, Outcome outcome)
        {
            if (_inPlay.TryGet(out DailyPlay? inPlay) && ReferenceEquals(inPlay, play))
            {
                Ended(inPlay, outcome is Outcome.Won ? DailyEnd.Won : DailyEnd.Failed);
            }
        }

        private void Ended(DailyPlay play, DailyEnd end)
        {
            _inPlay = Option.None<DailyPlay>();
            var result = new DailyResult(end, play.Session.Peak, play.Lot.Board.Par);
            if (KeepAndPay(BookWith(play, result), play.Lot.Day, result))
            {
                DaySolved();
            }

            SendWaiting();
        }

        /// <summary>The book with what came of a try: of the first its record too, which the server counts, and of a later one only a win.</summary>
        private DailyBook BookWith(DailyPlay play, DailyResult result)
        {
            UtcDay day = play.Lot.Day;
            if (play.Counts)
            {
                ActionRecord<Exit> record = play.Lot.RecordOf(play.Session.Kept.Actions);
                return _book.WithTry(new DailyTry.Ended(play.Lot, record, result)).WithDays(_book.Days.With(day, DailyMarks.Of(result)));
            }

            return result.End == DailyEnd.Won
                ? _book.WithLater(day, result).WithDays(_book.Days.With(day, DailyMark.SolvedLater))
                : _book;
        }

        /// <summary>
        /// Keeps the book, which the result has moved on, and pays what that adds: each star of a result that solves the day, each
        /// star more of a later one, and the reward of the total of days solved that it brings the player to. Returns whether the
        /// result has solved the day.
        /// </summary>
        private bool KeepAndPay(DailyBook book, UtcDay day, DailyResult result)
        {
            if (ReferenceEquals(book, _book))
            {
                return false;
            }

            int paidBefore = PaidFor(day);
            int solvedBefore = Counts.Solved;
            Keep(book);

            // A day that was not solved has paid nothing, so that no star can pay twice, whichever lot the phone has by now.
            bool solvesTheDay = Counts.Solved > solvedBefore;
            int gold = solvesTheDay ? DailyGold.Of(result).Value : PaidFor(day) - paidBefore;
            gold += solvesTheDay && DailyReward.At(Counts.Solved).TryGet(out DailyReward? reward) ? reward.Gold.Value : 0;
            if (gold > 0)
            {
                Earned(new Gold(gold));
            }

            return solvesTheDay;
        }

        /// <summary>
        /// What the day's lot has paid, as far as the phone knows: for the stars of its best try here, or for its mark where that
        /// says more. Once the phone has a newer lot, the mark alone tells, and no star more pays.
        /// </summary>
        private int PaidFor(UtcDay day)
        {
            int byTheTry = StandingOn(day) is DailyStanding.Played played ? DailyGold.Of(played.Best).Value : 0;
            return Math.Max(byTheTry, DailyGold.AtLeast(_book.Days.Of(day)).Value);
        }

        /// <summary>Whether the session can be gone on with: its level is neither over nor given up.</summary>
        private static bool IsUnfinished(GameSession session) => session.Outcome is Outcome.InPlay && !session.Conceded;

        /// <summary>The server's answer to what today's lot is, kept in the book.</summary>
        private DailyAsk TakeIn(Option<DailyAnswer> answer)
        {
            if (!answer.TryGet(out DailyAnswer? given))
            {
                return new DailyAsk.NoAnswer();
            }

            return given switch
            {
                DailyAnswer.Open open => DailyLot.Of(open.Board).TryGet(out DailyLot? lot) ? Opened(lot) : new DailyAsk.NoLot(),
                DailyAnswer.Counted counted => DailyLot.Of(counted.Board).TryGet(out DailyLot? lot) ? CountedAs(lot, counted) : new DailyAsk.NoLot(),
                DailyAnswer.NoBoard => new DailyAsk.NoLot(),
                _ => throw new ArgumentOutOfRangeException(nameof(answer), "The desk has no step for this kind of answer."),
            };
        }

        /// <summary>The lot is open at the server. The phone's own try at it, open or ended, knows more than the server, and stays.</summary>
        private DailyAsk Opened(DailyLot lot)
        {
            if (TryOn(lot.Day).TryGet(out DailyTry? theirs) && !(theirs is DailyTry.Open))
            {
                return new DailyAsk.Played(lot.Day);
            }

            if (theirs is null)
            {
                Keep(_book.WithTry(new DailyTry.Open(lot, KeptAttempt.NotBegun(lot.Entry.Level))));
            }

            return new DailyAsk.Open(lot.Day);
        }

        /// <summary>
        /// The server has counted the player's first try at the lot, which may have been on another phone of theirs: the gold of a
        /// day that this one did not know to be solved is theirs here too. Insight's charge stays that phone's.
        /// </summary>
        private DailyAsk CountedAs(DailyLot lot, DailyAnswer.Counted counted)
        {
            DailyBook book = _book
                .WithTry(new DailyTry.Counted(lot, counted.Result, counted.Figures))
                .WithDays(_book.Days.With(lot.Day, DailyMarks.Of(counted.Result)));
            _ = KeepAndPay(book, lot.Day, counted.Result);
            return new DailyAsk.Played(lot.Day);
        }

        /// <summary>
        /// Asks how the day stands for what the server has counted: the figures, and the result it took. An answer without the
        /// day's lot, when the day has just turned over, says nothing about it.
        /// </summary>
        private void LookAt(UtcDay day) => _server.LookAtDaily(answer =>
        {
            if (answer.TryGet(out DailyAnswer? given) && given is DailyAnswer.Counted counted && DailyLevel.DayOf(counted.Board.Day) == Option.Some(day))
            {
                _ = TakeIn(answer);
                Changed();
            }
        });

        private Option<DailyTry.Ended> NextToSend() =>
            _book.Unsent.HasValue ? _book.Unsent
            : _book.Newest.TryGet(out DailyTry? newest) && newest is DailyTry.Ended ended ? Option.Some(ended)
            : Option.None<DailyTry.Ended>();

        /// <summary>
        /// The server's answer to a record. With none, the record waits. Counted or refused, it is not sent again, and the
        /// next one goes; for a record the server had counted before, when its answer was lost, the desk looks at today's
        /// figures. Once none is left to send, or no answer came, the sending is over.
        /// </summary>
        private void Sent(DailyTry.Ended sent, Option<DailyRecordAnswer> answer)
        {
            _isSending = false;
            switch (answer.TryGet(out DailyRecordAnswer? given) ? given : null)
            {
                case null:
                    RecordsSent();
                    return;
                case DailyRecordAnswer.Counted counted:
                    Settle(sent, new DailyTry.Counted(sent.Lot, counted.Result, counted.Figures));
                    break;
                case DailyRecordAnswer.Refused { Reason: DailyRefusal.AlreadyCounted } when sent.Day == Today:
                    LookAt(sent.Day);
                    RecordsSent();
                    return;
                case DailyRecordAnswer.Refused:
                    Settle(sent, new DailyTry.Refused(sent.Lot, sent.Result));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(answer), "The desk has no step for this kind of answer.");
            }

            if (IsWaiting)
            {
                SendWaiting();
            }
            else
            {
                RecordsSent();
            }
        }

        /// <summary>The try the server has answered for takes its settled form in the book: an earlier day's leaves it.</summary>
        private void Settle(DailyTry.Ended sent, DailyTry settled)
        {
            if (_book.Unsent.TryGet(out DailyTry.Ended? unsent) && ReferenceEquals(unsent, sent))
            {
                Keep(_book.WithNothingUnsent());
            }
            else if (_book.Newest.TryGet(out DailyTry? newest) && ReferenceEquals(newest, sent))
            {
                Keep(_book.WithTry(settled));
                Changed();
            }
        }

        private void Keep(DailyBook book)
        {
            _book = book;
            _books.Write(book);
        }
    }
}
