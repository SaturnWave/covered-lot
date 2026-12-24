using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Leagues
{
    /// <summary>
    /// The player's league on the phone (Q184 to Q190), over their Daily Lots (<see cref="DailyDesk"/>): it asks the server
    /// for their tables, keeps them and the results they have not been shown (<see cref="LeagueBook"/>), and passes on what
    /// the player chose: to stay out, or the sign beside their name.
    /// <list type="bullet">
    /// <item><description>The server puts a player who asks for a table into a group, so it is asked nothing for a player who
    /// has not said they are in (<see cref="Join"/>).</description></item>
    /// <item><description>The table is asked for when its page is shown, and once the server has answered for a Daily Lot's
    /// record, whose points it then holds.</description></item>
    /// <item><description>One call is on its way at a time, in this order: leaving, a sign, a table; so the server has taken in
    /// what the player chose before it gives the next table. A call with no answer is not repeated until the player comes by
    /// again (<see cref="SendWaiting"/>, <see cref="PageShown"/>).</description></item>
    /// </list>
    /// </summary>
    public sealed class LeagueDesk
    {
        private readonly ILeagueBooks _books;
        private readonly ILeagueServer _server;
        private readonly DailyDesk _daily;

        private LeagueBook _book;

        /// <summary>How the asking for the week's table and for the month's stands.</summary>
        private TableAsk _weekAsk;

        private TableAsk _monthAsk;

        private bool _isCalling;

        /// <param name="books">Where the book is kept.</param>
        /// <param name="server">The game's module on Unity Cloud.</param>
        /// <param name="daily">The player's Daily Lots, whose first tries the league counts. The desk follows its records.</param>
        public LeagueDesk(ILeagueBooks books, ILeagueServer server, DailyDesk daily)
        {
            _books = books;
            _server = server;
            _daily = daily;
            _book = books.Read().TryGet(out LeagueBook? kept) ? kept : LeagueBook.Empty;
            daily.RecordsSent = RecordsSent;
        }

        /// <summary>How the asking for a table stands. Closed set.</summary>
        private enum TableAsk
        {
            /// <summary>It has not been asked for since the game started, or since the player came in.</summary>
            NotAsked,

            /// <summary>It is wanted: a call for it is on its way, or goes next.</summary>
            Wanted,

            /// <summary>The server has answered: with the table, or that the player has not started.</summary>
            Answered,

            NoAnswer,
        }

        /// <summary>What to do when an answer of the server changed what a page shows. Nothing by default.</summary>
        public Action Changed { get; set; } = () => { };

        public LeagueMembership Membership => _book.Membership;

        /// <summary>Whether to tell the player how the league works: a first try of theirs at a Daily Lot has ended, and they have not said whether they are in.</summary>
        public bool IsIntroDue => Membership == LeagueMembership.NotAsked && !_daily.Days.IsEmpty;

        /// <summary>The sign beside the player's name, as far as the phone knows; None when none stands there.</summary>
        public Option<PlayerSign> Sign => OwnRow.TryGet(out LeagueRow? own) ? own.Badge.Sign : Option.None<PlayerSign>();

        /// <summary>The player's own row in the newest table the server gave; None before the first.</summary>
        public Option<LeagueRow> OwnRow =>
            _book.Week.TryGet(out LeagueTable.Standings? week) ? Option.Some(new LeagueStanding.Ranked(week).You)
            : _book.Month.TryGet(out LeagueTable.Standings? month) ? Option.Some(new LeagueStanding.Ranked(month).You)
            : Option.None<LeagueRow>();

        /// <summary>How the player stands this week, in short; None when nothing of the league shows for them, as they stay out.</summary>
        public Option<LeagueInShort> InShort => Membership switch
        {
            LeagueMembership.NotAsked => Option.Some<LeagueInShort>(new LeagueInShort.NotTold()),
            LeagueMembership.In => Option.Some(PlaceThisWeek()),
            LeagueMembership.Leaving or LeagueMembership.Out => Option.None<LeagueInShort>(),
            _ => throw new InvalidOperationException("The desk has nothing in short for this membership."),
        };

        /// <summary>The present period of the kind as its page shows it.</summary>
        public LeaguePage PageOf(LeagueKind kind)
        {
            UtcDay today = _daily.Today;
            LeagueSpan span = LeagueSpan.Of(kind, today);
            return LeaguePage.Of(span, today, _daily.Days, StandingIn(span));
        }

        /// <summary>
        /// The player's result in the closed period of the kind that they have not been shown; None when there is none. It
        /// waits until it is shown (<see cref="ResultShown"/>).
        /// </summary>
        public Option<ClosedPeriod> ResultOf(LeagueKind kind)
        {
            foreach (LeagueResult result in _book.Results)
            {
                if (result.Kind == kind && LeagueSpan.Named(kind, result.Period).TryGet(out LeagueSpan span))
                {
                    LeagueSpan present = LeagueSpan.Of(kind, _daily.Today);
                    return Option.Some(new ClosedPeriod(result, span, LeaguePage.DaysOf(span, _daily.Today, _daily.Days), span.IsJustBefore(present)));
                }
            }

            return Option.None<ClosedPeriod>();
        }

        /// <summary>The player has been shown the result, which does not come again.</summary>
        public void ResultShown(ClosedPeriod shown) => Keep(_book.WithoutResult(shown.Result));

        /// <summary>The player says they are in, the first time or after staying out: the server is asked for their table, which puts them into a group.</summary>
        public void Join()
        {
            if (Membership != LeagueMembership.In)
            {
                Keep(_book.WithPlayerIn());
                Want(LeagueKind.Weekly);
                CallNext();
            }
        }

        /// <summary>
        /// The player says they stay out: nothing of the league shows any more, and the server takes them out of their groups.
        /// One who has never been in is in no group, so the server need not hear of it.
        /// </summary>
        public void StayOut()
        {
            switch (Membership)
            {
                case LeagueMembership.NotAsked:
                    Keep(LeagueBook.WithPlayerOut(LeagueMembership.Out));
                    break;
                case LeagueMembership.In:
                    Keep(LeagueBook.WithPlayerOut(LeagueMembership.Leaving));
                    _weekAsk = TableAsk.NotAsked;
                    _monthAsk = TableAsk.NotAsked;
                    CallNext();
                    break;
            }
        }

        /// <summary>
        /// The player comes to the present period's page of the kind, or tries again on it: its table is asked for, after a
        /// Daily Lot's record that waits, so that the table holds its points.
        /// </summary>
        public void PageShown(LeagueKind kind)
        {
            if (Membership == LeagueMembership.In)
            {
                Want(kind);
                _daily.SendWaiting();
                CallNext();
            }
        }

        /// <summary>Puts the sign beside the player's name, or none: the phone shows it at once, and the server hears of it when it can.</summary>
        public void ChooseSign(Option<PlayerSign> sign)
        {
            if (Membership == LeagueMembership.In && sign != Sign)
            {
                Keep(_book.WithSignToSend(new SignToSend(sign)));
                CallNext();
            }
        }

        /// <summary>Tells the server what it has not heard yet of the player's choices. Called whenever the player comes by.</summary>
        public void SendWaiting() => CallNext();

        /// <summary>
        /// The servers hold nothing of the player any more, at their own wish (Q115): the tables, the results and a sign not sent
        /// go, and the league begins anew for them.
        /// </summary>
        public void OnlineDataDeleted()
        {
            _weekAsk = TableAsk.NotAsked;
            _monthAsk = TableAsk.NotAsked;
            Keep(_book.WithNothingOnline());
        }

        private LeagueInShort PlaceThisWeek()
        {
            if (!_book.TableOf(LeagueSpan.Of(LeagueKind.Weekly, _daily.Today)).TryGet(out LeagueTable.Standings? table))
            {
                return new LeagueInShort.NoPlaceYet();
            }

            LeagueRow you = new LeagueStanding.Ranked(table).You;
            return new LeagueInShort.Placed(you.Place, table.Rows.Count, you.Points);
        }

        private LeagueStanding StandingIn(LeagueSpan span)
        {
            if (_book.TableOf(span).TryGet(out LeagueTable.Standings? table))
            {
                return new LeagueStanding.Ranked(table);
            }

            if (Membership != LeagueMembership.In || !HasPlayedIn(span))
            {
                return new LeagueStanding.NotStarted();
            }

            return AskFor(span.Kind) switch
            {
                TableAsk.NotAsked or TableAsk.Wanted => new LeagueStanding.Asked(),
                // The server has no counted try of the player's: one waits for it still, or it refused them all.
                TableAsk.Answered => _daily.IsWaiting ? new LeagueStanding.NoAnswer() : new LeagueStanding.NotStarted(),
                TableAsk.NoAnswer => new LeagueStanding.NoAnswer(),
                _ => throw new InvalidOperationException("The desk has no standing for this state of the asking."),
            };
        }

        /// <summary>Whether a first try of the player's has ended on a day of the period, as far as the phone knows.</summary>
        private bool HasPlayedIn(LeagueSpan span)
        {
            for (int index = 0; index < span.Days; index++)
            {
                if (_daily.Days.Of(span.DayAt(index)) != DailyMark.NotPlayed)
                {
                    return true;
                }
            }

            return false;
        }

        private TableAsk AskFor(LeagueKind kind) => kind == LeagueKind.Monthly ? _monthAsk : _weekAsk;

        private void Want(LeagueKind kind)
        {
            if (kind == LeagueKind.Monthly)
            {
                _monthAsk = TableAsk.Wanted;
            }
            else
            {
                _weekAsk = TableAsk.Wanted;
            }
        }

        /// <summary>The Daily Lot's records are sent: once the server has answered for each, the week's table has changed.</summary>
        private void RecordsSent()
        {
            if (Membership == LeagueMembership.In && !_daily.IsWaiting)
            {
                Want(LeagueKind.Weekly);
            }

            CallNext();
        }

        /// <summary>
        /// Makes the next call, when there is one to make and none is on its way, the Daily Lot's records included: leaving,
        /// then a sign, then the tables wanted.
        /// </summary>
        private void CallNext()
        {
            if (_isCalling || _daily.IsSending)
            {
                return;
            }

            if (Membership == LeagueMembership.Leaving)
            {
                _isCalling = true;
                _server.LeaveLeague(Left);
            }
            else if (_book.SignToSend.TryGet(out SignToSend? waiting))
            {
                _isCalling = true;
                _server.ChooseSign(waiting.Sign, isKept => SignSent(waiting, isKept));
            }
            else if (_weekAsk == TableAsk.Wanted || _monthAsk == TableAsk.Wanted)
            {
                bool withMonth = _monthAsk == TableAsk.Wanted;
                _isCalling = true;
                _server.GetLeague(withMonth, answer => Answered(withMonth, answer));
            }
        }

        private void Left(bool isDone)
        {
            _isCalling = false;
            if (!isDone)
            {
                Unanswered();
                return;
            }

            // A player who came back in meanwhile stays in: their table, asked for next, puts them into their group again.
            if (Membership == LeagueMembership.Leaving)
            {
                Keep(LeagueBook.WithPlayerOut(LeagueMembership.Out));
            }

            CallNext();
        }

        private void SignSent(SignToSend sent, bool isKept)
        {
            _isCalling = false;
            if (!isKept)
            {
                Unanswered();
                return;
            }

            // A sign chosen meanwhile goes next.
            if (_book.SignToSend.TryGet(out SignToSend? waiting) && ReferenceEquals(waiting, sent))
            {
                Keep(_book.WithSignSent());
            }

            CallNext();
        }

        private void Answered(bool withMonth, Option<LeagueAnswer> answer)
        {
            _isCalling = false;
            if (!answer.TryGet(out LeagueAnswer? given))
            {
                Unanswered();
                return;
            }

            // An answer for a player who has gone out meanwhile is theirs no more.
            if (Membership == LeagueMembership.In)
            {
                Keep(_book.With(given));
                _weekAsk = TableAsk.Answered;
                _monthAsk = withMonth ? TableAsk.Answered : _monthAsk;
            }

            CallNext();
            Changed();
        }

        /// <summary>A call had no answer: the tables wanted have none either, and what waits for the server waits until the player comes by.</summary>
        private void Unanswered()
        {
            _weekAsk = _weekAsk == TableAsk.Wanted ? TableAsk.NoAnswer : _weekAsk;
            _monthAsk = _monthAsk == TableAsk.Wanted ? TableAsk.NoAnswer : _monthAsk;
            Changed();
        }

        private void Keep(LeagueBook book)
        {
            _book = book;
            _books.Write(book);
        }
    }
}
