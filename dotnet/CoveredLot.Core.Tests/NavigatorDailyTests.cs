using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;
using Xunit;
using Xunit.Sdk;
using DailyFigures = CoveredLot.Core.Daily.DailyFigures;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The Daily Lot's way through the game's screens (NavigatorDaily), against the module's own code in memory. Its ticket is
    /// on the owner's home once level 20 is won, and for good once they know it; the page asks the server for the lot when
    /// the player presses its plate, says so while it waits and when nothing comes, and the try begins with the answer. A try
    /// left or ended comes back to its day's page, the page goes back home, and what the player earns is added to their gold,
    /// kept and told. None of it is an attempt at a level, and none of the levels' own moves leads off the Daily Lot's screens.
    /// </summary>
    public sealed class NavigatorDailyTests
    {
        private const string TodayKey = "2026-12-17";
        private const string TomorrowKey = "2026-12-18";

        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));
        private static readonly TesterCode ATesterCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new XunitException("no code");
        private static readonly DateTimeOffset Noon = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
        private static readonly UtcDay Today = Day(TodayKey);
        private static readonly UtcDay Tomorrow = Day(TomorrowKey);

        private readonly ModuleDailyServer _server = new(Noon);
        private readonly MemoryDailyBooks _books = new();
        private readonly List<string> _told = new();

        private MemorySaves _saves = new(OwnerAfterLevel20());
        private DateTimeOffset _phone = Noon;
        private int _changes;

        public NavigatorDailyTests()
        {
            _server.Pool(TodayKey, PoolBoards.WithACover());
            _server.Pool(TomorrowKey, PoolBoards.Board(1));
        }

        [Fact]
        public void The_ticket_comes_with_level_20_s_win()
        {
            _saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(19), StarRating.Three));
            Navigator before = Started();
            _saves = new MemorySaves(OwnerAfterLevel20());
            Navigator after = Started();

            before.ShowDaily();

            Assert.False(Assert.IsType<AppScreen.Home>(before.Screen).DailyTicket.HasValue);
            DailyPage ticket = Ticket(after);
            Assert.Equal(Today, ticket.Day);
            Assert.True(ticket.IsNew);
            Assert.IsType<DailyStanding.NotPlayed>(ticket.Standing);
        }

        /// <summary>The owner's switch between the packs takes the stars away, level 20's with them.</summary>
        [Fact]
        public void The_ticket_stays_for_a_player_who_knows_the_Daily_Lot()
        {
            Navigator navigator = Started();
            navigator.ShowDaily();
            navigator.LeaveDaily();

            navigator.ShowLevelList();
            navigator.SwitchPack();
            navigator.ShowHome();

            Assert.False(Assert.IsType<AppScreen.Home>(navigator.Screen).Stars.Of(new LevelNumber(20)).HasValue);
            Assert.False(Ticket(navigator).IsNew);
        }

        [Fact]
        public void A_tester_and_a_navigator_without_a_desk_have_no_Daily_Lot()
        {
            _saves = new MemorySaves(TestSave.Start(new TestPlayer.Tester(ATesterCode)).WithLevelWon(new LevelNumber(20), StarRating.Three));
            Navigator tester = Started();
            var withoutADesk = new Navigator(new MemorySaves(OwnerAfterLevel20()), new RecordingCatalogues().Load, TestOwner);

            foreach (Navigator navigator in new[] { tester, withoutADesk })
            {
                AppScreen before = navigator.Screen;
                navigator.ShowDaily();
                navigator.PlayDaily();
                navigator.CloseDailyNotice();
                navigator.LeaveDaily();
                navigator.LeaveTheTry();
                navigator.GoesToTheBackground();
                navigator.ComesToTheFront();
                navigator.SwitchStreak(StreakSwitch.Off);

                Assert.Same(before, navigator.Screen);
                Assert.False(Assert.IsType<AppScreen.Home>(before).DailyTicket.HasValue);
                Assert.False(navigator.StreakSetting.HasValue);
                Assert.False(navigator.GiveUpTheTry());
                Assert.False(navigator.AsksBeforeLeaving.HasValue);
            }

            Assert.Empty(_server.Calls);
            Assert.Equal(0, _books.Writes);
        }

        [Fact]
        public void The_streak_s_switch_stands_once_the_player_knows_the_page_and_says_what_it_shows()
        {
            Navigator navigator = Started();
            Option<StreakSwitch> beforeThePage = navigator.StreakSetting;
            navigator.SwitchStreak(StreakSwitch.Off);
            StreakSwitch onTheFirstVisit = StreakOnThePage(navigator);
            Option<StreakSwitch> known = navigator.StreakSetting;

            navigator.SwitchStreak(StreakSwitch.Off);
            Option<StreakSwitch> off = navigator.StreakSetting;
            StreakSwitch onceOff = StreakOnThePage(navigator);
            Navigator startedAnew = Started();
            Option<StreakSwitch> stillOff = startedAnew.StreakSetting;
            startedAnew.SwitchStreak(StreakSwitch.On);

            Assert.False(beforeThePage.HasValue);
            Assert.Equal(StreakSwitch.On, onTheFirstVisit);
            Assert.Equal(Option.Some(StreakSwitch.On), known);
            Assert.Equal(Option.Some(StreakSwitch.Off), off);
            Assert.Equal(StreakSwitch.Off, onceOff);
            Assert.Equal(Option.Some(StreakSwitch.Off), stillOff);
            Assert.Equal(StreakSwitch.On, StreakOnThePage(startedAnew));
        }

        [Fact]
        public void The_ticket_opens_today_s_page_whose_plate_asks_for_the_lot_and_begins_the_try_with_the_answer()
        {
            Navigator navigator = Started();
            _server.HoldsAnswers = true;

            navigator.ShowDaily();
            AppScreen.Daily page = Assert.IsType<AppScreen.Daily>(navigator.Screen);
            string[] callsOnThePage = _server.Calls.ToArray();
            navigator.PlayDaily();
            AppScreen asking = navigator.Screen;
            navigator.PlayDaily();
            navigator.CloseDailyNotice();
            AppScreen afterMorePresses = navigator.Screen;
            _server.LetOneAnswerCome();

            Assert.Equal((Today, DailyNotice.None), (page.Page.Day, page.Notice));
            Assert.Empty(callsOnThePage);
            Assert.Equal(DailyNotice.Asking, Assert.IsType<AppScreen.Daily>(asking).Notice);
            Assert.Same(asking, afterMorePresses);
            Assert.Equal(new[] { "GetDaily" }, _server.Calls);
            AppScreen.PlayingDaily playing = Assert.IsType<AppScreen.PlayingDaily>(navigator.Screen);
            Assert.True(playing.Play.Counts);
            Assert.Equal(Today, playing.Play.Lot.Day);
            Assert.Same(playing.Play.Session, SessionInPlay(navigator));
            Assert.Equal(1, _changes);
        }

        [Fact]
        public void Without_a_connection_the_page_says_so_and_the_same_plate_asks_again()
        {
            Navigator navigator = Started();
            navigator.ShowDaily();
            _server.IsOffline = true;

            navigator.PlayDaily();
            DailyNotice offline = Assert.IsType<AppScreen.Daily>(navigator.Screen).Notice;
            navigator.CloseDailyNotice();
            DailyNotice closed = Assert.IsType<AppScreen.Daily>(navigator.Screen).Notice;
            navigator.PlayDaily();
            _server.IsOffline = false;
            navigator.PlayDaily();

            Assert.Equal((DailyNotice.NoConnection, DailyNotice.None), (offline, closed));
            Assert.IsType<AppScreen.PlayingDaily>(navigator.Screen);
            Assert.Equal(new[] { "GetDaily", "GetDaily", "GetDaily" }, _server.Calls);
        }

        [Fact]
        public void A_day_without_a_lot_says_so()
        {
            TurnTheDay(2);
            Navigator navigator = Started();
            navigator.ShowDaily();

            navigator.PlayDaily();
            AppScreen.Daily page = Assert.IsType<AppScreen.Daily>(navigator.Screen);
            navigator.CloseDailyNotice();

            Assert.Equal((DailyNotice.NoLot, new UtcDay(Today.Number + 2)), (page.Notice, page.Page.Day));
            Assert.Equal(DailyNotice.None, Assert.IsType<AppScreen.Daily>(navigator.Screen).Notice);
        }

        [Fact]
        public void A_notice_closed_after_midnight_shows_the_new_day_s_page()
        {
            Navigator navigator = Started();
            navigator.ShowDaily();
            _server.IsOffline = true;
            navigator.PlayDaily();
            TurnTheDay(1);

            navigator.CloseDailyNotice();

            Assert.Equal(Tomorrow, Assert.IsType<AppScreen.Daily>(navigator.Screen).Page.Day);
        }

        [Fact]
        public void A_first_try_counted_before_the_phone_lost_it_shows_its_day_as_the_server_has_it()
        {
            Navigator navigator = Started();
            LotPlays.WinAtPar(Begun(navigator));
            _books.Kept = Option.None<string>();
            Navigator afresh = Started();
            afresh.ShowDaily();

            afresh.PlayDaily();

            DailyStanding.Played played = Assert.IsType<DailyStanding.Played>(Assert.IsType<AppScreen.Daily>(afresh.Screen).Page.Standing);
            Assert.Equal(DailyEnd.Won, played.Result.End);
            Assert.IsType<DailyFigures.Given>(played.Figures);
        }

        [Fact]
        public void An_answer_for_a_page_the_player_has_left_opens_nothing_and_changes_the_ticket()
        {
            Navigator navigator = Started();
            _server.HoldsAnswers = true;
            navigator.ShowDaily();
            navigator.PlayDaily();
            navigator.LeaveDaily();
            DailyStanding before = Ticket(navigator).Standing;

            _server.LetOneAnswerCome();

            Assert.IsType<DailyStanding.NotPlayed>(before);
            Assert.IsType<DailyStanding.Open>(Ticket(navigator).Standing);
            Assert.Equal(1, _changes);
            navigator.ShowDaily();
            navigator.PlayDaily();
            Assert.IsType<AppScreen.PlayingDaily>(navigator.Screen);
            Assert.Equal(new[] { "GetDaily" }, _server.Calls);
        }

        [Fact]
        public void No_answer_for_a_page_the_player_has_left_changes_nothing()
        {
            Navigator navigator = Started();
            _server.HoldsAnswers = true;
            _server.IsOffline = true;
            navigator.ShowDaily();
            navigator.PlayDaily();
            navigator.LeaveDaily();
            AppScreen home = navigator.Screen;

            _server.LetOneAnswerCome();

            Assert.Same(home, navigator.Screen);
            Assert.Equal(0, _changes);
        }

        /// <summary>Yesterday's record was still on its way when the player pressed PLAY: its answer must not take the page from the ask.</summary>
        [Fact]
        public void The_answer_to_yesterday_s_record_leaves_the_page_that_asks_for_today_s_lot_asking()
        {
            Navigator navigator = Started();
            GameSession yesterdays = Begun(navigator);
            _server.IsOffline = true;
            LotPlays.WinAtPar(yesterdays);
            navigator.LeaveTheTry();
            navigator.LeaveDaily();
            _server.IsOffline = false;
            _server.HoldsAnswers = true;
            _server.Calls.Clear();
            TurnTheDay(1);
            navigator.ShowDaily();
            navigator.PlayDaily();

            _server.LetOneAnswerCome();
            DailyNotice afterTheRecord = Assert.IsType<AppScreen.Daily>(navigator.Screen).Notice;
            _server.LetOneAnswerCome();

            Assert.Equal(DailyNotice.Asking, afterTheRecord);
            Assert.Equal(Tomorrow, Assert.IsType<AppScreen.PlayingDaily>(navigator.Screen).Play.Lot.Day);
            Assert.Equal(new[] { "SubmitDaily", "GetDaily" }, _server.Calls);
        }

        [Fact]
        public void A_win_pays_its_gold_and_the_way_back_shows_the_day_solved()
        {
            Navigator navigator = Started();
            GameSession session = Begun(navigator);

            LotPlays.WinAtPar(session);
            AppScreen afterTheWin = navigator.Screen;
            navigator.LeaveTheTry();

            Assert.IsType<AppScreen.PlayingDaily>(afterTheWin);
            Assert.Equal(30, navigator.Gold.Value);
            Assert.Equal(30, _saves.Read().TryGet(out TestSave? kept) ? kept.Gold.Value : 0);
            Assert.Equal(new[] { "gold Daily 30 to 30" }, _told);
            DailyPage page = Assert.IsType<AppScreen.Daily>(navigator.Screen).Page;
            Assert.Equal((Today, DailyMark.SolvedForThreePoints), (page.Day, page.Mark));
            navigator.LeaveDaily();
            Assert.IsType<DailyStanding.Played>(Ticket(navigator).Standing);
        }

        [Fact]
        public void A_later_try_pays_the_stars_it_adds_into_the_same_gold()
        {
            Navigator navigator = Started();
            LotPlays.WinWith(StarRating.One, Begun(navigator));
            navigator.LeaveTheTry();
            navigator.PlayDaily();

            LotPlays.WinAtPar(SessionInPlay(navigator));
            navigator.LeaveTheTry();

            Assert.Equal(30, _saves.Read().TryGet(out TestSave? kept) ? kept.Gold.Value : 0);
            Assert.Equal(new[] { "gold Daily 10 to 10", "gold Daily 20 to 30" }, _told);
            Assert.Equal(StarRating.Three, Assert.IsType<DailyStanding.Played>(Assert.IsType<AppScreen.Daily>(navigator.Screen).Page.Standing).Best.Stars.Or(StarRating.One));
        }

        [Fact]
        public void A_first_try_left_stays_open_and_the_plate_goes_on_with_it()
        {
            Navigator navigator = Started();
            LotPlays.PlayTheFirst(2, Begun(navigator));
            Option<LeavingTheTry> asks = navigator.AsksBeforeLeaving;

            navigator.LeaveTheTry();
            DailyStanding standing = Assert.IsType<AppScreen.Daily>(navigator.Screen).Page.Standing;
            navigator.PlayDaily();

            Assert.Equal(Option.Some(LeavingTheTry.StaysOpen), asks);
            Assert.IsType<DailyStanding.Open>(standing);
            Assert.Equal(2, SessionInPlay(navigator).MovesMade.Value);
            Assert.Equal(new[] { "GetDaily" }, _server.Calls);
        }

        [Fact]
        public void A_first_try_asks_before_it_is_left_even_with_no_move_a_later_one_only_with_one_and_neither_once_it_has_ended()
        {
            Navigator navigator = Started();
            GameSession first = Begun(navigator);
            Option<LeavingTheTry> firstUntouched = navigator.AsksBeforeLeaving;
            LotPlays.Lose(first);
            Option<LeavingTheTry> firstEnded = navigator.AsksBeforeLeaving;
            navigator.LeaveTheTry();
            Option<LeavingTheTry> onThePage = navigator.AsksBeforeLeaving;
            navigator.PlayDaily();
            Option<LeavingTheTry> laterUntouched = navigator.AsksBeforeLeaving;
            LotPlays.PlayTheFirst(1, SessionInPlay(navigator));
            Option<LeavingTheTry> laterInPlay = navigator.AsksBeforeLeaving;
            LotPlays.WinAtPar(SessionInPlay(navigator));

            Assert.Equal(Option.Some(LeavingTheTry.StaysOpen), firstUntouched);
            Assert.Equal(Option.Some(LeavingTheTry.IsLost), laterInPlay);
            Assert.All(new[] { firstEnded, onThePage, laterUntouched, navigator.AsksBeforeLeaving }, asks => Assert.False(asks.HasValue));
        }

        [Fact]
        public void A_first_try_given_up_shows_its_day_not_solved_and_a_later_one_has_nothing_to_give_up()
        {
            Navigator navigator = Started();
            _ = Begun(navigator);

            bool givenUp = navigator.GiveUpTheTry();
            AppScreen.Daily page = Assert.IsType<AppScreen.Daily>(navigator.Screen);
            bool onThePage = navigator.GiveUpTheTry();
            navigator.PlayDaily();
            AppScreen later = navigator.Screen;
            bool laterGivenUp = navigator.GiveUpTheTry();

            Assert.True(givenUp);
            Assert.Equal(DailyMark.NotSolved, page.Page.Mark);
            Assert.Equal(DailyEnd.Conceded, Assert.IsType<DailyStanding.Played>(page.Page.Standing).Result.End);
            Assert.False(onThePage);
            Assert.False(laterGivenUp);
            Assert.Same(later, navigator.Screen);
            Assert.Empty(_told);
        }

        [Fact]
        public void A_game_stopped_in_the_background_goes_on_with_the_try()
        {
            Navigator navigator = Started();
            LotPlays.PlayTheFirst(2, Begun(navigator));

            navigator.GoesToTheBackground();
            Navigator startedAgain = Started();
            startedAgain.ComesToTheFront();
            startedAgain.ShowDaily();
            startedAgain.PlayDaily();

            Assert.Equal(2, SessionInPlay(startedAgain).MovesMade.Value);
        }

        /// <summary>A crash gives no notice, so the game cannot wait for one.</summary>
        [Fact]
        public void The_try_goes_on_after_a_crash_from_the_last_move_the_lot_lay_still_after()
        {
            Navigator navigator = Started();
            LotPlays.PlayTheFirst(2, Begun(navigator));

            navigator.LotLiesStill();
            Navigator startedAgain = Started();
            startedAgain.ShowDaily();
            startedAgain.PlayDaily();

            Assert.Equal(2, SessionInPlay(startedAgain).MovesMade.Value);
        }

        [Fact]
        public void Back_in_front_the_ticket_and_the_page_turn_over_to_a_new_day_and_stay_on_the_same_one()
        {
            Navigator onHome = Started();
            Navigator onThePage = Started();
            onThePage.ShowDaily();
            foreach (Navigator navigator in new[] { onHome, onThePage })
            {
                AppScreen before = navigator.Screen;
                navigator.ComesToTheFront();
                Assert.Same(before, navigator.Screen);
            }

            Assert.Equal(0, _changes);
            TurnTheDay(1);
            onHome.ComesToTheFront();
            onThePage.ComesToTheFront();

            Assert.Equal(Tomorrow, Ticket(onHome).Day);
            Assert.Equal(Tomorrow, Assert.IsType<AppScreen.Daily>(onThePage.Screen).Page.Day);
            Assert.Equal(2, _changes);
        }

        [Fact]
        public void Back_in_front_a_record_that_waits_is_sent_and_the_ticket_made_anew()
        {
            Navigator navigator = Started();
            GameSession session = Begun(navigator);
            _server.IsOffline = true;
            LotPlays.WinAtPar(session);
            navigator.LeaveTheTry();
            DailyFigures waiting = Assert.IsType<DailyStanding.Played>(Assert.IsType<AppScreen.Daily>(navigator.Screen).Page.Standing).Figures;
            _server.IsOffline = false;
            _changes = 0;

            navigator.ComesToTheFront();

            Assert.IsType<DailyFigures.Awaited>(waiting);
            Assert.IsType<DailyFigures.Given>(Assert.IsType<DailyStanding.Played>(Assert.IsType<AppScreen.Daily>(navigator.Screen).Page.Standing).Figures);
            Assert.Equal(1, _changes);
        }

        [Fact]
        public void The_levels_own_moves_change_nothing_on_the_Daily_Lot_s_screens()
        {
            Navigator navigator = Started();
            navigator.ShowDaily();
            AssertTheLevelsMovesDoNothing(navigator);
            navigator.PlayDaily();
            AssertTheLevelsMovesDoNothing(navigator);

            Assert.Empty(_told);
        }

        [Fact]
        public void Nothing_helps_the_player_in_a_try_and_a_level_after_it_has_its_help_again()
        {
            Navigator navigator = Started();
            Begun(navigator);

            Assert.False(navigator.HasInsight);
            Assert.False(navigator.CanPlayAgain);
            Assert.False(navigator.CanConcede);

            navigator.LeaveTheTry();
            navigator.LeaveDaily();
            navigator.Play();

            Assert.True(navigator.HasInsight);
            Assert.True(navigator.CanPlayAgain);
            Assert.True(navigator.CanConcede);
        }

        [Fact]
        public void A_level_has_no_try_to_leave_or_give_up()
        {
            Navigator navigator = Started();
            navigator.Play();
            AppScreen level = navigator.Screen;

            navigator.ShowDaily();
            navigator.PlayDaily();
            navigator.LeaveTheTry();
            navigator.LeaveDaily();

            Assert.Same(level, navigator.Screen);
            Assert.False(navigator.GiveUpTheTry());
            Assert.False(navigator.AsksBeforeLeaving.HasValue);
        }

        [Fact]
        public void Each_day_solved_earns_one_Insight_charge_on_whichever_try()
        {
            var insight = MemoryInsightBooks.WithCharges(0);
            Navigator navigator = Started(Desks.None.With(new InsightDesk(insight)));
            GameSession firstOfToday = Begun(navigator);
            bool inTheTry = navigator.HasInsight;
            LotPlays.WinWith(StarRating.One, firstOfToday);
            int solved = navigator.InsightCharges.Or(-1);
            navigator.LeaveTheTry();
            navigator.PlayDaily();
            LotPlays.WinAtPar(SessionInPlay(navigator));
            int solvedBetter = navigator.InsightCharges.Or(-1);
            navigator.LeaveTheTry();
            TurnTheDay(1);
            navigator.LeaveDaily();
            LotPlays.Lose(Begun(navigator));
            navigator.LeaveTheTry();
            navigator.PlayDaily();
            LotPlays.WinAtPar(SessionInPlay(navigator));

            Assert.Equal((false, 1, 1, 2), (inTheTry, solved, solvedBetter, navigator.InsightCharges.Or(-1)));
        }

        [Fact]
        public void A_day_solved_before_Insight_is_taught_earns_no_charge()
        {
            var insight = new MemoryInsightBooks();
            Navigator navigator = Started(Desks.None.With(new InsightDesk(insight)));

            LotPlays.WinAtPar(Begun(navigator));

            Assert.False(navigator.InsightCharges.HasValue);
            Assert.Empty(insight.Written);
        }

        private static void AssertTheLevelsMovesDoNothing(Navigator navigator)
        {
            AppScreen before = navigator.Screen;

            navigator.BackToList();
            navigator.ShowLevelList();
            navigator.ShowHome();
            navigator.Play();
            navigator.Play(new LevelNumber(1));
            navigator.Again();
            navigator.EnterCode("K7Q2MU");

            Assert.False(navigator.Next().HasValue);
            Assert.False(navigator.Concede());
            Assert.False(navigator.CanUseInsight);
            Assert.False(navigator.UseInsight(new PieceId(0)));
            Assert.False(navigator.FailShown.HasValue);
            Assert.Same(before, navigator.Screen);
        }

        /// <summary>The navigator of a game just started, over the books and the saves kept so far.</summary>
        private Navigator Started() => Started(Desks.None);

        /// <summary>The same, of a game with these desks beside the Daily Lot's.</summary>
        private Navigator Started(Desks others)
        {
            var desk = new DailyDesk(_books, _server, () => new UtcInstant(_phone.ToUnixTimeSeconds()), new ManualClock(0));
            return new Navigator(
                _saves,
                new RecordingCatalogues().Load,
                TestOwner,
                new ManualClock(0),
                new RecordingAttemptLog(_told),
                new RecordingOfferBook(_told),
                new LaterAnalyst(),
                others.With(desk))
            {
                ScreenUpdated = () => _changes++,
            };
        }

        /// <summary>The session of the try that begins from the owner's home.</summary>
        private static GameSession Begun(Navigator navigator)
        {
            navigator.ShowDaily();
            navigator.PlayDaily();
            return SessionInPlay(navigator);
        }

        private static GameSession SessionInPlay(Navigator navigator) =>
            navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new XunitException("No lot is in play.");

        /// <summary>What the day's page is told of the streak, on a visit from the home and back.</summary>
        private static StreakSwitch StreakOnThePage(Navigator navigator)
        {
            navigator.ShowDaily();
            StreakSwitch streak = Assert.IsType<AppScreen.Daily>(navigator.Screen).Page.Streak;
            navigator.LeaveDaily();
            return streak;
        }

        private static DailyPage Ticket(Navigator navigator) =>
            Assert.IsType<AppScreen.Home>(navigator.Screen).DailyTicket.TryGet(out DailyPage? ticket) ? ticket : throw new XunitException("Home has no ticket.");

        private void TurnTheDay(int days)
        {
            _server.Now = _server.Now.AddDays(days);
            _phone = _phone.AddDays(days);
        }

        private static TestSave OwnerAfterLevel20() =>
            TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three);

        private static UtcDay Day(string key) => DailyLevel.DayOf(key).TryGet(out UtcDay day) ? day : throw new XunitException(key + " is no day.");
    }
}
