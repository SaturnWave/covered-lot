using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleMeta;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The league's way through the game's screens (NavigatorLeague), against the module's own code in memory. It stands on
    /// the Daily Lot's page, whose plate opens it. How it works is told once, when the player presses the plate or leaves the
    /// page after their first counted try, and they say whether they are in; what a closed period came to is shown once, on
    /// the same two ways. The pages lead back to where the player came from, and the sign they pick is kept when they are
    /// done with it, not before.
    /// </summary>
    public sealed class NavigatorLeagueTests
    {
        private const string Thursday = "2026-12-17";
        private const string TuesdayAfter = "2026-12-22";
        private const string JanuaryThird = "2027-01-03";
        private const string Rival = "rival-of-the-test";

        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private readonly ModuleDailyServer _server = new(NoonOf(Thursday));
        private readonly ModuleLeagueServer _league;
        private readonly MemoryDailyBooks _dailyBooks = new();
        private readonly MemoryLeagueBooks _leagueBooks = new();

        private MemorySaves _saves = new(OwnerAfterLevel20());
        private Navigator _navigator;
        private int _changes;

        public NavigatorLeagueTests()
        {
            _league = new ModuleLeagueServer(_server);
            for (UtcDay day = Day("2026-11-30"); day < Day("2027-02-01"); day = new UtcDay(day.Number + 1))
            {
                _server.Pool(DailyLevel.KeyOf(day), PoolBoards.Board(1));
            }

            _navigator = Started();
        }

        private List<string> Calls => _server.Calls;

        [Fact]
        public void The_plate_tells_a_player_who_has_not_been_told_how_the_league_works_and_saying_yes_opens_the_week()
        {
            _navigator.ShowDaily();
            LeagueInShort before = InShort();
            _navigator.ShowLeague();
            AppScreen.LeagueIntro intro = Assert.IsType<AppScreen.LeagueIntro>(_navigator.Screen);

            _navigator.JoinLeague();
            LeaguePage week = Page();
            _navigator.ShowDailyFromLeague();

            Assert.IsType<LeagueInShort.NotTold>(before);
            Assert.Equal(LeagueWayBack.DailyPage, intro.Back);
            Assert.Equal((LeagueKind.Weekly, "2026-12-14"), (week.Span.Kind, week.Span.Key));
            Assert.IsType<LeagueStanding.NotStarted>(week.Standing);
            Assert.IsType<LeagueInShort.NoPlaceYet>(InShort());
        }

        [Fact]
        public void A_player_who_stays_out_goes_on_to_where_they_were_heading_and_sees_nothing_of_the_league()
        {
            _navigator.ShowDaily();
            _navigator.ShowLeague();

            _navigator.StayOutOfLeague();
            Option<LeagueInShort> onThePage = Assert.IsType<AppScreen.Daily>(_navigator.Screen).LeagueInShort;
            AppScreen page = _navigator.Screen;
            _navigator.ShowLeague();

            Assert.False(onThePage.HasValue);
            Assert.Same(page, _navigator.Screen);
            _navigator.LeaveDaily();
            Assert.False(Assert.IsType<AppScreen.Home>(_navigator.Screen).LeagueInShort.HasValue);
            Assert.Empty(Calls);
        }

        [Fact]
        public void The_way_home_tells_of_the_league_once_after_the_first_counted_try()
        {
            _navigator.ShowDaily();
            _navigator.LeaveDaily();
            AppScreen beforeATry = _navigator.Screen;
            WinToday();

            _navigator.LeaveDaily();
            AppScreen.LeagueIntro intro = Assert.IsType<AppScreen.LeagueIntro>(_navigator.Screen);
            _navigator.StayOutOfLeague();
            AppScreen afterTheAnswer = _navigator.Screen;
            _navigator.ShowDaily();
            _navigator.LeaveDaily();

            Assert.IsType<AppScreen.Home>(beforeATry);
            Assert.Equal(LeagueWayBack.Home, intro.Back);
            Assert.IsType<AppScreen.Home>(afterTheAnswer);
            Assert.IsType<AppScreen.Home>(_navigator.Screen);
        }

        /// <summary>Android's Back on the page of how the league works, which came up by its plate and then on the way home.</summary>
        [Fact]
        public void The_way_back_from_how_the_league_works_answers_nothing_and_it_is_told_another_time()
        {
            _navigator.ShowDaily();
            _navigator.ShowLeague();
            _navigator.LeaveLeague();
            AppScreen.Daily page = Assert.IsType<AppScreen.Daily>(_navigator.Screen);
            LeagueInShort onThePage = Value(page.LeagueInShort);
            WinToday();
            _navigator.LeaveDaily();
            Assert.IsType<AppScreen.LeagueIntro>(_navigator.Screen);

            _navigator.LeaveLeague();
            LeagueInShort atHome = Value(Assert.IsType<AppScreen.Home>(_navigator.Screen).LeagueInShort);
            _navigator.ShowDaily();
            _navigator.LeaveDaily();

            Assert.IsType<LeagueInShort.NotTold>(onThePage);
            Assert.IsType<LeagueInShort.NotTold>(atHome);
            Assert.Equal(LeagueWayBack.Home, Assert.IsType<AppScreen.LeagueIntro>(_navigator.Screen).Back);
        }

        [Fact]
        public void A_player_who_says_yes_on_the_way_home_sees_their_table_and_goes_home_from_it()
        {
            _league.Joins(Rival, Thursday, AtPar());
            WinToday();
            _navigator.LeaveDaily();

            _navigator.JoinLeague();
            LeagueStanding.Ranked week = Ranked();
            _navigator.LeaveLeague();

            Assert.Equal(2, week.Table.Rows.Count);
            AppScreen.Home home = Assert.IsType<AppScreen.Home>(_navigator.Screen);
            LeagueInShort.Placed placed = Assert.IsType<LeagueInShort.Placed>(Value(home.LeagueInShort));
            Assert.Equal((1, 2, 3), (placed.Place.Value, placed.Size, placed.Points.Value));
        }

        [Fact]
        public void The_page_opened_by_the_plate_leads_back_to_the_Daily_Lot_s_page()
        {
            BeIn();

            _navigator.ShowLeague();
            _navigator.ShowLeague(LeagueKind.Monthly);
            LeaguePage month = Page();
            AppScreen monthScreen = _navigator.Screen;
            _navigator.ShowLeague(LeagueKind.Monthly);
            AppScreen afterTheSameTab = _navigator.Screen;
            _navigator.LeaveLeague();

            Assert.Equal((LeagueKind.Monthly, "2026-12"), (month.Span.Kind, month.Span.Key));
            Assert.IsType<LeagueStanding.Ranked>(month.Standing);
            Assert.Same(monthScreen, afterTheSameTab);
            Assert.Equal(Day(Thursday), Assert.IsType<AppScreen.Daily>(_navigator.Screen).Page.Day);
        }

        [Fact]
        public void The_table_comes_to_the_page_that_waits_for_it_and_the_plate_shows_the_place()
        {
            WinToday();
            _server.HoldsAnswers = true;
            _navigator.ShowLeague();
            _navigator.JoinLeague();
            LeagueStanding asked = Page().Standing;
            _changes = 0;

            _server.LetOneAnswerCome();
            LeagueStanding answered = Page().Standing;
            int changesWithTheAnswer = _changes;
            _navigator.LeaveLeague();

            Assert.IsType<LeagueStanding.Asked>(asked);
            Assert.IsType<LeagueStanding.Ranked>(answered);
            Assert.Equal(1, changesWithTheAnswer);
            Assert.Equal(1, Assert.IsType<LeagueInShort.Placed>(InShort()).Place.Value);
        }

        [Fact]
        public void An_answer_that_comes_on_the_Daily_Lot_s_page_changes_its_plate_and_leaves_its_day_as_it_was()
        {
            WinToday();
            _navigator.ShowLeague();
            _server.HoldsAnswers = true;
            _navigator.JoinLeague();
            _navigator.LeaveLeague();
            AppScreen.Daily before = Assert.IsType<AppScreen.Daily>(_navigator.Screen);

            _server.LetOneAnswerCome();

            AppScreen.Daily after = Assert.IsType<AppScreen.Daily>(_navigator.Screen);
            Assert.IsType<LeagueInShort.NoPlaceYet>(Value(before.LeagueInShort));
            Assert.IsType<LeagueInShort.Placed>(Value(after.LeagueInShort));
            Assert.Same(before.Page, after.Page);
        }

        [Fact]
        public void Without_an_answer_the_page_says_so_and_asks_again_when_it_is_told_to()
        {
            WinToday();
            _navigator.ShowLeague();
            _server.IsOffline = true;
            _navigator.JoinLeague();
            LeagueStanding offline = Page().Standing;
            _server.IsOffline = false;

            _navigator.AskForTheTableAgain();
            LeagueStanding online = Page().Standing;
            AppScreen withATable = _navigator.Screen;
            _navigator.AskForTheTableAgain();

            Assert.IsType<LeagueStanding.NoAnswer>(offline);
            Assert.IsType<LeagueStanding.Ranked>(online);
            Assert.Same(withATable, _navigator.Screen);
        }

        [Fact]
        public void A_closed_week_shows_once_when_the_plate_is_pressed_and_leads_to_the_new_week()
        {
            BeIn();
            HaveAResultWaiting(TuesdayAfter);

            _navigator.ShowDaily();
            _navigator.ShowLeague();
            AppScreen.LeagueClosed closed = Assert.IsType<AppScreen.LeagueClosed>(_navigator.Screen);
            _navigator.ShowPresentPeriod();
            LeaguePage week = Page();
            _navigator.LeaveLeague();
            _navigator.ShowLeague();

            Assert.Equal((LeagueKind.Weekly, "2026-12-14"), (closed.Closed.Span.Kind, closed.Closed.Span.Key));
            Assert.True(closed.Closed.IsTheLast);
            Assert.Equal("2026-12-21", week.Span.Key);
            Assert.IsType<AppScreen.League>(_navigator.Screen);
        }

        [Fact]
        public void A_closed_week_shows_on_the_way_home_and_the_way_back_from_it_goes_home_and_counts_as_shown()
        {
            BeIn();
            HaveAResultWaiting(TuesdayAfter);
            _navigator.ShowDaily();

            _navigator.LeaveDaily();
            AppScreen onTheWay = _navigator.Screen;
            _navigator.LeaveLeague();
            AppScreen after = _navigator.Screen;
            _navigator.ShowDaily();
            _navigator.LeaveDaily();

            Assert.Equal(LeagueWayBack.Home, Assert.IsType<AppScreen.LeagueClosed>(onTheWay).Back);
            Assert.IsType<AppScreen.Home>(after);
            Assert.IsType<AppScreen.Home>(_navigator.Screen);
        }

        [Fact]
        public void A_closed_week_comes_before_a_closed_month_whose_own_tab_shows_it_too()
        {
            BeIn();
            _navigator.ShowLeague();
            _navigator.ShowLeague(LeagueKind.Monthly);
            _navigator.LeaveLeague();
            _navigator.LeaveDaily();
            HaveAResultWaiting(JanuaryThird);
            _navigator.ShowDaily();

            _navigator.ShowLeague();
            LeagueKind first = Assert.IsType<AppScreen.LeagueClosed>(_navigator.Screen).Closed.Span.Kind;
            _navigator.ShowPresentPeriod();
            _navigator.ShowLeague(LeagueKind.Monthly);
            ClosedPeriod month = Assert.IsType<AppScreen.LeagueClosed>(_navigator.Screen).Closed;
            _navigator.ShowPresentPeriod();

            Assert.Equal(LeagueKind.Weekly, first);
            Assert.Equal((LeagueKind.Monthly, "2026-12"), (month.Span.Kind, month.Span.Key));
            Assert.Equal((LeagueKind.Monthly, "2027-01"), (Page().Span.Kind, Page().Span.Key));
        }

        [Fact]
        public void A_result_that_comes_to_a_page_without_a_table_shows_there()
        {
            BeIn();
            _navigator.LeaveDaily();
            TurnTo(TuesdayAfter);
            _server.HoldsAnswers = true;
            _navigator.ShowDaily();
            _navigator.ShowLeague();
            LeagueStanding before = Page().Standing;

            _server.LetOneAnswerCome();

            Assert.IsType<LeagueStanding.NotStarted>(before);
            Assert.Equal("2026-12-14", Assert.IsType<AppScreen.LeagueClosed>(_navigator.Screen).Closed.Span.Key);
        }

        [Fact]
        public void A_sign_is_kept_when_the_player_is_done_and_not_before()
        {
            BeIn();
            _navigator.ShowLeague();
            Calls.Clear();

            _navigator.ChooseSign();
            Option<PlayerSign> asOpened = Choice().Picked;
            _navigator.PickSign(Option.Some(PlayerSign.Snail));
            Option<PlayerSign> picked = Choice().Picked;
            string[] callsWhileChoosing = Calls.ToArray();
            _navigator.KeepSign();

            Assert.False(asOpened.HasValue);
            Assert.Equal(Option.Some(PlayerSign.Snail), picked);
            Assert.Empty(callsWhileChoosing);
            Assert.False(Assert.IsType<AppScreen.League>(_navigator.Screen).Choice.HasValue);
            Assert.Equal(Option.Some(PlayerSign.Snail), Ranked().You.Badge.Sign);
            Assert.Equal(new[] { "ChooseSign " + LeagueAnswerJson.ChoiceOf(Option.Some(PlayerSign.Snail)) }, Calls);
        }

        [Fact]
        public void The_way_back_from_the_signs_leaves_the_sign_as_it_was_and_the_page_open()
        {
            BeIn();
            _navigator.ShowLeague();
            _navigator.ChooseSign();
            _navigator.PickSign(Option.Some(PlayerSign.Heart));
            Calls.Clear();

            _navigator.LeaveLeague();

            Assert.False(Assert.IsType<AppScreen.League>(_navigator.Screen).Choice.HasValue);
            Assert.False(Ranked().You.Badge.Sign.HasValue);
            Assert.Empty(Calls);
        }

        [Fact]
        public void An_answer_that_comes_while_the_player_chooses_waits_under_the_signs()
        {
            BeIn();
            _server.HoldsAnswers = true;
            _navigator.ShowLeague();
            _navigator.ChooseSign();
            AppScreen choosing = _navigator.Screen;
            _league.Joins(Rival, Thursday, AtPar());

            _server.LetOneAnswerCome();
            AppScreen after = _navigator.Screen;
            _navigator.ShowLeague(LeagueKind.Monthly);

            Assert.Same(choosing, after);
            Assert.Same(choosing, _navigator.Screen);
        }

        [Fact]
        public void The_settings_switch_stands_once_the_player_has_been_told_and_turns_the_league_off_and_on()
        {
            Option<LeagueSwitch> before = _navigator.LeagueSetting;
            _navigator.SwitchLeague(LeagueSwitch.On);
            Option<LeagueSwitch> untouched = _navigator.LeagueSetting;
            BeIn();
            _navigator.LeaveDaily();
            Option<LeagueSwitch> isIn = _navigator.LeagueSetting;

            _navigator.SwitchLeague(LeagueSwitch.Off);
            Option<LeagueSwitch> isOut = _navigator.LeagueSetting;
            Option<LeagueInShort> onHomeOut = Assert.IsType<AppScreen.Home>(_navigator.Screen).LeagueInShort;
            _navigator.SwitchLeague(LeagueSwitch.On);

            Assert.False(before.HasValue);
            Assert.False(untouched.HasValue);
            Assert.Equal(Option.Some(LeagueSwitch.On), isIn);
            Assert.Equal(Option.Some(LeagueSwitch.Off), isOut);
            Assert.False(onHomeOut.HasValue);
            Assert.Equal(Option.Some(LeagueSwitch.On), _navigator.LeagueSetting);
            Assert.IsType<LeagueInShort.Placed>(Value(Assert.IsType<AppScreen.Home>(_navigator.Screen).LeagueInShort));
        }

        [Fact]
        public void Back_in_front_the_league_s_page_asks_for_its_table_again_and_home_does_not()
        {
            BeIn();
            _navigator.ShowLeague();
            _league.Joins(Rival, Thursday, AtPar());
            Calls.Clear();

            _navigator.ComesToTheFront();
            string[] onThePage = Calls.ToArray();
            int rows = Ranked().Table.Rows.Count;
            _navigator.LeaveLeague();
            _navigator.LeaveDaily();
            Calls.Clear();
            _navigator.ComesToTheFront();

            Assert.Equal(new[] { "GetLeague" }, onThePage);
            Assert.Equal(2, rows);
            Assert.Empty(Calls);
        }

        [Fact]
        public void The_levels_own_moves_change_nothing_on_the_league_s_screens()
        {
            WinToday();
            _navigator.ShowLeague();
            AssertTheLevelsMovesDoNothing();
            _navigator.JoinLeague();
            AssertTheLevelsMovesDoNothing();
            _navigator.LeaveLeague();
            _navigator.LeaveDaily();
            HaveAResultWaiting(TuesdayAfter);
            _navigator.ShowDaily();
            _navigator.ShowLeague();
            AssertTheLevelsMovesDoNothing();
        }

        [Fact]
        public void Off_their_own_screens_the_league_s_moves_change_nothing()
        {
            BeIn();
            _navigator.LeaveDaily();
            AssertTheLeaguesMovesDoNothing();
            _navigator.Play();
            AssertTheLeaguesMovesDoNothing();
        }

        [Fact]
        public void A_navigator_without_a_league_shows_nothing_of_it()
        {
            Navigator navigator = Started(withLeague: false);
            navigator.ShowDaily();
            navigator.PlayDaily();
            LotPlays.WinAtPar(SessionIn(navigator));
            navigator.LeaveTheTry();
            Option<LeagueInShort> onThePage = Assert.IsType<AppScreen.Daily>(navigator.Screen).LeagueInShort;
            navigator.ShowLeague();

            Assert.False(onThePage.HasValue);
            Assert.False(navigator.LeagueSetting.HasValue);
            Assert.IsType<AppScreen.Daily>(navigator.Screen);
            navigator.LeaveDaily();
            Assert.IsType<AppScreen.Home>(navigator.Screen);
        }

        private void AssertTheLevelsMovesDoNothing()
        {
            AppScreen before = _navigator.Screen;

            _navigator.BackToList();
            _navigator.ShowLevelList();
            _navigator.ShowHome();
            _navigator.Play();
            _navigator.Play(new LevelNumber(1));
            _navigator.Again();
            _navigator.ShowDaily();
            _navigator.PlayDaily();
            _navigator.LeaveDaily();
            _navigator.LeaveTheTry();

            Assert.False(_navigator.Next().HasValue);
            Assert.False(_navigator.Concede());
            Assert.False(_navigator.GiveUpTheTry());
            Assert.Same(before, _navigator.Screen);
        }

        private void AssertTheLeaguesMovesDoNothing()
        {
            AppScreen before = _navigator.Screen;

            _navigator.ShowLeague();
            _navigator.ShowLeague(LeagueKind.Monthly);
            _navigator.JoinLeague();
            _navigator.StayOutOfLeague();
            _navigator.ShowPresentPeriod();
            _navigator.AskForTheTableAgain();
            _navigator.ShowDailyFromLeague();
            _navigator.LeaveLeague();
            _navigator.ChooseSign();
            _navigator.PickSign(Option.Some(PlayerSign.Moon));
            _navigator.KeepSign();

            Assert.Same(before, _navigator.Screen);
            Assert.Equal(Option.Some(LeagueSwitch.On), _navigator.LeagueSetting);
        }

        /// <summary>The player has won today's Daily Lot and is in the league, back on the Daily Lot's page.</summary>
        private void BeIn()
        {
            WinToday();
            _navigator.ShowLeague();
            _navigator.JoinLeague();
            _navigator.LeaveLeague();
        }

        /// <summary>From home, wins today's lot and comes back to its day's page.</summary>
        private void WinToday()
        {
            _navigator.ShowDaily();
            _navigator.PlayDaily();
            LotPlays.WinAtPar(SessionIn(_navigator));
            _navigator.LeaveTheTry();
        }

        /// <summary>The game is started again on the day, and the server's answer to the day's lot won has brought what closed meanwhile; the player is home.</summary>
        private void HaveAResultWaiting(string day)
        {
            TurnTo(day);
            _navigator = Started();
            WinToday();
            _navigator = Started();
        }

        private void TurnTo(string day) => _server.Now = NoonOf(day);

        private Navigator Started(bool withLeague = true)
        {
            var daily = new DailyDesk(_dailyBooks, _server, () => new UtcInstant(_server.Now.ToUnixTimeSeconds()), new ManualClock(0));
            return new Navigator(
                _saves,
                new RecordingCatalogues().Load,
                TestOwner,
                new ManualClock(0),
                new RecordingAttemptLog(),
                new RecordingOfferBook(),
                new LaterAnalyst(),
                Option.Some(daily),
                withLeague ? Option.Some(new LeagueDesk(_leagueBooks, _league, daily)) : Option.None<LeagueDesk>())
            {
                ScreenUpdated = () => _changes++,
            };
        }

        private LeaguePage Page() => Assert.IsType<AppScreen.League>(_navigator.Screen).Page;

        private LeagueStanding.Ranked Ranked() => Assert.IsType<LeagueStanding.Ranked>(Page().Standing);

        private SignChoice Choice() => Value(Assert.IsType<AppScreen.League>(_navigator.Screen).Choice);

        /// <summary>How the Daily Lot's page tells the league.</summary>
        private LeagueInShort InShort() => Value(Assert.IsType<AppScreen.Daily>(_navigator.Screen).LeagueInShort);

        private static T Value<T>(Option<T> option)
            where T : class =>
            option.TryGet(out T? value) ? value : throw new XunitException("The screen shows nothing of the league.");

        private static GameSession SessionIn(Navigator navigator) =>
            navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new XunitException("No lot is in play.");

        private static DailyResult AtPar() => new(DailyEnd.Won, new Peak(new CapacityCount(4)), new PeakPar(new CapacityCount(4)));

        private static TestSave OwnerAfterLevel20() =>
            TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three);

        private static DateTimeOffset NoonOf(string day) => DateTimeOffset.FromUnixTimeSeconds((Day(day).Number * 86_400) + 43_200);

        private static UtcDay Day(string key) => DailyLevel.DayOf(key).TryGet(out UtcDay day) ? day : throw new XunitException(key + " is no day.");
    }
}
