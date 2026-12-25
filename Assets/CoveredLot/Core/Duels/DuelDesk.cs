using System;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using SharedClient;

namespace CoveredLot.Core.Duels
{
    /// <summary>
    /// The player's duels on the phone (Q168, docs/duel-server.md): it asks the server for a duel to play, gives out the try
    /// at it, keeps the try and what the server says of the player's duels (<see cref="DuelBook"/>), and passes the try's
    /// record on to the server, which alone counts it.
    /// <list type="bullet">
    /// <item><description>A duel's answer opens the player's try there, which must be sent within a day (Q193). A try that was
    /// left goes on from the phone, with no server.</description></item>
    /// <item><description>One call of the desk's is on its way at a time, in this order: the record of a try that has ended,
    /// the duel the player asks for, the list of their duels. So the server has counted the last try before it gives the next,
    /// and no answer is older than what the phone knows.</description></item>
    /// <item><description>A record with no answer is sent again when the player comes by (<see cref="ComesBy"/>,
    /// <see cref="PageShown"/>), and before the next duel.</description></item>
    /// <item><description>What only reads, the rating board and a duel's two tries, is asked for beside these. The tries of one
    /// duel stay in memory while the game runs, so that a player who watches both asks once.</description></item>
    /// </list>
    /// </summary>
    public sealed class DuelDesk
    {
        /// <summary>
        /// How long the phone leaves the server alone, while results of the player's wait for a rival, before it looks again
        /// whether one was taken, when the player comes back to the game: ten minutes, in seconds.
        /// </summary>
        public const long LooksAgainAfterSeconds = 600;

        private const long SecondsInADay = 86_400;

        private readonly IDuelBooks _books;
        private readonly IDuelServer _server;
        private readonly Func<UtcInstant> _now;
        private readonly Func<UtcInstant, LocalMoment> _localOf;
        private readonly IPlayClock _clock;

        private DuelBook _book;

        /// <summary>The try in play; None when none is.</summary>
        private Option<DuelGame> _inPlay;

        /// <summary>Whether a call of the desk's is on its way: one goes at a time.</summary>
        private bool _isCalling;

        /// <summary>Whether the ended try's record is to be sent, or on its way.</summary>
        private bool _isSending;

        /// <summary>Whether the server refused the ended try's record, and the list of the player's duels is to tell what became of the duel.</summary>
        private bool _isFindingOut;

        /// <summary>The duel the player asks for, which goes to the server next or is on its way there; None when they ask for none.</summary>
        private Option<Wish> _wish;

        /// <summary>Whether the list of the player's duels is wanted, or on its way.</summary>
        private bool _isListWanted;

        /// <summary>When the server last gave the list; None before the first time since the game started.</summary>
        private Option<UtcInstant> _listedAt;

        /// <summary>The tries of the duel watched last, or ended last by the player's own; None before the first.</summary>
        private Option<DuelReplays> _replays;

        /// <param name="books">Where the book is kept.</param>
        /// <param name="server">The game's module on Unity Cloud.</param>
        /// <param name="now">The UTC time, as well as the phone knows it (<see cref="Daily.CorrectedClock"/>).</param>
        /// <param name="localOf">A moment by the time zone the phone is set to.</param>
        /// <param name="clock">The play clock the records take their times from.</param>
        public DuelDesk(IDuelBooks books, IDuelServer server, Func<UtcInstant> now, Func<UtcInstant, LocalMoment> localOf, IPlayClock clock)
        {
            _books = books;
            _server = server;
            _now = now;
            _localOf = localOf;
            _clock = clock;
            _book = books.Read().TryGet(out DuelBook? kept) ? kept : DuelBook.Empty;
        }

        /// <summary>What to do when an answer of the server changed what a page shows. Nothing by default.</summary>
        public Action Changed { get; set; } = () => { };

        /// <summary>Whether the player has come to know the duels: they have been on their page, or have a try.</summary>
        public bool IsKnown => _book.PageSeen || _book.Try.HasValue;

        /// <summary>The player's duels as their page shows them now.</summary>
        public DuelsPage Page => DuelsPage.Of(_book, _now(), Near);

        /// <summary>Whether the player is shown and offered the ready-made lines after a duel (Q232).</summary>
        public LinesSwitch Lines => _book.Lines;

        /// <summary>What has come of the duel, once the player's try in it has ended.</summary>
        public DuelStanding StandingOf(DuelId duel)
        {
            if (_book.Try.TryGet(out DuelTry? own) && own is DuelTry.Ended ended && ended.Duel.Equals(duel))
            {
                return _isSending || _isFindingOut
                    ? new DuelStanding.Sending(ended.Lot, ended.Result)
                    : new DuelStanding.Unsent(ended.Lot, ended.Result, ended.Lot.DueAsOf(_now(), Near));
            }

            return _book.ResultIn(duel).TryGet(out DuelResult? result) ? new DuelStanding.Over(result, IsKept(result), _book.Lines)
                : _book.WaitingIn(duel).TryGet(out DuelWaiting? waiting) ? new DuelStanding.Waiting(waiting)
                : new DuelStanding.Unknown();
        }

        /// <summary>The player comes to the duels' page: home's ticket is new no more, and the server is asked for the list, after a record that waits.</summary>
        public void PageShown()
        {
            if (!_book.PageSeen)
            {
                Keep(_book.WithPageSeen());
            }

            _isListWanted = true;
            SendAgain();
        }

        /// <summary>The player has seen the page's results and leaves it: none of them is new any more.</summary>
        public void PageLeft()
        {
            if (Page.NewResults > 0)
            {
                Keep(_book.WithEveryResultSeen());
            }
        }

        /// <summary>The player has been shown the duel's result on a page of its own, and with it the opponent's line.</summary>
        public void ResultShown(DuelId duel)
        {
            if (_book.ResultIn(duel).TryGet(out DuelResult? result) && (result.IsNew || Page.HasNewLine(duel)))
            {
                Keep(_book.WithShown(duel));
            }
        }

        /// <summary>Switches the ready-made lines after a duel on or off. What has been said stays kept either way.</summary>
        public void SwitchLines(LinesSwitch to)
        {
            if (to != _book.Lines)
            {
                Keep(_book.WithLines(to));
            }
        }

        /// <summary>
        /// The player comes by, as the game starts or comes back to the front: a record that waits is sent again, and while
        /// results of theirs wait for a rival, the server is asked now and then whether one was taken
        /// (<see cref="LooksAgainAfterSeconds"/>), which home's ticket then says.
        /// </summary>
        public void ComesBy()
        {
            if (!_book.Waiting.IsEmpty && IsTimeToLook)
            {
                _isListWanted = true;
            }

            SendAgain();
        }

        /// <summary>Asks for a rated duel to play, and says what came of it.</summary>
        public void AskForADuel(Action<DuelAsk> answered) => Ask(new Wish(replied => _server.StartDuel(answer => replied(Started(answer))), answered));

        /// <summary>Asks for a friend duel, which the player plays first, and says what came of it.</summary>
        public void AskForAFriendDuel(Action<DuelAsk> answered) => Ask(new Wish(replied => _server.CreateFriendDuel(answer => replied(Started(answer))), answered));

        /// <summary>Asks for the duel the friend's code leads to, and says what came of it.</summary>
        public void AskFor(FriendCode code, Action<DuelAsk> answered) => Ask(new Wish(replied => _server.JoinFriendDuel(code, answer => replied(Joined(answer))), answered));

        /// <summary>
        /// Plays the try the phone has open, from where it was left. None when it has none, or the try's day is over, when the
        /// server counts it as given up.
        /// </summary>
        public Option<DuelGame> Begin()
        {
            if (!_book.OpenAt(_now()).TryGet(out DuelTry.Open? open))
            {
                return Option.None<DuelGame>();
            }

            DuelGame? made = null;
            GameSession session = GameSession.Continued(
                open.Lot.Entry, PlayMode.Competitive, _clock, outcome => EndedAtATap(made, outcome), open.SoFar);
            made = new DuelGame(open.Lot, session);
            _inPlay = Option.Some(made);
            return _inPlay;
        }

        /// <summary>Keeps the try in play as it stands, for the game may be stopped at any moment now.</summary>
        public void KeepTheTry()
        {
            if (_inPlay.TryGet(out DuelGame? game) && game.Session.Outcome is Outcome.InPlay && !game.Session.Conceded)
            {
                game.MovesKept = game.Session.MovesMade;
                Keep(_book.WithTry(new DuelTry.Open(game.Lot, game.Session.Kept)));
            }
        }

        /// <summary>The same once a move was made since the try was last kept: so it goes on from there even after a crash (Q191).</summary>
        public void KeepTheMoves()
        {
            if (_inPlay.TryGet(out DuelGame? game) && game.Session.MovesMade != game.MovesKept)
            {
                KeepTheTry();
            }
        }

        /// <summary>The player leaves the try in play, which stays open to go on with.</summary>
        public void Leave()
        {
            KeepTheTry();
            _inPlay = Option.None<DuelGame>();
        }

        /// <summary>The player gives the try in play up: it has ended, not solved. Returns whether it was given up.</summary>
        public bool GiveUp()
        {
            if (!_inPlay.TryGet(out DuelGame? game) || !game.Session.Concede())
            {
                return false;
            }

            Ended(game, DailyEnd.Conceded);
            return true;
        }

        /// <summary>
        /// Asks that the player is never paired again with the opponent of the duel, and says whether the server answered. An
        /// opponent it does not know any more has left the game, so they are not paired again either.
        /// </summary>
        public void Block(DuelId duel, Action<bool> answered) => _server.BlockOpponent(duel, answer =>
        {
            if (answer.HasValue)
            {
                Keep(_book.WithBlocked(duel));
            }

            answered(answer.HasValue);
        });

        /// <summary>
        /// Says the line to the opponent of the duel, and says whether the server answered. The line that stands then is the first
        /// the player said there, which is another one when an answer before got lost. When there is nobody to say it to any
        /// more, the list of the duels tells why.
        /// </summary>
        public void Say(DuelId duel, DuelLine line, Action<bool> answered) => _server.SayLine(duel, line, answer =>
        {
            if (answer.TryGet(out DuelSayAnswer? given))
            {
                Heed(duel, given);
            }

            answered(answer.HasValue);
        });

        /// <summary>Asks for the rating board; None is no answer. The phone does not keep it.</summary>
        public void AskForTheBoard(Action<Option<RatingBoardAnswer>> answered) => _server.GetRatingBoard(answered);

        /// <summary>
        /// Asks for the tries of a duel that is over, to watch them; None is no answer. The server is not asked while the phone
        /// still has them, from the last time they were watched or from the player's own try, which ended the duel.
        /// </summary>
        public void AskForTheReplays(DuelId duel, Action<Option<DuelReplays>> answered)
        {
            if (_replays.TryGet(out DuelReplays? kept) && kept.Duel.Equals(duel))
            {
                answered(_replays);
            }
            else
            {
                _server.GetDuel(duel, answer => answered(Kept(duel, answer)));
            }
        }

        /// <summary>
        /// The servers hold nothing of the player any more, at their own wish (Q115): the rating, the results and their own try
        /// go, and the duels begin anew for them. No call of the desk's is on its way then, and a duel asked for is not.
        /// </summary>
        public void OnlineDataDeleted()
        {
            _inPlay = Option.None<DuelGame>();
            _isSending = false;
            _isFindingOut = false;
            _isListWanted = false;
            _wish = Option.None<Wish>();
            _listedAt = Option.None<UtcInstant>();
            _replays = Option.None<DuelReplays>();
            Keep(_book.WithNothingOnline());
        }

        private void Heed(DuelId duel, DuelSayAnswer answer)
        {
            switch (answer)
            {
                case DuelSayAnswer.Said said:
                    Keep(_book.WithSaid(duel, said.Line));
                    break;
                case DuelSayAnswer.Unknown:
                    _isListWanted = true;
                    SendAgain();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(answer), "The desk has no step for this kind of answer.");
            }
        }

        /// <summary>The tries the server gave, which stay in place of those of the duel before; None when it gave no answer.</summary>
        private Option<DuelReplays> Kept(DuelId duel, Option<DuelReplaysAnswer> answer)
        {
            if (!answer.TryGet(out DuelReplaysAnswer? given))
            {
                return Option.None<DuelReplays>();
            }

            _replays = Option.Some(DuelReplays.Of(duel, given));
            return _replays;
        }

        /// <summary>Whether the server still keeps the tries of the duel.</summary>
        private bool IsKept(DuelResult result) =>
            DuelAnswerJson.InstantOf(result.At).TryGet(out UtcInstant endedAt) && _now().UnixSeconds - endedAt.UnixSeconds < DuelRules.ReplayDays * SecondsInADay;

        /// <summary>The moment as the player tells it now.</summary>
        private NearMoment Near(UtcInstant moment) => new(_localOf(moment), now: _localOf(_now()));

        private bool IsTimeToLook =>
            !_listedAt.TryGet(out UtcInstant listed) || _now().UnixSeconds - listed.UnixSeconds >= LooksAgainAfterSeconds;

        /// <summary>The try in play was won or failed at a tap; a try the player has left is the desk's no more.</summary>
        private void EndedAtATap(DuelGame? game, Outcome outcome)
        {
            if (_inPlay.TryGet(out DuelGame? inPlay) && ReferenceEquals(inPlay, game))
            {
                Ended(inPlay, outcome is Outcome.Won ? DailyEnd.Won : DailyEnd.Failed);
            }
        }

        private void Ended(DuelGame game, DailyEnd end)
        {
            _inPlay = Option.None<DuelGame>();
            var result = new DailyResult(end, game.Session.Peak, game.Lot.Attempt.Board.Par);
            Keep(_book.WithTry(new DuelTry.Ended(game.Lot, game.Lot.RecordOf(game.Session.Kept.Actions), result)));
            SendAgain();
        }

        /// <summary>Sends the record of an ended try, when one waits, and makes the next call.</summary>
        public void SendAgain()
        {
            _isSending = !_isFindingOut && _book.Try.TryGet(out DuelTry? own) && own is DuelTry.Ended;
            CallNext();
        }

        private void Ask(Wish wish)
        {
            _wish = Option.Some(wish);
            SendAgain();
        }

        private void CallNext()
        {
            if (_isCalling)
            {
                return;
            }

            if (_isSending && _book.Try.TryGet(out DuelTry? own) && own is DuelTry.Ended ended)
            {
                _isCalling = true;
                _server.SubmitDuel(ended.Record, answer => Sent(ended, answer));
            }
            else if (!_isFindingOut && _wish.TryGet(out Wish? wish))
            {
                _isCalling = true;
                wish.Call(ask => Answered(wish, ask));
            }
            else if (_isFindingOut || _isListWanted)
            {
                _isCalling = true;
                _server.GetDuels(Listed);
            }
        }

        /// <summary>
        /// The server's answer to a record. With none, the record waits, and so does all that would come after it. Counted, the
        /// duel waits for a rival or is over. Refused, the list tells what became of the duel: the server had counted the try
        /// before, when its answer was lost, or the try came after its day, or the duel was called off.
        /// </summary>
        private void Sent(DuelTry.Ended mine, Option<DuelRecordAnswer> answer)
        {
            _isCalling = false;
            _isSending = false;
            if (!answer.TryGet(out DuelRecordAnswer? given))
            {
                NothingComes();
                return;
            }

            switch (given)
            {
                case DuelRecordAnswer.Waiting waiting:
                    Keep(_book.WithoutTry().WithWaiting(waiting.Result));
                    break;
                case DuelRecordAnswer.Ended ended:
                    _replays = Option.Some(DuelReplays.Of(mine, ended.TheirReplay));
                    Keep(_book.WithoutTry().WithResult(ended.Result));
                    break;
                case DuelRecordAnswer.Refused:
                    _isFindingOut = true;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(answer), "The desk has no step for this kind of answer.");
            }

            CallNext();
            Changed();
        }

        /// <summary>The wish's answer, which the player hears unless they have asked for another duel meanwhile.</summary>
        private void Answered(Wish wish, DuelAsk ask)
        {
            _isCalling = false;
            if (_wish.TryGet(out Wish? wished) && ReferenceEquals(wished, wish))
            {
                _wish = Option.None<Wish>();
            }

            CallNext();
            wish.Answered(ask);
        }

        private void Listed(Option<DuelsAnswer> answer)
        {
            _isCalling = false;
            if (!answer.TryGet(out DuelsAnswer? given))
            {
                NothingComes();
                return;
            }

            DuelBook answered = _isFindingOut ? _book.With(given).WithoutTry() : _book.With(given);
            _isFindingOut = false;
            _isListWanted = false;
            _listedAt = Option.Some(_now());
            Keep(WithTheirTry(answered, given.Open));
            CallNext();
            Changed();
        }

        /// <summary>A call had no answer: what was to come after it has none either, until the player comes by or asks again.</summary>
        private void NothingComes()
        {
            _isFindingOut = false;
            _isListWanted = false;
            Option<Wish> unheard = _wish;
            _wish = Option.None<Wish>();
            Changed();
            if (unheard.TryGet(out Wish? wish))
            {
                wish.Answered(new DuelAsk.NoAnswer());
            }
        }

        /// <summary>
        /// The book with the attempt that is open at the server as the own try. What the phone has of the same try knows more, and
        /// stays; so does a try in play, or one that has ended meanwhile, whose record tells the server. An open try the server
        /// has no more, as its day is over or the duel was called off, goes.
        /// </summary>
        private DuelBook WithTheirTry(DuelBook book, Option<DuelAttempt> open)
        {
            if (_inPlay.HasValue || (book.Try.TryGet(out DuelTry? own) && own is DuelTry.Ended))
            {
                return book;
            }

            return open.TryGet(out DuelAttempt? attempt) && DuelLot.Of(attempt).TryGet(out DuelLot? lot) ? WithOpen(book, lot) : book.WithoutTry();
        }

        /// <summary>The book with a try at the lot open: the phone's own from where it stands, or one not begun.</summary>
        private static DuelBook WithOpen(DuelBook book, DuelLot lot) =>
            book.Try.TryGet(out DuelTry? own) && own is DuelTry.Open && own.Duel.Equals(lot.Duel)
                ? book
                : book.WithTry(new DuelTry.Open(lot, KeptAttempt.NotBegun(lot.Entry.Level)));

        private DuelAsk Started(Option<DuelStartAnswer> answer)
        {
            if (!answer.TryGet(out DuelStartAnswer? given))
            {
                return new DuelAsk.NoAnswer();
            }

            return given switch
            {
                DuelStartAnswer.Playing playing => Opened(playing.Attempt),
                DuelStartAnswer.Full => new DuelAsk.Full(),
                DuelStartAnswer.NoBoard => new DuelAsk.NoLot(),
                _ => throw new ArgumentOutOfRangeException(nameof(answer), "The desk has no step for this kind of answer."),
            };
        }

        /// <summary>The answer to a friend's code. A try that is open at the server and not on the phone comes with the list.</summary>
        private DuelAsk Joined(Option<DuelJoinAnswer> answer)
        {
            if (!answer.TryGet(out DuelJoinAnswer? given))
            {
                return new DuelAsk.NoAnswer();
            }

            switch (given)
            {
                case DuelJoinAnswer.Playing playing:
                    return Opened(playing.Attempt);
                case DuelJoinAnswer.Refused refused:
                    _isListWanted = _isListWanted || refused.Reason == DuelJoinRefusal.AttemptOpen;
                    return new DuelAsk.CodeRefused(refused.Reason);
                default:
                    throw new ArgumentOutOfRangeException(nameof(answer), "The desk has no step for this kind of answer.");
            }
        }

        private DuelAsk Opened(DuelAttempt attempt)
        {
            if (!DuelLot.Of(attempt).TryGet(out DuelLot? lot))
            {
                return new DuelAsk.NoLot();
            }

            Keep(WithOpen(_book, lot));
            return new DuelAsk.Open();
        }

        private void Keep(DuelBook book)
        {
            _book = book;
            _books.Write(book);
        }

        /// <summary>A duel the player asks for: how the server is asked, and whom to tell.</summary>
        private sealed class Wish
        {
            public Wish(Action<Action<DuelAsk>> call, Action<DuelAsk> answered)
            {
                Call = call;
                Answered = answered;
            }

            public Action<Action<DuelAsk>> Call { get; }

            public Action<DuelAsk> Answered { get; }
        }
    }
}
