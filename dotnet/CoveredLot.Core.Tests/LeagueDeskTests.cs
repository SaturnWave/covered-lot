using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's league on the phone (Q184 to Q190), against the module's own code in memory. The server is asked for no
    /// table before the player has said they are in, nor while they stay out; it is asked when a page is shown and once it
    /// has counted a Daily Lot. A table shows until its period is over, a closed period's result waits until it is shown,
    /// and what the player chooses, to stay out or a sign, holds on the phone at once and reaches the server when it can.
    /// </summary>
    public sealed class LeagueDeskTests
    {
        private const string Monday = "2026-12-14";
        private const string Thursday = "2026-12-17";
        private const string NextMonday = "2026-12-21";
        private const string NextTuesday = "2026-12-22";
        private const string TuesdayAfter = "2026-12-29";
        private const string Rival = "rival-of-the-test";

        private static readonly DailyResult AtPar = new(DailyEnd.Won, new Peak(new CapacityCount(4)), new PeakPar(new CapacityCount(4)));

        private readonly ModuleDailyServer _dailyServer = new(NoonOf(Thursday));
        private readonly ModuleLeagueServer _server;
        private readonly MemoryDailyBooks _dailyBooks = new();
        private readonly MemoryLeagueBooks _books = new();

        private DailyDesk _daily;
        private LeagueDesk _desk;
        private int _changes;

        public LeagueDeskTests()
        {
            _server = new ModuleLeagueServer(_dailyServer);
            for (UtcDay day = Day("2026-11-30"); day < Day("2027-01-06"); day = new UtcDay(day.Number + 1))
            {
                _dailyServer.Pool(DailyLevel.KeyOf(day), PoolBoards.Board(1));
            }

            (_daily, _desk) = StartTheGame();
        }

        private List<string> Calls => _dailyServer.Calls;

        [Fact]
        public void The_player_is_told_of_the_league_once_a_first_try_has_ended_and_the_server_is_asked_nothing_before_they_say_they_are_in()
        {
            bool dueBefore = _desk.IsIntroDue;
            _desk.PageShown(LeagueKind.Weekly);
            Win();
            bool dueAfter = _desk.IsIntroDue;
            _desk.PageShown(LeagueKind.Weekly);
            _desk.SendWaiting();

            Assert.False(dueBefore);
            Assert.True(dueAfter);
            Assert.Equal(LeagueMembership.NotAsked, _desk.Membership);
            Assert.Equal(new[] { "GetDaily", "SubmitDaily" }, Calls);
            Assert.IsType<LeagueStanding.NotStarted>(StandingIn(LeagueKind.Weekly));
        }

        [Fact]
        public void A_player_who_is_in_has_their_table_which_shows_again_when_the_game_starts_without_a_connection()
        {
            _server.Joins(Rival, Thursday, AtPar);
            Win();
            Calls.Clear();

            _desk.Join();
            _dailyServer.IsOffline = true;
            StartTheGameAgain();

            Assert.Equal(new[] { "GetLeague" }, Calls);
            Assert.False(_desk.IsIntroDue);
            LeagueStanding.Ranked ranked = Ranked(LeagueKind.Weekly);
            Assert.Equal(new[] { 1, 1 }, ranked.Table.Rows.Select(row => row.Place.Value));
            Assert.Equal((3, true), (ranked.You.Points.Value, ranked.You.IsYou));
        }

        [Fact]
        public void A_player_who_said_they_are_in_before_their_first_try_starts_the_week_with_it()
        {
            _desk.Join();
            LeagueStanding before = StandingIn(LeagueKind.Weekly);

            Win();

            Assert.IsType<LeagueStanding.NotStarted>(before);
            Assert.Equal(new[] { "GetLeague", "GetDaily", "SubmitDaily", "GetLeague" }, Calls);
            Assert.Equal(3, Ranked(LeagueKind.Weekly).You.Points.Value);
        }

        [Fact]
        public void A_page_shows_the_period_s_days_with_what_each_came_to_and_which_is_today()
        {
            GoTo(Monday);
            Win();
            GoTo("2026-12-16");
            Lose();
            GoTo(Thursday);

            LeaguePage week = _desk.PageOf(LeagueKind.Weekly);
            LeaguePage month = _desk.PageOf(LeagueKind.Monthly);

            Assert.Equal((Monday, 7, 4), (week.Span.Key, week.Days.Count, week.Span.NumberOf(week.Today)));
            Assert.Equal(
                new[] { DailyMark.SolvedForThreePoints, DailyMark.NotPlayed, DailyMark.NotSolved, DailyMark.NotPlayed, DailyMark.NotPlayed, DailyMark.NotPlayed, DailyMark.NotPlayed },
                week.Days.Select(day => day.Mark));
            Assert.Equal(
                new[] { RowDayPlace.Past, RowDayPlace.Past, RowDayPlace.Past, RowDayPlace.Today, RowDayPlace.ToCome, RowDayPlace.ToCome, RowDayPlace.ToCome },
                week.Days.Select(day => day.Place));
            Assert.Equal(("2026-12", 31, 17), (month.Span.Key, month.Days.Count, month.Span.NumberOf(month.Today)));
            Assert.Equal(DailyMark.NotSolved, month.Days[15].Mark);
        }

        [Fact]
        public void The_month_s_table_is_asked_for_only_by_its_own_page()
        {
            Win();
            _desk.Join();
            Calls.Clear();

            _desk.PageShown(LeagueKind.Weekly);
            LeagueStanding monthBefore = StandingIn(LeagueKind.Monthly);
            _desk.PageShown(LeagueKind.Monthly);

            Assert.Equal(new[] { "GetLeague", "GetLeague with the month" }, Calls);
            Assert.IsType<LeagueStanding.Asked>(monthBefore);
            Assert.Equal("2026-12", Ranked(LeagueKind.Monthly).Table.Period);
            Assert.Equal(Monday, Ranked(LeagueKind.Weekly).Table.Period);
        }

        [Fact]
        public void A_page_without_an_answer_says_so_until_the_player_comes_by_with_a_connection()
        {
            _dailyServer.IsOffline = false;
            Win();
            _dailyServer.HoldsAnswers = true;
            _desk.Join();
            LeagueStanding onItsWay = StandingIn(LeagueKind.Weekly);
            _dailyServer.LetOneAnswerCome();
            LeagueStanding answered = StandingIn(LeagueKind.Weekly);
            Forget();
            _dailyServer.IsOffline = true;
            _desk.Join();
            _dailyServer.LetOneAnswerCome();
            LeagueStanding unanswered = StandingIn(LeagueKind.Weekly);
            int callsWithout = Calls.Count;
            _dailyServer.IsOffline = false;
            _dailyServer.HoldsAnswers = false;

            _desk.PageShown(LeagueKind.Weekly);

            Assert.IsType<LeagueStanding.Asked>(onItsWay);
            Assert.IsType<LeagueStanding.Ranked>(answered);
            Assert.IsType<LeagueStanding.NoAnswer>(unanswered);
            Assert.Equal(callsWithout + 1, Calls.Count);
            Assert.IsType<LeagueStanding.Ranked>(StandingIn(LeagueKind.Weekly));
        }

        [Fact]
        public void A_try_the_server_has_not_heard_of_is_sent_before_the_table_is_asked_for()
        {
            _desk.Join();
            _ = AskForToday();
            _dailyServer.IsOffline = true;
            LotPlays.WinAtPar(Begun().Session);
            LeagueStanding waiting = StandingIn(LeagueKind.Weekly);
            _dailyServer.IsOffline = false;
            Calls.Clear();

            _desk.PageShown(LeagueKind.Weekly);

            Assert.IsType<LeagueStanding.NoAnswer>(waiting);
            Assert.Equal(new[] { "SubmitDaily", "GetLeague" }, Calls);
            Assert.Equal(3, Ranked(LeagueKind.Weekly).You.Points.Value);
        }

        [Fact]
        public void A_try_the_server_refused_starts_no_week()
        {
            _desk.Join();
            _ = AskForToday();
            _dailyServer.IsOffline = true;
            LotPlays.WinAtPar(Begun().Session);
            _dailyServer.IsOffline = false;
            GoTo("2026-12-19");

            _desk.PageShown(LeagueKind.Weekly);

            Assert.False(_daily.IsWaiting);
            Assert.Equal(DailyMark.SolvedForThreePoints, _desk.PageOf(LeagueKind.Weekly).Days[3].Mark);
            Assert.IsType<LeagueStanding.NotStarted>(StandingIn(LeagueKind.Weekly));
        }

        [Fact]
        public void A_player_who_stays_out_at_once_is_in_no_group_and_the_server_hears_nothing()
        {
            Win();
            Calls.Clear();

            _desk.StayOut();
            _desk.PageShown(LeagueKind.Weekly);
            StartTheGameAgain();

            Assert.Equal(LeagueMembership.Out, _desk.Membership);
            Assert.False(_desk.IsIntroDue);
            Assert.Empty(Calls);
        }

        [Fact]
        public void A_player_who_goes_out_is_taken_out_of_their_group_once_the_server_hears_of_it()
        {
            Win();
            _desk.Join();
            int membersBefore = GroupSize();
            _dailyServer.IsOffline = true;

            _desk.StayOut();
            LeagueMembership unheard = _desk.Membership;
            LeagueStanding shown = StandingIn(LeagueKind.Weekly);
            StartTheGameAgain();
            _dailyServer.IsOffline = false;
            _desk.SendWaiting();

            Assert.Equal((1, 0), (membersBefore, GroupSize()));
            Assert.Equal((LeagueMembership.Leaving, LeagueMembership.Out), (unheard, _desk.Membership));
            Assert.IsType<LeagueStanding.NotStarted>(shown);
            Assert.False(_desk.OwnRow.HasValue);
        }

        [Fact]
        public void A_player_who_comes_back_while_they_are_taken_out_is_in_their_group_again()
        {
            Win();
            _desk.Join();
            _dailyServer.HoldsAnswers = true;
            _desk.StayOut();
            _desk.Join();
            LeagueMembership meanwhile = _desk.Membership;
            string[] calls = Calls.ToArray();
            _dailyServer.LetOneAnswerCome();
            _dailyServer.LetOneAnswerCome();

            Assert.Equal((LeagueMembership.In, LeagueMembership.In), (meanwhile, _desk.Membership));
            Assert.Equal("LeaveLeague", calls[^1]);
            Assert.Equal("GetLeague", Calls[^1]);
            Assert.Equal(1, GroupSize());
            Assert.IsType<LeagueStanding.Ranked>(StandingIn(LeagueKind.Weekly));
        }

        [Fact]
        public void An_answer_for_a_player_who_has_gone_out_meanwhile_is_not_kept()
        {
            Win();
            _dailyServer.HoldsAnswers = true;
            _desk.Join();
            _desk.StayOut();
            _dailyServer.LetOneAnswerCome();
            _dailyServer.LetOneAnswerCome();

            Assert.Equal(new[] { "GetLeague", "LeaveLeague" }, Calls.Skip(2));
            Assert.Equal(LeagueMembership.Out, _desk.Membership);
            Assert.False(_desk.OwnRow.HasValue);
            Assert.Equal(0, GroupSize());
        }

        [Fact]
        public void A_sign_stands_beside_the_name_at_once_and_reaches_the_server_when_it_can()
        {
            Win();
            _desk.Join();
            _dailyServer.IsOffline = true;

            _desk.ChooseSign(Option.Some(PlayerSign.Snail));
            Option<PlayerSign> atOnce = Ranked(LeagueKind.Weekly).You.Badge.Sign;
            StartTheGameAgain();
            Option<PlayerSign> afterAStart = _desk.Sign;
            _dailyServer.IsOffline = false;
            Calls.Clear();
            _desk.SendWaiting();
            _desk.SendWaiting();
            _desk.PageShown(LeagueKind.Weekly);

            Assert.Equal((Option.Some(PlayerSign.Snail), Option.Some(PlayerSign.Snail)), (atOnce, afterAStart));
            Assert.Equal(new[] { "ChooseSign snail", "GetLeague" }, Calls);
            Assert.Equal(Option.Some(PlayerSign.Snail), _desk.Sign);
        }

        [Fact]
        public void A_sign_chosen_while_another_is_on_its_way_goes_after_it_and_a_table_that_comes_between_shows_it()
        {
            Win();
            _desk.Join();
            Calls.Clear();
            _dailyServer.HoldsAnswers = true;

            _desk.PageShown(LeagueKind.Weekly);
            _desk.ChooseSign(Option.Some(PlayerSign.Cup));
            _dailyServer.LetOneAnswerCome();
            Option<PlayerSign> afterTheTable = _desk.Sign;
            _desk.ChooseSign(Option.None<PlayerSign>());
            _dailyServer.LetOneAnswerCome();
            _dailyServer.LetOneAnswerCome();
            _dailyServer.HoldsAnswers = false;
            _desk.PageShown(LeagueKind.Weekly);

            Assert.Equal(new[] { "GetLeague", "ChooseSign cup", "ChooseSign none", "GetLeague" }, Calls);
            Assert.Equal(Option.Some(PlayerSign.Cup), afterTheTable);
            Assert.Equal(Option.None<PlayerSign>(), _desk.Sign);
        }

        [Fact]
        public void The_sign_that_stands_there_already_is_not_sent()
        {
            Win();
            _desk.Join();
            Calls.Clear();

            _desk.ChooseSign(Option.None<PlayerSign>());

            Assert.Empty(Calls);
        }

        [Fact]
        public void A_closed_week_s_result_waits_until_it_is_shown_and_comes_once()
        {
            _server.Joins(Rival, Thursday, AtPar);
            Lose();
            _desk.Join();
            GoTo(NextTuesday);
            Win();
            StartTheGameAgain();

            ClosedPeriod closed = Closed(LeagueKind.Weekly);
            Option<ClosedPeriod> month = _desk.ResultOf(LeagueKind.Monthly);
            _desk.ResultShown(closed);
            StartTheGameAgain();

            Assert.Equal((Monday, 2, 2, 0, LeagueBand.Second), (closed.Span.Key, closed.Result.Place.Value, closed.Result.Size, closed.Result.Points.Value, closed.Result.Band));
            Assert.Equal((7, DailyMark.NotSolved), (closed.Days.Count, closed.Days[3].Mark));
            Assert.All(closed.Days, day => Assert.Equal(RowDayPlace.Past, day.Place));
            Assert.True(closed.IsTheLast);
            Assert.False(month.HasValue);
            Assert.False(_desk.ResultOf(LeagueKind.Weekly).HasValue);
        }

        [Fact]
        public void Of_results_that_were_not_shown_the_newest_of_each_kind_stays()
        {
            Win();
            _desk.Join();
            GoTo(NextTuesday);
            Win();
            string first = Closed(LeagueKind.Weekly).Span.Key;
            GoTo(TuesdayAfter);
            Win();
            string second = Closed(LeagueKind.Weekly).Span.Key;
            GoTo("2027-01-05");
            Win();

            Assert.Equal((Monday, NextMonday), (first, second));
            Assert.Equal(("2026-12-28", true), (Closed(LeagueKind.Weekly).Span.Key, Closed(LeagueKind.Weekly).IsTheLast));
            Assert.Equal(("2026-12", 31, true), (Closed(LeagueKind.Monthly).Span.Key, Closed(LeagueKind.Monthly).Days.Count, Closed(LeagueKind.Monthly).IsTheLast));
        }

        [Fact]
        public void A_result_of_a_week_before_the_last_one_is_not_the_last()
        {
            Win();
            _desk.Join();
            GoTo(TuesdayAfter);
            Win();

            Assert.Equal((Monday, false), (Closed(LeagueKind.Weekly).Span.Key, Closed(LeagueKind.Weekly).IsTheLast));
        }

        [Fact]
        public void A_new_week_begins_without_the_last_one_s_table()
        {
            Win();
            _desk.Join();
            GoTo(NextMonday);

            LeaguePage page = _desk.PageOf(LeagueKind.Weekly);

            Assert.Equal((NextMonday, 1), (page.Span.Key, page.Span.NumberOf(page.Today)));
            Assert.IsType<LeagueStanding.NotStarted>(page.Standing);
        }

        [Fact]
        public void Once_the_online_data_is_deleted_the_league_begins_anew_and_the_server_hears_nothing_before_the_player_is_in_again()
        {
            _server.Joins(Rival, Thursday, AtPar);
            Lose();
            _desk.Join();
            GoTo(NextTuesday);
            Win();
            _dailyServer.IsOffline = true;
            _desk.ChooseSign(Option.Some(PlayerSign.Snail));
            _dailyServer.IsOffline = false;
            bool hadResult = _desk.ResultOf(LeagueKind.Weekly).HasValue;
            Calls.Clear();

            _daily.OnlineDataDeleted();
            _desk.OnlineDataDeleted();
            _desk.SendWaiting();
            _desk.PageShown(LeagueKind.Weekly);
            LeagueDesk sameGame = _desk;
            StartTheGameAgain();
            _desk.SendWaiting();

            Assert.True(hadResult);
            Assert.Empty(Calls);
            Assert.All(new[] { sameGame, _desk }, desk =>
            {
                Assert.Equal(LeagueMembership.NotAsked, desk.Membership);
                Assert.True(desk.IsIntroDue);
                Assert.IsType<LeagueStanding.NotStarted>(desk.PageOf(LeagueKind.Weekly).Standing);
                Assert.False(desk.ResultOf(LeagueKind.Weekly).HasValue || desk.OwnRow.HasValue || desk.Sign.HasValue);
            });
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_player_who_stays_out_stays_out_once_the_online_data_is_deleted_with_nobody_left_to_tell(bool isStillLeaving)
        {
            Win();
            _desk.Join();
            _dailyServer.IsOffline = isStillLeaving;
            _desk.StayOut();
            LeagueMembership before = _desk.Membership;
            _dailyServer.IsOffline = false;
            Calls.Clear();

            _daily.OnlineDataDeleted();
            _desk.OnlineDataDeleted();
            _desk.SendWaiting();
            StartTheGameAgain();
            _desk.SendWaiting();

            Assert.Equal(isStillLeaving ? LeagueMembership.Leaving : LeagueMembership.Out, before);
            Assert.Equal(LeagueMembership.Out, _desk.Membership);
            Assert.Empty(Calls);
        }

        [Fact]
        public void Each_answer_that_changes_what_a_page_shows_is_told()
        {
            Win();
            _changes = 0;
            _desk.Join();
            int joined = _changes;
            _dailyServer.IsOffline = true;
            _desk.PageShown(LeagueKind.Weekly);

            Assert.Equal((1, 2), (joined, _changes));
        }

        /// <summary>The phone loses its league's book, and nothing else.</summary>
        private void Forget()
        {
            _books.Kept = Option.None<string>();
            StartTheGameAgain();
        }

        private void StartTheGameAgain() => (_daily, _desk) = StartTheGame();

        private (DailyDesk Daily, LeagueDesk League) StartTheGame()
        {
            var daily = new DailyDesk(_dailyBooks, _dailyServer, () => new UtcInstant(_dailyServer.Now.ToUnixTimeSeconds()), new ManualClock(0));
            return (daily, new LeagueDesk(_books, _server, daily) { Changed = () => _changes++ });
        }

        /// <summary>The server's clock and the phone's go to noon of the day.</summary>
        private void GoTo(string day) => _dailyServer.Now = NoonOf(day);

        private void Win()
        {
            _ = AskForToday();
            LotPlays.WinAtPar(Begun().Session);
        }

        private void Lose()
        {
            _ = AskForToday();
            LotPlays.Lose(Begun().Session);
        }

        private DailyAsk AskForToday()
        {
            DailyAsk? answer = null;
            _daily.AskForToday(ask => answer = ask);
            return answer ?? throw new XunitException("The desk gave no answer.");
        }

        private DailyPlay Begun() => _daily.Begin(_daily.Today).TryGet(out DailyPlay? play) ? play : throw new XunitException("The desk has no lot of the day.");

        private LeagueStanding StandingIn(LeagueKind kind) => _desk.PageOf(kind).Standing;

        private LeagueStanding.Ranked Ranked(LeagueKind kind) => Assert.IsType<LeagueStanding.Ranked>(StandingIn(kind));

        private ClosedPeriod Closed(LeagueKind kind) =>
            _desk.ResultOf(kind).TryGet(out ClosedPeriod? closed) ? closed : throw new XunitException("No result of the kind waits.");

        /// <summary>How many players the server has in the first group of the week of the test's clock.</summary>
        private int GroupSize()
        {
            LeaguePeriod week = LeaguePeriod.Of(LeagueKind.Weekly, DailyDay.Of(_dailyServer.Now));
            return _server.Cloud.MembersOf(new LeagueGroup(week, 0)).Count;
        }

        private static DateTimeOffset NoonOf(string day) =>
            DateTimeOffset.FromUnixTimeSeconds((Day(day).Number * 24 * 60 * 60) + (12 * 60 * 60));

        private static UtcDay Day(string key) => DailyLevel.DayOf(key).TryGet(out UtcDay day) ? day : throw new XunitException(key + " is no day.");
    }
}
