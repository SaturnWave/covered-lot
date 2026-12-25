using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Rules;
using SharedClient;
using Xunit;
using Xunit.Sdk;
using DailyFigures = CoveredLot.Core.Daily.DailyFigures;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's Daily Lot on the phone (Q182), against the module's own code in memory. The server is asked for a lot only
    /// when the player wants to play it; the first try counts, goes on from where it was left, also after a new start of the
    /// game, and its record reaches the server whenever the phone is online in time; a later try can still solve the day.
    /// The day pays 10 gold for each star of its best try, whichever it was (Q227). A total of 7, 30, 100 or 365 days solved
    /// pays its gold at the solve that reaches it. The player can turn their streak off, which changes what they see and
    /// nothing else.
    /// </summary>
    public sealed class DailyDeskTests
    {
        private const string TodayKey = "2026-12-17";
        private const string TomorrowKey = "2026-12-18";
        private const string AfterTomorrowKey = "2026-12-19";

        private static readonly UtcDay Yesterday = Day("2026-12-16");
        private static readonly UtcDay Today = Day(TodayKey);
        private static readonly UtcDay Tomorrow = Day(TomorrowKey);

        private static readonly DateTimeOffset Noon = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

        /// <summary>The vehicle of each move in a kept book, whose text escapes the quotes of the record it holds.</summary>
        private static readonly Regex VehiclesMoved = new("piece\\\\\":[0-9]+", RegexOptions.CultureInvariant);

        private static readonly PoolBoard TodaysBoard = PoolBoards.WithACover();

        private readonly ModuleDailyServer _server = new(Noon);
        private readonly MemoryDailyBooks _books = new();
        private readonly List<int> _earned = new();

        /// <summary>What the phone's clock reads; the server's is the server's own.</summary>
        private DateTimeOffset _phone = Noon;

        private int _changes;

        /// <summary>How often the desk said that a day is solved.</summary>
        private int _daysSolved;

        public DailyDeskTests()
        {
            _server.Pool(TodayKey, TodaysBoard);
            _server.Pool(TomorrowKey, PoolBoards.Board(1));
        }

        [Fact]
        public void A_player_comes_to_know_the_Daily_Lot_on_its_page_for_good()
        {
            DailyDesk desk = Desk();
            bool knownBefore = desk.IsKnown;
            bool newBefore = desk.PageOf(Today).IsNew;

            desk.PageShown(Today);

            Assert.False(knownBefore);
            Assert.True(newBefore);
            Assert.True(desk.IsKnown);
            Assert.False(desk.PageOf(Today).IsNew);
            Assert.True(Desk().IsKnown);
            Assert.False(Desk().PageOf(Today).IsNew);
        }

        [Fact]
        public void The_server_is_asked_for_the_lot_only_when_the_player_wants_to_play_it()
        {
            DailyDesk desk = Desk();

            desk.PageShown(Today);
            desk.SendWaiting();
            Assert.False(desk.Begin(Today).HasValue);
            Assert.IsType<DailyStanding.NotPlayed>(desk.PageOf(Today).Standing);
            Assert.Empty(_server.Calls);
            DailyAsk asked = AskForToday(desk);

            Assert.Equal(Today, Assert.IsType<DailyAsk.Open>(asked).Day);
            Assert.Equal(new[] { "GetDaily" }, _server.Calls);
            Assert.IsType<DailyStanding.Open>(desk.PageOf(Today).Standing);
            DailyPlay play = Begun(desk, Today);
            Assert.True(play.Counts);
            Assert.Equal(TodaysBoard.Text, play.Lot.Board.Text);
            Assert.Equal(Today, play.Lot.Day);
            Assert.Equal(0, play.Session.MovesMade.Value);
        }

        [Fact]
        public void A_first_try_that_solves_the_lot_at_par_pays_30_gold_and_the_server_counts_it()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            DailyPlay play = Begun(desk, Today);

            LotPlays.WinAtPar(play.Session);
            desk.Leave();
            desk.SendWaiting();

            DailyPage page = desk.PageOf(Today);
            DailyStanding.Played played = Assert.IsType<DailyStanding.Played>(page.Standing);
            Assert.Equal(DailyEnd.Won, played.Result.End);
            Assert.Equal(played.Result.Par.Bays, played.Result.Peak.Bays);
            Assert.Equal(play.Lot.Entry.Level.Bays, played.Bays);
            Assert.False(played.BestLater.HasValue);
            Assert.Same(played.Result, played.Best);
            DailyTally tally = Assert.IsType<DailyFigures.Given>(played.Figures).Tally;
            Assert.Equal((1, 1, 0, 0), (tally.Opened, tally.Won, tally.Failed, tally.Conceded));
            Assert.Equal(DailyMark.SolvedForThreePoints, page.Mark);
            Assert.Equal((1, 1, 1), (page.Counts.Solved, page.Counts.Running, page.Counts.Best));
            Assert.Equal(new[] { 30 }, _earned);
            Assert.Equal(new[] { "GetDaily", "SubmitDaily" }, _server.Calls);
            Assert.Equal(1, _changes);
            Assert.Equal(1, _daysSolved);
        }

        [Theory]
        [InlineData(StarRating.Three, 30)]
        [InlineData(StarRating.Two, 20)]
        [InlineData(StarRating.One, 10)]
        public void A_solve_pays_10_gold_for_each_star_on_the_first_try_and_on_a_later_one(StarRating stars, int gold)
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.WinWith(stars, Begun(desk, Today).Session);
            int[] paidForTheFirst = _earned.ToArray();
            TurnTheDay(1);
            _ = AskForToday(desk);
            LotPlays.Lose(Begun(desk, Tomorrow).Session);
            _earned.Clear();

            LotPlays.WinWith(stars, Begun(desk, Tomorrow).Session);

            Assert.Equal(new[] { gold }, paidForTheFirst);
            Assert.Equal(new[] { gold }, _earned);
            Assert.Equal(Option.Some(stars), Assert.IsType<DailyStanding.Played>(desk.PageOf(Tomorrow).Standing).Best.Stars);
        }

        [Fact]
        public void A_first_try_that_fails_pays_nothing_and_a_later_one_that_solves_the_lot_counts_the_day_for_the_streak_alone()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.Lose(Begun(desk, Today).Session);
            DailyPage failed = desk.PageOf(Today);
            int paidForTheFail = _earned.Count;

            DailyPlay later = Begun(desk, Today);
            LotPlays.WinAtPar(later.Session);

            DailyPage solved = desk.PageOf(Today);
            Assert.Equal(DailyMark.NotSolved, failed.Mark);
            Assert.Equal(0, failed.Counts.Solved);
            Assert.Equal(0, paidForTheFail);
            Assert.False(later.Counts);
            Assert.Equal(DailyMark.SolvedLater, solved.Mark);
            Assert.Equal(1, solved.Counts.Solved);
            DailyStanding.Played played = Assert.IsType<DailyStanding.Played>(solved.Standing);
            Assert.Equal(DailyEnd.Failed, played.Result.End);
            Assert.Equal(played.Result.Par.Bays, Held(played.BestLater).Peak.Bays);
            Assert.Equal(1, Assert.IsType<DailyFigures.Given>(played.Figures).Tally.Failed);
            Assert.Equal(new[] { 30 }, _earned);
            Assert.Equal(1, _daysSolved);
            Assert.Equal(new[] { "GetDaily", "SubmitDaily" }, _server.Calls);
        }

        [Fact]
        public void A_later_try_that_fails_too_leaves_the_day_not_solved_and_pays_nothing()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.Lose(Begun(desk, Today).Session);

            LotPlays.Lose(Begun(desk, Today).Session);

            DailyPage page = desk.PageOf(Today);
            Assert.Equal(DailyMark.NotSolved, page.Mark);
            Assert.Equal(0, page.Counts.Solved);
            Assert.False(Assert.IsType<DailyStanding.Played>(page.Standing).BestLater.HasValue);
            Assert.Empty(_earned);
            Assert.Equal(0, _daysSolved);
        }

        /// <summary>However often the lot is tried, the day pays 30 gold at the most, and each star once.</summary>
        [Fact]
        public void A_later_try_pays_only_for_the_stars_it_adds_to_the_best_before_it()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            var paid = new List<int>();
            var best = new List<StarRating>();
            StarRating[] tries = { StarRating.One, StarRating.One, StarRating.Two, StarRating.One, StarRating.Three, StarRating.Two, StarRating.Three };

            foreach (StarRating stars in tries)
            {
                _earned.Clear();
                LotPlays.WinWith(stars, Begun(desk, Today).Session);
                paid.Add(_earned.Sum());
                best.Add(Held(Assert.IsType<DailyStanding.Played>(desk.PageOf(Today).Standing).Best.Stars));
            }

            Assert.Equal(new[] { 10, 0, 10, 0, 10, 0, 0 }, paid);
            Assert.Equal(new[] { StarRating.One, StarRating.One, StarRating.Two, StarRating.Two, StarRating.Three, StarRating.Three, StarRating.Three }, best);
            Assert.Equal(StarRating.One, Held(Assert.IsType<DailyStanding.Played>(desk.PageOf(Today).Standing).Result.Stars));
            Assert.Equal(DailyMark.SolvedForOnePoint, desk.PageOf(Today).Mark);
            Assert.Equal(1, _daysSolved);
        }

        [Fact]
        public void What_a_later_try_earned_is_not_paid_again_after_a_new_start_of_the_game()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.Lose(Begun(desk, Today).Session);
            LotPlays.WinWith(StarRating.Two, Begun(desk, Today).Session);
            _earned.Clear();
            DailyDesk startedAgain = Desk();

            LotPlays.WinWith(StarRating.Two, Begun(startedAgain, Today).Session);
            int[] forAsMany = _earned.ToArray();
            LotPlays.WinAtPar(Begun(startedAgain, Today).Session);

            Assert.Empty(forAsMany);
            Assert.Equal(new[] { 10 }, _earned);
            Assert.Equal(1, _daysSolved);
        }

        [Fact]
        public void A_later_try_that_ends_after_midnight_pays_its_own_day()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.Lose(Begun(desk, Today).Session);
            GameSession later = Begun(desk, Today).Session;
            TurnTheDay(1);

            LotPlays.WinAtPar(later);

            Assert.Equal(new[] { 30 }, _earned);
            Assert.Equal(1, _daysSolved);
            Assert.Equal(DailyMark.SolvedLater, desk.PageOf(Today).Mark);
            Assert.Equal(DailyMark.NotPlayed, desk.PageOf(Tomorrow).Mark);
        }

        [Fact]
        public void A_new_day_s_lot_pays_all_its_stars_whatever_the_day_before_paid()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.Lose(Begun(desk, Today).Session);
            LotPlays.WinAtPar(Begun(desk, Today).Session);
            TurnTheDay(1);
            _ = AskForToday(desk);
            DailyStanding atFirst = desk.PageOf(Tomorrow).Standing;
            _earned.Clear();

            LotPlays.WinWith(StarRating.One, Begun(desk, Tomorrow).Session);
            LotPlays.WinWith(StarRating.Two, Begun(desk, Tomorrow).Session);

            Assert.IsType<DailyStanding.Open>(atFirst);
            Assert.Equal(new[] { 10, 10 }, _earned);
            Assert.Equal(2, _daysSolved);
        }

        [Fact]
        public void What_a_later_try_earned_stays_when_the_server_counts_the_first()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            _server.IsOffline = true;
            LotPlays.WinWith(StarRating.One, Begun(desk, Today).Session);
            LotPlays.WinWith(StarRating.Two, Begun(desk, Today).Session);
            _server.IsOffline = false;

            desk.SendWaiting();

            DailyStanding.Played played = Assert.IsType<DailyStanding.Played>(desk.PageOf(Today).Standing);
            Assert.IsType<DailyFigures.Given>(played.Figures);
            Assert.Equal((StarRating.One, StarRating.Two), (Held(played.Result.Stars), Held(played.Best.Stars)));
            _earned.Clear();
            LotPlays.WinAtPar(Begun(desk, Today).Session);
            Assert.Equal(new[] { 10 }, _earned);
        }

        /// <summary>The day before's record waited behind this one's lot, and goes out once the player is online again.</summary>
        [Fact]
        public void What_a_later_try_earned_stays_when_the_page_is_shown_the_streak_turned_off_and_an_earlier_record_sent()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession theDayBefore = Begun(desk, Today).Session;
            _server.IsOffline = true;
            LotPlays.WinAtPar(theDayBefore);
            TurnTheDay(1);
            _server.IsOffline = false;
            _ = AskForToday(desk);
            _server.IsOffline = true;
            LotPlays.Lose(Begun(desk, Tomorrow).Session);
            LotPlays.WinWith(StarRating.Two, Begun(desk, Tomorrow).Session);
            string waiting = Kept();

            desk.PageShown(Tomorrow);
            StarRating onceShown = BestKept(Tomorrow);
            desk.SwitchStreak(StreakSwitch.Off);
            StarRating onceTurnedOff = BestKept(Tomorrow);
            _server.IsOffline = false;
            desk.SendWaiting();

            Assert.Contains("unsent", waiting, StringComparison.Ordinal);
            Assert.DoesNotContain("unsent", Kept(), StringComparison.Ordinal);
            Assert.Equal((StarRating.Two, StarRating.Two, StarRating.Two), (onceShown, onceTurnedOff, BestKept(Tomorrow)));
        }

        /// <summary>The player has two phones: the first try that counts was made on the other one, and this one's later try is no better than it.</summary>
        [Fact]
        public void A_first_try_counted_from_another_phone_leaves_no_later_one_that_it_beats()
        {
            DailyDesk here = Desk();
            _ = AskForToday(here);
            DailyDesk there = AnotherPhone();
            _ = AskForToday(there);
            LotPlays.WinAtPar(Begun(there, Today).Session);
            _server.IsOffline = true;
            LotPlays.Lose(Begun(here, Today).Session);
            LotPlays.WinWith(StarRating.Two, Begun(here, Today).Session);
            _server.IsOffline = false;

            here.SendWaiting();

            DailyStanding.Played played = Assert.IsType<DailyStanding.Played>(Desk().PageOf(Today).Standing);
            Assert.Equal(StarRating.Three, Held(played.Result.Stars));
            Assert.False(played.BestLater.HasValue);
        }

        /// <summary>
        /// The next day's lot came while the player was in a later try at the day before's. That day had not been solved, so it
        /// had paid nothing yet.
        /// </summary>
        [Fact]
        public void A_later_try_that_solves_its_day_once_the_next_day_s_lot_has_come_pays_its_stars_and_leaves_that_lot_alone()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.Lose(Begun(desk, Today).Session);
            GameSession later = Begun(desk, Today).Session;
            TurnTheDay(1);
            _ = AskForToday(desk);

            LotPlays.WinAtPar(later);

            Assert.Equal(new[] { 30 }, _earned);
            Assert.Equal(1, _daysSolved);
            Assert.Equal(DailyMark.SolvedLater, desk.PageOf(Today).Mark);
            Assert.IsType<DailyStanding.Open>(desk.PageOf(Tomorrow).Standing);
            Assert.DoesNotContain("laterPeak", Kept(), StringComparison.Ordinal);
        }

        /// <summary>The same on a day solved before: the phone keeps no more what that day has paid, so it pays nothing, rather than a star twice.</summary>
        [Fact]
        public void A_better_later_try_once_the_next_day_s_lot_has_come_pays_no_star_more()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.WinWith(StarRating.One, Begun(desk, Today).Session);
            GameSession later = Begun(desk, Today).Session;
            TurnTheDay(1);
            _ = AskForToday(desk);

            LotPlays.WinAtPar(later);

            Assert.Equal((10, 1), (Assert.Single(_earned), _daysSolved));
            Assert.Equal(DailyMark.SolvedForOnePoint, desk.PageOf(Today).Mark);
        }

        /// <summary>The next day's first try has failed on the player's other phone, so a win would do better than it, but this one is at the lot before.</summary>
        [Fact]
        public void A_later_try_at_the_lot_before_is_not_taken_for_one_at_the_newest()
        {
            DailyDesk here = Desk();
            _ = AskForToday(here);
            LotPlays.Lose(Begun(here, Today).Session);
            GameSession later = Begun(here, Today).Session;
            TurnTheDay(1);
            DailyDesk there = AnotherPhone();
            _ = AskForToday(there);
            LotPlays.Lose(Begun(there, Tomorrow).Session);
            _ = AskForToday(here);

            LotPlays.WinAtPar(later);

            DailyStanding.Played newest = Assert.IsType<DailyStanding.Played>(here.PageOf(Tomorrow).Standing);
            Assert.Equal(DailyEnd.Failed, newest.Result.End);
            Assert.False(newest.BestLater.HasValue);
            Assert.Equal(DailyMark.SolvedLater, here.PageOf(Today).Mark);
            Assert.Equal(new[] { 30 }, _earned);
        }

        [Fact]
        public void A_later_try_after_a_win_at_par_changes_nothing_however_it_goes()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.WinAtPar(Begun(desk, Today).Session);
            Option<string> kept = _books.Kept;

            LotPlays.Lose(Begun(desk, Today).Session);
            DailyMark afterALoss = desk.PageOf(Today).Mark;
            LotPlays.WinAtPar(Begun(desk, Today).Session);

            Assert.Equal(DailyMark.SolvedForThreePoints, afterALoss);
            Assert.Equal(DailyMark.SolvedForThreePoints, desk.PageOf(Today).Mark);
            Assert.Equal(kept, _books.Kept);
            Assert.Equal(new[] { 30 }, _earned);
            Assert.Equal(1, _daysSolved);
        }

        [Fact]
        public void A_try_left_goes_on_from_where_it_was_even_after_a_new_start_of_the_game_offline()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            DailyPlay before = Begun(desk, Today);
            LotPlays.PlayTheFirst(2, before.Session);
            (PieceId piece, ColourId colour) = Marked(before.Session);
            desk.Leave();
            _server.IsOffline = true;
            DailyDesk startedAgain = Desk();

            DailyPlay after = Begun(startedAgain, Today);
            int moves = after.Session.MovesMade.Value;
            LotPlays.WinAtPar(after.Session);

            Assert.IsType<DailyStanding.Open>(desk.PageOf(Today).Standing);
            Assert.True(after.Counts);
            Assert.Equal(2, moves);
            Assert.Equal(new[] { colour }, after.Session.MarksOn(piece).Colours);
            Assert.Equal(new[] { 30 }, _earned);
            _server.IsOffline = false;
            startedAgain.SendWaiting();
            DailyStanding.Played played = Assert.IsType<DailyStanding.Played>(startedAgain.PageOf(Today).Standing);
            Assert.Equal(1, Assert.IsType<DailyFigures.Given>(played.Figures).Tally.Won);
        }

        [Fact]
        public void A_first_try_in_play_is_kept_as_it_stands_and_a_later_one_is_not()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession first = Begun(desk, Today).Session;
            LotPlays.PlayTheFirst(1, first);

            desk.KeepTheTry();
            int movesKept = Begun(Desk(), Today).Session.MovesMade.Value;
            LotPlays.WinAtPar(first);
            int writes = _books.Writes;
            desk.KeepTheTry();
            LotPlays.PlayTheFirst(1, Begun(desk, Today).Session);
            desk.KeepTheTry();
            desk.Leave();

            Assert.Equal(1, movesKept);
            Assert.Equal(writes, _books.Writes);
            Assert.Equal(0, Begun(desk, Today).Session.MovesMade.Value);
        }

        /// <summary>The Client asks each frame that the lot lies still.</summary>
        [Fact]
        public void A_first_try_is_kept_once_after_each_move_and_a_later_one_is_not()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession first = Begun(desk, Today).Session;
            int writes = _books.Writes;

            desk.KeepTheMoves();
            int beforeAMove = _books.Writes - writes;
            LotPlays.PlayTheFirst(1, first);
            desk.KeepTheMoves();
            desk.KeepTheMoves();
            int afterOne = _books.Writes - writes;
            int movesKept = Begun(Desk(), Today).Session.MovesMade.Value;
            GameSession goesOn = Begun(desk, Today).Session;
            desk.KeepTheMoves();
            int onceItGoesOn = _books.Writes - writes;
            LotPlays.WinAtPar(goesOn);
            writes = _books.Writes;
            LotPlays.PlayTheFirst(1, Begun(desk, Today).Session);
            desk.KeepTheMoves();

            Assert.Equal((0, 1, 1), (beforeAMove, afterOne, onceItGoesOn));
            Assert.Equal(1, movesKept);
            Assert.Equal(writes, _books.Writes);
        }

        [Fact]
        public void A_kept_try_that_its_lot_cannot_go_on_from_begins_again()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.PlayTheFirst(2, Begun(desk, Today).Session);
            desk.Leave();
            MatchCollection moves = VehiclesMoved.Matches(Kept());

            // The first vehicle leaves twice, which no lot allows.
            _books.Kept = Option.Some(VehiclesMoved.Replace(Kept(), moves[0].Value));
            DailyPlay again = Begun(Desk(), Today);

            Assert.Equal(2, moves.Select(move => move.Value).Distinct().Count());
            Assert.True(again.Counts);
            Assert.Equal(0, again.Session.MovesMade.Value);
        }

        [Fact]
        public void Offline_the_result_stands_and_its_record_is_sent_when_the_player_next_comes_by()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession session = Begun(desk, Today).Session;
            _server.IsOffline = true;

            LotPlays.WinAtPar(session);
            desk.PageShown(Today);
            DailyStanding.Played waiting = Assert.IsType<DailyStanding.Played>(desk.PageOf(Today).Standing);
            int changesOffline = _changes;
            _server.IsOffline = false;
            desk.PageShown(Today);

            Assert.IsType<DailyFigures.Awaited>(waiting.Figures);
            Assert.Equal(DailyEnd.Won, waiting.Result.End);
            Assert.Equal(new[] { 30 }, _earned);
            Assert.Equal(0, changesOffline);
            Assert.Equal(1, _changes);
            Assert.Equal(1, Tally(desk, Today).Won);
        }

        [Fact]
        public void A_record_whose_answer_was_lost_is_settled_by_asking_for_the_lot_again()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession session = Begun(desk, Today).Session;
            _server.LosesAnswers = true;
            LotPlays.WinAtPar(session);
            _server.LosesAnswers = false;

            desk.SendWaiting();

            Assert.Equal(new[] { "GetDaily", "SubmitDaily", "SubmitDaily", ModuleDailyServer.Look }, _server.Calls);
            DailyTally tally = Tally(desk, Today);
            Assert.Equal((1, 1), (tally.Opened, tally.Won));
            Assert.Equal(1, _changes);
            Assert.Equal(new[] { 30 }, _earned);
        }

        [Fact]
        public void One_record_is_on_its_way_at_a_time()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession session = Begun(desk, Today).Session;
            _server.HoldsAnswers = true;

            LotPlays.WinAtPar(session);
            desk.SendWaiting();
            desk.SendWaiting();
            string[] callsWhileWaiting = _server.Calls.ToArray();
            _server.LetOneAnswerCome();

            Assert.Equal(new[] { "GetDaily", "SubmitDaily" }, callsWhileWaiting);
            Assert.Equal(1, Tally(desk, Today).Won);
        }

        [Fact]
        public void Yesterday_s_record_waits_on_behind_today_s_lot_and_is_sent_with_the_day_still_open_at_the_server()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession session = Begun(desk, Today).Session;
            _server.IsOffline = true;
            LotPlays.WinAtPar(session);
            TurnTheDay(1);
            _server.IsOffline = false;

            DailyAsk asked = AskForToday(desk);
            string[] callsBeforeSending = _server.Calls.ToArray();
            desk.SendWaiting();
            desk.SendWaiting();

            Assert.Equal(Tomorrow, Assert.IsType<DailyAsk.Open>(asked).Day);
            Assert.Equal(new[] { "GetDaily", "SubmitDaily", "GetDaily" }, callsBeforeSending);
            Assert.Equal(new[] { "GetDaily", "SubmitDaily", "GetDaily", "SubmitDaily" }, _server.Calls);
            Assert.DoesNotContain("unsent", Kept(), StringComparison.Ordinal);
            Assert.IsType<DailyStanding.Open>(desk.PageOf(Tomorrow).Standing);
            Assert.Equal(DailyMark.SolvedForThreePoints, desk.PageOf(Tomorrow).Row[0].Mark);
        }

        [Fact]
        public void Two_records_that_wait_are_sent_the_earlier_day_s_first()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession first = Begun(desk, Today).Session;
            _server.IsOffline = true;
            LotPlays.WinAtPar(first);
            TurnTheDay(1);
            _server.IsOffline = false;
            _ = AskForToday(desk);
            GameSession second = Begun(desk, Tomorrow).Session;
            _server.IsOffline = true;
            LotPlays.Lose(second);
            string kept = Kept();
            _server.IsOffline = false;

            desk.SendWaiting();

            Assert.Contains("unsent", kept, StringComparison.Ordinal);
            Assert.DoesNotContain("unsent", Kept(), StringComparison.Ordinal);
            Assert.Equal(1, Tally(desk, Tomorrow).Failed);
            Assert.Equal(new[] { 30 }, _earned);
        }

        [Fact]
        public void A_record_the_server_takes_no_more_is_not_sent_again_and_its_result_stands_on_the_phone()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession session = Begun(desk, Today).Session;
            _server.IsOffline = true;
            LotPlays.WinAtPar(session);
            _server.Now = Noon.AddDays(2);
            _server.IsOffline = false;

            desk.SendWaiting();
            int calls = _server.Calls.Count;
            desk.SendWaiting();

            DailyStanding.Played played = Assert.IsType<DailyStanding.Played>(desk.PageOf(Today).Standing);
            Assert.IsType<DailyFigures.Refused>(played.Figures);
            Assert.Equal(DailyEnd.Won, played.Result.End);
            Assert.Equal(1, desk.PageOf(Today).Counts.Solved);
            Assert.Equal(calls, _server.Calls.Count);
            Assert.IsType<DailyFigures.Refused>(Assert.IsType<DailyStanding.Played>(Desk().PageOf(Today).Standing).Figures);
        }

        [Fact]
        public void A_try_still_open_when_the_next_day_s_lot_comes_is_over_with_its_day()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.PlayTheFirst(1, Begun(desk, Today).Session);
            desk.Leave();
            TurnTheDay(1);

            DailyPage nextDay = desk.PageOf(Tomorrow);
            _ = AskForToday(desk);

            Assert.IsType<DailyStanding.NotPlayed>(nextDay.Standing);
            Assert.IsType<DailyStanding.Open>(desk.PageOf(Tomorrow).Standing);
            Assert.False(desk.Begin(Today).HasValue);
            Assert.Equal(DailyMark.NotPlayed, desk.PageOf(Today).Mark);
            Assert.DoesNotContain("unsent", Kept(), StringComparison.Ordinal);
        }

        [Fact]
        public void Giving_the_first_try_up_ends_it_not_solved_and_the_server_counts_it_so()
        {
            DailyDesk desk = Desk();
            bool beforeAnyTry = desk.GiveUp();
            _ = AskForToday(desk);
            LotPlays.PlayTheFirst(1, Begun(desk, Today).Session);

            bool givenUp = desk.GiveUp();
            bool twice = desk.GiveUp();
            GameSession later = Begun(desk, Today).Session;
            bool laterGivenUp = desk.GiveUp();

            Assert.False(beforeAnyTry);
            Assert.True(givenUp);
            Assert.False(twice);
            Assert.False(laterGivenUp);
            Assert.False(later.Conceded);
            DailyPage page = desk.PageOf(Today);
            Assert.Equal(DailyEnd.Conceded, Assert.IsType<DailyStanding.Played>(page.Standing).Result.End);
            Assert.Equal(DailyMark.NotSolved, page.Mark);
            Assert.Equal(1, Tally(desk, Today).Conceded);
            Assert.Empty(_earned);
        }

        [Fact]
        public void A_try_the_player_has_left_is_the_desk_s_no_more()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession left = Begun(desk, Today).Session;
            desk.Leave();

            LotPlays.WinAtPar(left);

            Assert.IsType<DailyStanding.Open>(desk.PageOf(Today).Standing);
            Assert.Empty(_earned);
        }

        /// <summary>
        /// The player solved the lot on another phone of theirs, or this one has lost its book: it cannot tell the two apart. The
        /// day's gold is theirs here too, and Insight's charge was the first phone's to give.
        /// </summary>
        [Fact]
        public void A_phone_that_hears_from_the_server_of_a_day_solved_pays_its_stars_once()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.WinAtPar(Begun(desk, Today).Session);
            _books.Kept = Option.None<string>();
            _earned.Clear();
            DailyDesk newPhone = Desk();

            DailyAsk asked = AskForToday(newPhone);
            _ = AskForToday(newPhone);

            Assert.Equal(Today, Assert.IsType<DailyAsk.Played>(asked).Day);
            DailyPage page = newPhone.PageOf(Today);
            Assert.Equal(DailyMark.SolvedForThreePoints, page.Mark);
            Assert.Equal(1, Tally(newPhone, Today).Won);
            Assert.False(Begun(newPhone, Today).Counts);
            Assert.Equal((30, 1), (Assert.Single(_earned), _daysSolved));
        }

        [Fact]
        public void The_phone_s_own_open_try_stays_when_the_server_says_the_lot_is_open()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.PlayTheFirst(2, Begun(desk, Today).Session);
            desk.Leave();

            DailyAsk again = AskForToday(desk);

            Assert.IsType<DailyAsk.Open>(again);
            Assert.Equal(2, Begun(desk, Today).Session.MovesMade.Value);
        }

        /// <summary>The phone's clock was a day ahead, so it asked for a lot whose first try its own player has ended already.</summary>
        [Fact]
        public void A_lot_open_at_the_server_whose_first_try_has_ended_on_the_phone_is_played()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession session = Begun(desk, Today).Session;
            _server.IsOffline = true;
            LotPlays.WinAtPar(session);
            _server.IsOffline = false;

            DailyAsk asked = AskForToday(desk);

            Assert.Equal(Today, Assert.IsType<DailyAsk.Played>(asked).Day);
            Assert.Equal(DailyEnd.Won, Assert.IsType<DailyStanding.Played>(desk.PageOf(Today).Standing).Result.End);
        }

        [Fact]
        public void Without_an_answer_or_without_a_lot_the_day_stays_not_played()
        {
            DailyDesk desk = Desk();
            _server.IsOffline = true;
            DailyAsk offline = AskForToday(desk);
            _server.IsOffline = false;
            TurnTheDay(2);
            DailyAsk withoutALot = AskForToday(desk);

            Assert.IsType<DailyAsk.NoAnswer>(offline);
            Assert.IsType<DailyAsk.NoLot>(withoutALot);
            Assert.IsType<DailyStanding.NotPlayed>(desk.PageOf(Today).Standing);
            Assert.IsType<DailyStanding.NotPlayed>(desk.PageOf(Day(AfterTomorrowKey)).Standing);
            Assert.Equal(0, _books.Writes);
        }

        [Fact]
        public void The_lot_s_day_is_the_server_s_when_the_phone_s_clock_is_a_day_behind()
        {
            _phone = Noon.AddDays(-1);
            DailyDesk desk = Desk();
            UtcDay before = desk.Today;

            DailyAsk asked = AskForToday(desk);

            Assert.Equal(Yesterday, before);
            Assert.Equal(Today, Assert.IsType<DailyAsk.Open>(asked).Day);
            Assert.Equal(Today, desk.Today);
        }

        [Fact]
        public void Everyone_s_figures_are_asked_for_again_when_the_player_comes_back_to_a_day_the_server_has_counted()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.WinAtPar(Begun(desk, Today).Session);
            DailyPage first = desk.PageOf(Today);
            PeakPar par = Assert.IsType<DailyStanding.Played>(first.Standing).Result.Par;
            _server.OthersPlayed(TodayKey, new DailyResult(DailyEnd.Failed, new Peak(par.Bays), par), new DailyResult(DailyEnd.Won, new Peak(par.Bays), par));
            _changes = 0;

            desk.PageShown(Today);

            Assert.Equal(new[] { "GetDaily", "SubmitDaily", ModuleDailyServer.Look }, _server.Calls);
            DailyTally tally = Tally(desk, Today);
            Assert.Equal((3, 2, 1), (tally.Opened, tally.Won, tally.Failed));
            Assert.Equal(1, _changes);
            Assert.Equal(new[] { 30 }, _earned);
        }

        [Fact]
        public void Asking_for_the_figures_as_the_server_s_day_turns_over_opens_no_try_of_the_next_day()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.WinAtPar(Begun(desk, Today).Session);
            desk.PageShown(Today);
            string kept = Kept();
            _changes = 0;
            _server.Now = _server.Now.AddDays(1);

            desk.PageShown(Today);

            Assert.Equal(ModuleDailyServer.Look, _server.Calls[^1]);
            Assert.True(DailyDay.Parse(TomorrowKey).TryGet(out DailyDay tomorrow));
            Assert.False(_server.Cloud.RecordOf(ModuleDailyServer.Player).On(tomorrow).HasValue);
            Assert.Equal(0, _server.Cloud.FiguresOn(tomorrow).Opened);
            Assert.Equal(kept, Kept());
            Assert.Equal(0, _changes);
        }

        [Fact]
        public void An_answer_for_the_next_day_says_nothing_about_this_one()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.WinAtPar(Begun(desk, Today).Session);
            string kept = Kept();
            _changes = 0;
            _server.Now = Noon.AddDays(1);

            desk.PageShown(Today);

            Assert.Equal(1, Tally(desk, Today).Won);
            Assert.Equal(0, _changes);
            Assert.Equal(kept.Replace("\"pageSeen\":false", "\"pageSeen\":true", StringComparison.Ordinal), Kept());
        }

        [Fact]
        public void The_seventh_day_solved_pays_its_reward_beside_the_win_s_gold()
        {
            _books.Kept = SixDaysSolvedUntil(Yesterday);
            DailyDesk desk = Desk();
            _ = AskForToday(desk);

            LotPlays.WinAtPar(Begun(desk, Today).Session);
            LotPlays.WinAtPar(Begun(desk, Today).Session);

            Assert.Equal(7, desk.PageOf(Today).Counts.Solved);
            Assert.Equal(new[] { 130 }, _earned);
        }

        [Fact]
        public void A_later_try_that_solves_the_seventh_day_pays_the_reward_too_and_once()
        {
            _books.Kept = SixDaysSolvedUntil(Yesterday);
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            LotPlays.Lose(Begun(desk, Today).Session);

            LotPlays.WinAtPar(Begun(desk, Today).Session);
            LotPlays.WinAtPar(Begun(desk, Today).Session);

            Assert.Equal(new[] { 130 }, _earned);
        }

        /// <summary>Two days, the first one's record sent on the second: every change the desk makes to its book comes after the switch.</summary>
        [Fact]
        public void A_streak_turned_off_stays_off_whatever_the_days_bring_and_after_a_new_start_of_the_game()
        {
            DailyDesk desk = Desk();
            desk.SwitchStreak(StreakSwitch.Off);
            var kept = new List<StreakSwitch>();
            desk.PageShown(Today);
            KeepWhatStands();
            _ = AskForToday(desk);
            KeepWhatStands();
            GameSession session = Begun(desk, Today).Session;
            _server.IsOffline = true;
            LotPlays.WinAtPar(session);
            KeepWhatStands();
            TurnTheDay(1);
            _server.IsOffline = false;
            _ = AskForToday(desk);
            KeepWhatStands();
            desk.SendWaiting();
            desk.SendWaiting();
            KeepWhatStands();

            Assert.Equal(Enumerable.Repeat(StreakSwitch.Off, 5), kept);
            Assert.Equal(StreakSwitch.Off, desk.PageOf(Tomorrow).Streak);
            Assert.Equal((1, 1, 1), (desk.PageOf(Tomorrow).Counts.Solved, desk.PageOf(Tomorrow).Counts.Running, desk.PageOf(Tomorrow).Counts.Best));
            Assert.Equal(new[] { 30 }, _earned);

            void KeepWhatStands() => kept.Add(Desk().Streak);
        }

        [Fact]
        public void Only_a_turn_of_the_streak_s_switch_writes_the_book()
        {
            DailyDesk desk = Desk();
            StreakSwitch first = desk.Streak;

            desk.SwitchStreak(StreakSwitch.On);
            int writesForNothing = _books.Writes;
            desk.SwitchStreak(StreakSwitch.Off);
            desk.SwitchStreak(StreakSwitch.Off);
            int writesForOff = _books.Writes;
            desk.SwitchStreak(StreakSwitch.On);

            Assert.Equal(StreakSwitch.On, first);
            Assert.Equal((0, 1, 2), (writesForNothing, writesForOff, _books.Writes));
            Assert.Equal(StreakSwitch.On, desk.Streak);
        }

        /// <summary>The book is kept before the gold is paid: whoever stops the game between the two never has it paid twice.</summary>
        [Fact]
        public void The_end_of_a_try_is_kept_before_its_gold_is_paid()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession session = Begun(desk, Today).Session;
            string keptWhenPaid = string.Empty;
            desk.Earned = _ => keptWhenPaid = Kept();

            LotPlays.WinAtPar(session);

            Assert.Contains("\"marks\":\"5\"", keptWhenPaid, StringComparison.Ordinal);
            Assert.Contains("\"end\":\"won\"", keptWhenPaid, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void No_try_at_the_Daily_Lot_takes_an_Insight_a_spare_or_a_rewind(int earlierTries)
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            for (int lost = 0; lost < earlierTries; lost++)
            {
                LotPlays.Lose(Begun(desk, Today).Session);
            }

            GameSession session = Begun(desk, Today).Session;
            PieceId covered = session.Entry.Level.Vehicles.First(vehicle => session.IsShownCovered(vehicle.Id)).Id;
            bool insight = session.UseInsight(covered);
            LotPlays.Lose(session);

            Assert.False(insight);
            Assert.False(session.TakeSpare());
            Assert.False(session.Rewind(new MoveCount(1)));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Once_the_online_data_is_deleted_an_ended_try_stays_on_the_phone_alone_and_the_server_hears_no_more_of_it(bool waited)
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession session = Begun(desk, Today).Session;
            _server.IsOffline = waited;
            LotPlays.WinWith(StarRating.One, session);
            LotPlays.WinWith(StarRating.Two, Begun(desk, Today).Session);
            _server.IsOffline = false;
            DailyStanding.Played before = Assert.IsType<DailyStanding.Played>(desk.PageOf(Today).Standing);
            _server.Calls.Clear();

            desk.OnlineDataDeleted();
            desk.SendWaiting();
            desk.PageShown(Today);

            Assert.False(before.Figures is DailyFigures.Deleted);
            Assert.All(new[] { desk, Desk() }, now =>
            {
                DailyStanding.Played played = Assert.IsType<DailyStanding.Played>(now.PageOf(Today).Standing);
                Assert.IsType<DailyFigures.Deleted>(played.Figures);
                Assert.Equal((DailyEnd.Won, before.Result.Peak, StarRating.Two), (played.Result.End, played.Result.Peak, Held(played.Best.Stars)));
                Assert.Equal(1, now.PageOf(Today).Counts.Solved);
                Assert.False(now.IsWaiting);
            });
            Assert.Empty(_server.Calls);

            LotPlays.WinAtPar(Begun(desk, Today).Session);
            Assert.Equal(new[] { 10, 10, 10 }, _earned);
            Assert.Empty(_server.Calls);
        }

        [Fact]
        public void Once_the_online_data_is_deleted_an_open_first_try_is_over_and_its_lot_is_served_anew()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession session = Begun(desk, Today).Session;
            LotPlays.PlayTheFirst(2, session);

            desk.OnlineDataDeleted();
            LotPlays.WinAtPar(session);
            desk.KeepTheTry();
            Option<DailyPlay> withoutItsLot = desk.Begin(Today);
            int earned = _earned.Count;
            DailyAsk asked = AskForToday(desk);

            Assert.False(withoutItsLot.HasValue);
            Assert.Equal(0, earned);
            Assert.IsType<DailyAsk.Open>(asked);
            Assert.Equal((0, true), (Begun(desk, Today).Session.MovesMade.Value, Begun(desk, Today).Counts));
        }

        [Fact]
        public void An_earlier_day_s_record_that_waits_goes_with_the_online_data()
        {
            DailyDesk desk = Desk();
            _ = AskForToday(desk);
            GameSession session = Begun(desk, Today).Session;
            _server.IsOffline = true;
            LotPlays.WinAtPar(session);
            _server.IsOffline = false;
            TurnTheDay(1);
            _ = AskForToday(desk);
            bool waited = desk.IsWaiting;
            _server.Calls.Clear();

            desk.OnlineDataDeleted();
            desk.SendWaiting();

            Assert.True(waited);
            Assert.False(desk.IsWaiting || Desk().IsWaiting);
            Assert.Empty(_server.Calls);
            Assert.Equal(1, desk.Counts.Solved);
        }

        [Fact]
        public void The_page_seen_and_the_streak_s_switch_outlast_the_online_data()
        {
            DailyDesk desk = Desk();
            desk.PageShown(Today);
            desk.SwitchStreak(StreakSwitch.Off);

            desk.OnlineDataDeleted();

            Assert.All(new[] { desk, Desk() }, now => Assert.Equal((true, StreakSwitch.Off, false), (now.IsKnown, now.Streak, now.PageOf(Today).IsNew)));
        }

        /// <summary>
        /// Android's backup brings the book to a new phone, and not the account's session (Q114): the server does not know who
        /// comes with it. What the phone itself counts goes on, the server cannot count the old account's try, and the next
        /// day's lot is the new account's like anyone's.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void On_a_new_phone_with_an_account_of_its_own_the_days_go_on_and_the_old_account_s_try_is_not_counted(bool endedOnTheOldPhone)
        {
            DailyDesk old = Desk();
            _ = AskForToday(old);
            GameSession begun = Begun(old, Today).Session;
            LotPlays.PlayTheFirst(1, begun);
            old.Leave();
            if (endedOnTheOldPhone)
            {
                _server.IsOffline = true;
                LotPlays.WinAtPar(Begun(old, Today).Session);
            }

            var withNoAccountYet = new ModuleDailyServer(Noon);
            withNoAccountYet.Pool(TodayKey, TodaysBoard);
            withNoAccountYet.Pool(TomorrowKey, PoolBoards.Board(1));
            DailyDesk desk = DeskAt(withNoAccountYet);
            if (!endedOnTheOldPhone)
            {
                DailyPlay goneOnWith = Begun(desk, Today);
                Assert.Equal((1, true), (goneOnWith.Session.MovesMade.Value, goneOnWith.Counts));
                LotPlays.WinAtPar(goneOnWith.Session);
            }

            desk.PageShown(Today);
            DailyStanding.Played today = Assert.IsType<DailyStanding.Played>(desk.PageOf(Today).Standing);
            Assert.IsType<DailyFigures.Refused>(today.Figures);
            Assert.Equal((DailyEnd.Won, 1), (today.Result.End, desk.Counts.Solved));
            Assert.Equal(new[] { 30 }, _earned);

            withNoAccountYet.Now = Noon.AddDays(1);
            _phone = Noon.AddDays(1);
            Assert.IsType<DailyAsk.Open>(AskForToday(desk));
            LotPlays.WinAtPar(Begun(desk, Tomorrow).Session);
            Assert.Equal((1, 2), (Tally(desk, Tomorrow).Won, desk.Counts.Solved));
        }

        private DailyDesk Desk() => DeskAt(_server);

        private DailyDesk DeskAt(ModuleDailyServer server) => new(_books, server, () => new UtcInstant(_phone.ToUnixTimeSeconds()), new ManualClock(0))
        {
            Earned = gold => _earned.Add(gold.Value),
            Changed = () => _changes++,
            DaySolved = () => _daysSolved++,
        };

        /// <summary>A second phone of the player's: the same server, and a book of its own.</summary>
        private DailyDesk AnotherPhone() => new(new MemoryDailyBooks(), _server, () => new UtcInstant(_phone.ToUnixTimeSeconds()), new ManualClock(0));

        /// <summary>The stars of the day's best try, as the kept book tells them after a new start of the game.</summary>
        private StarRating BestKept(UtcDay day) => Held(Assert.IsType<DailyStanding.Played>(Desk().PageOf(day).Standing).Best.Stars);

        /// <summary>The server's clock and the phone's go on by whole days.</summary>
        private void TurnTheDay(int days)
        {
            _server.Now = _server.Now.AddDays(days);
            _phone = _phone.AddDays(days);
        }

        private string Kept() => _books.Kept.TryGet(out string? text) ? text : throw new XunitException("No book is kept.");

        private static T Held<T>(Option<T> option)
            where T : notnull => option.TryGet(out T? value) ? value : throw new XunitException("There is none.");

        private static DailyAsk AskForToday(DailyDesk desk)
        {
            DailyAsk? answer = null;
            desk.AskForToday(ask => answer = ask);
            return answer ?? throw new XunitException("The desk gave no answer.");
        }

        private static DailyPlay Begun(DailyDesk desk, UtcDay day) =>
            desk.Begin(day).TryGet(out DailyPlay? play) ? play : throw new XunitException("The desk has no lot of the day.");

        private static DailyTally Tally(DailyDesk desk, UtcDay day) =>
            Assert.IsType<DailyFigures.Given>(Assert.IsType<DailyStanding.Played>(desk.PageOf(day).Standing).Figures).Tally;

        /// <summary>Marks the first covered vehicle of the session with the level's first colour.</summary>
        private static (PieceId Piece, ColourId Colour) Marked(GameSession session)
        {
            Vehicle covered = session.Entry.Level.Vehicles.First(vehicle => session.IsShownCovered(vehicle.Id));
            ColourId colour = session.Entry.Level.Vehicles[0].Colour;
            Assert.True(session.ToggleMark(covered.Id, colour));
            return (covered.Id, colour);
        }

        private static Option<string> SixDaysSolvedUntil(UtcDay last) => Option.Some(
            "{\"days\":{\"first\":\"" + DailyLevel.KeyOf(new UtcDay(last.Number - 5)) + "\",\"marks\":\"555555\"},"
            + "\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":true}");

        private static UtcDay Day(string key) => DailyLevel.DayOf(key).TryGet(out UtcDay day) ? day : throw new XunitException(key + " is no day.");
    }
}
