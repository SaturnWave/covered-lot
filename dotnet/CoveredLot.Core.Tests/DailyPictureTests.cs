using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.KeptDailyBooks;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the Daily Lot's page, its slips and the home's ticket say (docs/design-q198/STATES.md, "Daily Lot"): the date,
    /// the face of the day's ticket, everyone's first tries with their bars, the player's days with their holes and rewards,
    /// and the plates. Every string keeps the game's copy rules. The books are written as a phone would have kept them, since
    /// only the navigator makes screens.
    /// </summary>
    public sealed class DailyPictureTests
    {
        private static readonly DailyResult AtPar = Result(DailyEnd.Won, Par);
        private static readonly DailyResult Failed = Result(DailyEnd.Failed, Bays);

        [Fact]
        public void Before_the_first_try_the_page_says_what_the_Daily_Lot_is_under_its_date()
        {
            DailyPicture page = Picture(book: null);

            Assert.Equal(("DAILY LOT", "THURSDAY", "17", "DECEMBER"), (page.Title, page.Weekday, page.DayOfMonth, page.Month));
            DailyFacePicture.Covered face = Assert.IsType<DailyFacePicture.Covered>(page.Face);
            Assert.Equal(
                new[] { "One lot a day, the same for everyone.", "Your first try counts.", "Later tries still earn gold.", "10 GOLD A STAR" },
                new[] { face.SameForAll, face.FirstTryCounts, face.LaterTries, face.GoldTag });
            Assert.False(page.Everyone.HasValue);
            Assert.Equal("PLAY", page.Plate);
            Assert.False(page.IsAsking);
            Assert.False(page.Slip.HasValue);
            DailyDaysPicture.FirstDay days = Assert.IsType<DailyDaysPicture.FirstDay>(page.Days);
            Assert.Equal("THU o|FRI o|SAT o|SUN o|MON o|TUE o|WED o", Row(days.Row));
            Assert.Equal("0 DAYS SOLVED", days.Solved + " " + string.Join(" ", days.SolvedWords));
            Assert.Equal("At 7 days: 100 gold and a skin.", Line(days.Reward));
        }

        [Fact]
        public void While_the_first_try_is_open_the_page_says_to_finish_it_today()
        {
            Navigator navigator = Playing();
            navigator.LeaveTheTry();

            DailyPicture page = DailyPicture.Of(Assert.IsType<AppScreen.Daily>(navigator.Screen));

            DailyFacePicture.TryOpen face = Assert.IsType<DailyFacePicture.TryOpen>(page.Face);
            Assert.Equal(("YOUR FIRST", "TRY IS OPEN", "Finish it today.", "10 GOLD A STAR"), (face.OpenStart, face.OpenEnd, face.FinishToday, face.GoldTag));
            Assert.Equal("CONTINUE", page.Plate);
            Assert.False(page.Everyone.HasValue);
        }

        [Fact]
        public void A_win_at_par_has_its_stamp_with_three_stars_and_its_bar_under_the_flag()
        {
            DailyPicture page = Picture(Counted("2026-12-16", "55", AtPar, Figures(failed: 2, conceded: 1, 5, 2)));

            DailyFacePicture.Solved face = Assert.IsType<DailyFacePicture.Solved>(page.Face);
            Assert.Equal("SOLVED Three, " + Number(Par) + " BAYS PAR " + Number(Par) + ", +30 GOLD", Words(face.Win));
            Assert.Equal("PLAY AGAIN", page.Plate);
            EveryonePicture.Figures everyone = FiguresOf(page);
            Assert.Equal("70% SOLVED IT", everyone.Percent + " " + everyone.SolvedIt);
            Assert.Equal(("YOU", "PAR"), (everyone.You, everyone.Par));
            Assert.Equal(Enumerable.Range(Par, Bays - Par + 1).Select(Number), everyone.Wins.Select(bar => bar.Label));
            Assert.Equal(Enumerable.Range(0, Bays - Par + 1).Select(index => index switch { 0 => "5", 1 => "2", _ => "0" }), everyone.Wins.Select(bar => bar.Players));
            Assert.Equal(new[] { 0 }, IndicesOf(everyone.Wins, bar => bar.IsYours));
            Assert.Equal(new[] { 0 }, IndicesOf(everyone.Wins, bar => bar.IsPar));
            Assert.Equal(("3", "NOT SOLVED", false, false), (everyone.Unsolved.Players, everyone.Unsolved.Label, everyone.Unsolved.IsYours, everyone.Unsolved.IsPar));
        }

        [Fact]
        public void A_win_above_par_has_fewer_stars_and_its_own_bar()
        {
            DailyPicture page = Picture(Counted("2026-12-17", "4", Result(DailyEnd.Won, Par + 1), Figures(failed: 0, conceded: 0, 0, 1)));

            DailyFacePicture.Solved face = Assert.IsType<DailyFacePicture.Solved>(page.Face);
            Assert.Equal("SOLVED Two, " + Number(Par + 1) + " BAYS PAR " + Number(Par) + ", +20 GOLD", Words(face.Win));
            Assert.Equal(new[] { 1 }, IndicesOf(FiguresOf(page).Wins, bar => bar.IsYours));
            Assert.Equal(new[] { 0 }, IndicesOf(FiguresOf(page).Wins, bar => bar.IsPar));
        }

        [Fact]
        public void A_first_try_win_can_be_shared_as_a_picture_of_the_day_and_what_it_took()
        {
            DailyPicture page = Picture(Counted("2026-12-17", "4", Result(DailyEnd.Won, Par + 1), Figures(failed: 0, conceded: 0, 0, 1)));

            SharedDayPicture shared = Held(page.Shared);
            Assert.Equal("SHARE", page.SharePlate);
            Assert.Equal(("DAILY LOT", "17", "DECEMBER"), (shared.Name, shared.DayOfMonth, shared.Month));
            Assert.Equal(("SOLVED", StarRating.Two), (shared.Stamp, shared.Stars));
            Assert.Equal(Number(Par + 1) + " BAYS PAR " + Number(Par), string.Join(" ", shared.Bays, shared.BaysWord, shared.ParWord, shared.Par));
        }

        /// <summary>A later try's stars are the player's, but not the day's result (Q227): the page shows them, and SHARE goes on sending the first try.</summary>
        [Fact]
        public void What_can_be_shared_stays_the_first_try_s_once_a_later_one_has_earned_more_stars()
        {
            JObject figures = Figures(failed: 0, conceded: 0, 0, 1);

            DailyPicture page = Picture(SolvedLater(Counted(Today, "4", Result(DailyEnd.Won, Par + 1), figures), Par));

            SharedDayPicture shared = Held(page.Shared);
            Assert.Equal(StarRating.Three, Assert.IsType<DailyFacePicture.SolvedLater>(page.Face).Win.Stars);
            Assert.Equal((StarRating.Two, Number(Par + 1)), (shared.Stars, shared.Bays));
        }

        /// <summary>The first try alone is the day's result: a later win earns its stars, and is not shown around as one.</summary>
        [Fact]
        public void No_day_but_one_the_first_try_solved_can_be_shared()
        {
            Navigator open = Playing();
            open.LeaveTheTry();
            JObject figures = Figures(failed: 1, conceded: 0, 3);

            Assert.False(Picture(book: null).Shared.HasValue, "a day not played yet");
            Assert.False(DailyPicture.Of(Assert.IsType<AppScreen.Daily>(open.Screen)).Shared.HasValue, "a day whose first try is open");
            Assert.False(Picture(Counted(Today, "1", Failed, figures)).Shared.HasValue, "a day not solved");
            Assert.False(Picture(SolvedLater(Counted(Today, "2", Failed, figures), Par)).Shared.HasValue, "a day solved later");
        }

        [Fact]
        public void A_win_can_be_shared_before_the_server_has_counted_it()
        {
            Navigator offline = Playing();
            LotPlays.WinAtPar(SessionInPlay(offline));
            offline.LeaveTheTry();

            DailyPicture page = DailyPicture.Of(Assert.IsType<AppScreen.Daily>(offline.Screen));

            Assert.Equal(StarRating.Three, Held(page.Shared).Stars);
        }

        [Fact]
        public void A_day_not_solved_says_a_later_try_still_earns_it_and_marks_the_player_s_bar_there()
        {
            DailyPicture page = Picture(Counted("2026-12-17", "1", Failed, Figures(failed: 1, conceded: 0, 3)));

            DailyFacePicture.NotSolved face = Assert.IsType<DailyFacePicture.NotSolved>(page.Face);
            Assert.Equal(("NOT SOLVED", "PAR", Number(Par)), (face.Stamp, face.ParWord, face.Par));
            Assert.Equal(new[] { "A later try still", "earns the day", "and its gold." }, DailyFacePicture.NotSolved.LaterEarnsOn(TicketForm.Square));
            Assert.Equal(new[] { "A later try still", "earns the day and its gold." }, DailyFacePicture.NotSolved.LaterEarnsOn(TicketForm.Wide));
            Assert.Equal(new[] { "A later try still earns the day and its gold." }, DailyFacePicture.NotSolved.LaterEarnsOn(TicketForm.Phone));
            Assert.True(FiguresOf(page).Unsolved.IsYours);
            Assert.Empty(IndicesOf(FiguresOf(page).Wins, bar => bar.IsYours));
            Assert.Equal("PLAY AGAIN", page.Plate);
        }

        [Fact]
        public void A_day_solved_on_a_later_try_says_so_and_keeps_the_player_s_bar_at_not_solved()
        {
            DailyPicture page = Picture(SolvedLater(Counted("2026-12-17", "2", Failed, Figures(failed: 1, conceded: 0, 3)), Par + 1));

            DailyFacePicture.SolvedLater face = Assert.IsType<DailyFacePicture.SolvedLater>(page.Face);
            Assert.Equal("SOLVED Two, " + Number(Par + 1) + " BAYS PAR " + Number(Par) + ", +20 GOLD", Words(face.Win));
            Assert.Equal("ON A LATER TRY", face.Under);
            Assert.True(FiguresOf(page).Unsolved.IsYours);
        }

        /// <summary>The gold goes by the day's best try (Q227), and everyone's figures by the first tries: the player's bar stays at theirs.</summary>
        [Fact]
        public void A_later_try_with_more_stars_takes_the_ticket_and_leaves_the_player_s_bar_at_the_first_one()
        {
            DailyPicture page = Picture(SolvedLater(Counted(Today, "4", Result(DailyEnd.Won, Par + 1), Figures(failed: 0, conceded: 0, 0, 1)), Par));

            DailyFacePicture.SolvedLater face = Assert.IsType<DailyFacePicture.SolvedLater>(page.Face);
            Assert.Equal("SOLVED Three, " + Number(Par) + " BAYS PAR " + Number(Par) + ", +30 GOLD", Words(face.Win));
            Assert.Equal(new[] { 1 }, IndicesOf(FiguresOf(page).Wins, bar => bar.IsYours));
            Assert.Equal("PLAY AGAIN", page.Plate);
        }

        /// <summary>The bar after par's is the one place where the flag and the player's YOU would meet.</summary>
        [Theory]
        [InlineData(0, false, 1)]
        [InlineData(1, true, 0)]
        [InlineData(2, false, 1)]
        public void Par_s_flag_flies_back_over_par_s_bar_only_when_the_next_one_is_the_player_s(int overPar, bool fliesBack, int under)
        {
            DailyResult result = Result(DailyEnd.Won, Par + overPar);
            var wins = new int[overPar + 1];
            wins[overPar] = 1;

            EveryonePicture.Figures won = FiguresOf(Picture(Counted(Today, "5", result, Figures(failed: 0, conceded: 0, wins))));
            EveryonePicture.Figures failed = FiguresOf(Picture(Counted(Today, "1", Failed, Figures(failed: 1, conceded: 0))));

            Assert.Equal(fliesBack, won.FlagFliesBack);
            Assert.Same(won.Wins[under], Held(won.UnderTheFlag));
            Assert.False(failed.FlagFliesBack);
            Assert.Same(failed.Wins[1], Held(failed.UnderTheFlag));
        }

        [Fact]
        public void When_par_is_all_the_lot_s_bays_the_flag_flies_over_no_bar()
        {
            JObject book = Counted(Today, "5", Result(DailyEnd.Won, Bays), Figures(failed: 0, conceded: 0));
            JToken attempt = book["newest"] ?? throw new XunitException("The book has no try.");
            attempt["par"] = Bays;
            attempt["figures"] = new JObject { ["opened"] = 1, ["won"] = 1, ["failed"] = 0, ["conceded"] = 0, ["peaks"] = new JObject { [Number(Bays)] = 1 } };

            EveryonePicture.Figures everyone = FiguresOf(Picture(book));

            Assert.Single(everyone.Wins);
            Assert.False(everyone.FlagFliesBack || everyone.UnderTheFlag.HasValue);
        }

        [Fact]
        public void Without_everyone_s_figures_the_page_says_why()
        {
            Navigator offline = Playing();
            LotPlays.WinAtPar(SessionInPlay(offline));
            offline.LeaveTheTry();
            DailyPicture waiting = DailyPicture.Of(Assert.IsType<AppScreen.Daily>(offline.Screen));
            JObject deletedBook = Refused("2026-12-17", "5", AtPar);
            DailyPicture refused = Picture(Refused("2026-12-17", "5", AtPar));
            (deletedBook["newest"] ?? throw new XunitException("The book has no try."))["state"] = "deleted";
            DailyPicture deleted = Picture(deletedBook);

            Assert.Equal("How everyone did shows once you are online.", Assert.IsType<EveryonePicture.Later>(Held(waiting.Everyone)).Line);
            Assert.Equal("This try could not be counted.", Assert.IsType<EveryonePicture.NotCounted>(Held(refused.Everyone)).Line);
            Assert.Equal("This day's online data is deleted.", Assert.IsType<EveryonePicture.Deleted>(Held(deleted.Everyone)).Line);
        }

        [Theory]
        [InlineData(0, 0, "0%")]
        [InlineData(0, 400, "0%")]
        [InlineData(1, 400, "1%")]
        [InlineData(2, 1, "67%")]
        [InlineData(1, 1, "50%")]
        [InlineData(400, 1, "99%")]
        [InlineData(400, 0, "100%")]
        [InlineData(1_400_000_000, 700_000_000, "67%")]
        public void The_share_of_everyone_is_whole_percent_but_never_all_or_none_when_it_is_not(int won, int failed, string percent)
        {
            DailyPicture page = Picture(Counted("2026-12-17", "1", Failed, Figures(failed, conceded: 0, won)));

            Assert.Equal(percent, FiguresOf(page).Percent);
        }

        /// <summary>A bar's count stands over a narrow bar: from ten thousand on it is whole thousands, never rounded up.</summary>
        [Theory]
        [InlineData(9_999, "9999")]
        [InlineData(10_000, "10K")]
        [InlineData(999_999, "999K")]
        [InlineData(1_000_000, "1M")]
        public void A_bar_s_count_stays_short(int players, string text)
        {
            DailyPicture page = Picture(Counted("2026-12-17", "1", Failed, Figures(failed: players, conceded: 0)));

            Assert.Equal(text, FiguresOf(page).Unsolved.Players);
        }

        [Fact]
        public void The_fullest_bar_takes_the_whole_height_the_others_their_share_and_none_vanishes()
        {
            EveryonePicture.Figures everyone = FiguresOf(Picture(Counted("2026-12-17", "5", AtPar, Figures(failed: 50, conceded: 25, 150, 1))));
            EveryonePicture.Figures nobody = FiguresOf(Picture(Counted("2026-12-17", "1", Failed, Figures(failed: 0, conceded: 0))));

            Assert.Equal(64, everyone.Wins[0].HeightIn(new VerticalPanelUnits(64)).Value);
            Assert.Equal(32, everyone.Unsolved.HeightIn(new VerticalPanelUnits(64)).Value);
            Assert.Equal(6, everyone.Wins[1].HeightIn(new VerticalPanelUnits(64)).Value);
            Assert.Equal(150, everyone.Wins[0].HeightIn(new VerticalPanelUnits(150)).Value);
            Assert.Equal(6, nobody.Unsolved.HeightIn(new VerticalPanelUnits(64)).Value);
        }

        /// <summary>
        /// Eight days played to Wednesday: solved for 3, 2 and 1 points, missed, not solved, solved later, and for 3; the row
        /// is the seven days that end today.
        /// </summary>
        [Fact]
        public void The_row_punches_each_day_solved_with_its_first_try_s_points_and_rings_today()
        {
            DailyDaysPicture.Running days = Running(Picture(Days("2026-12-09", "54301254")));

            Assert.Equal("FRI *1|SAT|SUN|MON *0|TUE *3|WED *2|THU o", Row(days.Row));
            Assert.Equal(new[] { 6 }, IndicesOf(days.Row, day => day.IsToday));
            Assert.Equal("6 DAYS SOLVED", days.Solved + " " + string.Join(" ", days.SolvedWords));
            Assert.Equal(new[] { "IN A", "ROW" }, days.InARowWords);
            Assert.Equal("BEST", days.BestWord);
            Assert.Equal("At 7 days: 100 gold and a skin.", Line(days.Reward));
        }

        [Theory]
        [InlineData("1", "THU o0|FRI o|SAT o|SUN o|MON o|TUE o|WED o")]
        [InlineData("2", "THU *0|FRI o|SAT o|SUN o|MON o|TUE o|WED o")]
        [InlineData("5", "THU *3|FRI o|SAT o|SUN o|MON o|TUE o|WED o")]
        public void Today_shows_its_points_once_the_first_try_has_ended(string mark, string row)
        {
            DailyResult result = mark == "5" ? AtPar : Failed;

            DailyDaysPicture.Running days = Running(Picture(Counted("2026-12-17", mark, result, Figures(failed: 3, conceded: 0, 1))));

            Assert.Equal(row, Row(days.Row));
        }

        [Theory]
        [InlineData(6, "5", "7 days: +100 gold and a skin.")]
        [InlineData(29, "5", "30 days: +300 gold and a skin.")]
        [InlineData(99, "2", "100 days: +1,000 gold and a skin.")]
        [InlineData(364, "5", "365 days: +3,650 gold and a skin.")]
        [InlineData(7, "5", "")]
        [InlineData(7, "1", "")]
        public void A_day_that_reached_a_total_says_what_it_paid(int solvedBefore, string today, string line)
        {
            string first = System.DateTime.ParseExact(Today, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(-solvedBefore).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            DailyResult result = today == "5" ? AtPar : Failed;

            DailyDaysPicture.Running days = Running(Picture(Counted(first, new string('5', solvedBefore) + today, result, Figures(failed: 3, conceded: 0, 1))));

            Assert.Equal(line, Line(days.Reward));
        }

        [Theory]
        [InlineData(7, "At 30 days: 300 gold and a skin.")]
        [InlineData(100, "At 365 days: 3,650 gold and a skin.")]
        [InlineData(365, "")]
        public void Before_the_day_s_try_the_next_total_s_reward_shows_while_one_is_left(int solved, string line)
        {
            string first = System.DateTime.ParseExact(Today, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(-solved).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            DailyDaysPicture.Running days = Running(Picture(Days(first, new string('5', solved))));

            Assert.Equal(line, Line(days.Reward));
            Assert.Equal((Number(solved), Number(solved)), (days.InARow, days.Best));
        }

        /// <summary>
        /// Q103: with the streak off the page shows what never goes down, the days solved and the best streak, and the reward.
        /// It shows neither the days in a row nor the row of seven, whose blanks are the days missed.
        /// </summary>
        [Fact]
        public void With_the_streak_off_the_totals_stand_alone_over_the_next_reward()
        {
            DailyDaysPicture.Totals totals = Totals(Picture(WithTheStreakOff(Days("2026-12-09", "54301254"))));

            Assert.Equal(("6", "DAYS SOLVED"), (totals.Solved, totals.SolvedWord));
            Assert.Equal(("3", "BEST STREAK"), (totals.Best, totals.BestWord));
            Assert.Equal("At 7 days: 100 gold and a skin.", Line(totals.Reward));
        }

        [Fact]
        public void A_single_day_solved_has_its_word_in_the_singular()
        {
            DailyDaysPicture.Running days = Running(Picture(Days("2026-12-16", "5")));
            DailyDaysPicture.Totals totals = Totals(Picture(WithTheStreakOff(Days("2026-12-16", "5"))));

            Assert.Equal("1 DAY SOLVED", days.Solved + " " + string.Join(" ", days.SolvedWords));
            Assert.Equal(("1", "DAY SOLVED"), (totals.Solved, totals.SolvedWord));
        }

        [Fact]
        public void With_the_streak_off_before_the_very_first_try_the_totals_stand_at_nothing()
        {
            var seenAlone = new JObject { ["format"] = "covered-lot-daily", ["formatVersion"] = 1, ["pageSeen"] = true };

            DailyDaysPicture.Totals totals = Totals(Picture(WithTheStreakOff(seenAlone)));

            Assert.Equal(("0", "0", "At 7 days: 100 gold and a skin."), (totals.Solved, totals.Best, Line(totals.Reward)));
        }

        [Theory]
        [InlineData(6, "5", "7 days: +100 gold and a skin.")]
        [InlineData(6, "1", "")]
        [InlineData(7, "5", "")]
        public void With_the_streak_off_a_day_that_reached_a_total_still_says_what_it_paid(int solvedBefore, string today, string line)
        {
            string first = System.DateTime.ParseExact(Today, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(-solvedBefore).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            DailyResult result = today == "5" ? AtPar : Failed;

            DailyDaysPicture.Totals totals = Totals(Picture(WithTheStreakOff(Counted(first, new string('5', solvedBefore) + today, result, Figures(failed: 3, conceded: 0, 1)))));

            Assert.Equal(line, Line(totals.Reward));
        }

        [Fact]
        public void While_the_server_is_asked_the_plate_stays_down_and_offline_a_slip_says_so()
        {
            Navigator navigator = Started(book: null);
            navigator.ShowDaily();
            navigator.PlayDaily();

            DailyPicture page = DailyPicture.Of(Assert.IsType<AppScreen.Daily>(navigator.Screen));

            Assert.Equal("ONE MOMENT", page.AskingPlate);
            SlipPicture slip = Held(page.Slip);
            Assert.Equal("NO CONNECTION/Today's lot needs+the internet./Levels play without it.", Words(slip));
            Assert.Equal(new[] { "TryAgain Main TRY AGAIN", "Back Plain BACK" }, slip.Plates.Select(Plate));
        }

        [Fact]
        public void The_slip_over_a_first_try_offers_to_keep_playing_to_leave_and_to_give_up()
        {
            SlipPicture slip = SlipPicture.Of(LeavingTheTry.StaysOpen);

            Assert.Equal("DAILY LOT/Leave this try?/Your try stays open.", Words(slip));
            Assert.Equal(
                new[] { "KeepPlaying Main KEEP PLAYING", "Leave Plain LEAVE", "GiveUp Quiet GIVE UP (It ends as not solved.)" },
                slip.Plates.Select(Plate));
        }

        [Fact]
        public void The_slip_over_a_later_try_says_it_is_not_kept()
        {
            SlipPicture slip = SlipPicture.Of(LeavingTheTry.IsLost);

            Assert.Equal("DAILY LOT/Leave this try?/A later try is not kept.", Words(slip));
            Assert.Equal(new[] { "KeepPlaying Main KEEP PLAYING", "Leave Plain LEAVE" }, slip.Plates.Select(Plate));
        }

        [Fact]
        public void Home_s_ticket_says_how_the_player_stands()
        {
            Navigator open = Playing();
            open.LeaveTheTry();
            open.LeaveDaily();
            JObject figures = Figures(failed: 3, conceded: 0, 1);

            Assert.Equal("17 NOT PLAYED YET covered NEW", Ticket(TicketOf(KeptDailyBooks.Ticket(book: null))));
            Assert.Equal("17 TRY IS OPEN covered", Ticket(TicketOf(Held(Assert.IsType<AppScreen.Home>(open.Screen).DailyTicket))));
            Assert.Equal("17 SOLVED Three", Ticket(TicketOf(KeptDailyBooks.Ticket(Counted(Today, "5", AtPar, figures)))));
            Assert.Equal("17 NOT SOLVED", Ticket(TicketOf(KeptDailyBooks.Ticket(Counted(Today, "1", Failed, figures)))));
            Assert.Equal("17 SOLVED LATER", Ticket(TicketOf(KeptDailyBooks.Ticket(SolvedLater(Counted(Today, "2", Failed, figures), Par)))));
            Assert.Equal("17 SOLVED Three", Ticket(TicketOf(KeptDailyBooks.Ticket(SolvedLater(Counted(Today, "4", Result(DailyEnd.Won, Par + 1), figures), Par)))));
            Assert.Equal("1 NOT PLAYED YET covered", Ticket(TicketOf(KeptDailyBooks.Ticket(Days("2026-12-31", "5"), day: "2027-01-01"))));
            Assert.Equal("DAILY LOT", TicketOf(KeptDailyBooks.Ticket(book: null)).Name);
        }

        [Fact]
        public void The_play_screen_s_plate_names_the_day()
        {
            LevelPlate.Dated plate = Assert.IsType<LevelPlate.Dated>(HudPicture.Of(SessionInPlay(Playing())).Plate);

            Assert.Equal(("DAILY LOT", "THU 17"), (plate.Kicker, plate.Day));
        }

        [Fact]
        public void Every_string_of_the_pictures_keeps_the_copy_rules()
        {
            JObject figures = Figures(failed: 12_000, conceded: 3, 7, 1);
            Navigator asked = Started(book: null);
            asked.ShowDaily();
            object[] pictures =
            {
                Picture(book: null),
                Picture(Days("2026-12-09", "54301254")),
                Picture(WithTheStreakOff(Days("2026-12-09", "54301254"))),
                Picture(Counted(Today, "5", AtPar, figures)),
                Picture(Counted(Today, "1", Failed, figures)),
                Picture(SolvedLater(Counted(Today, "2", Failed, figures), Par)),
                Picture(Refused(Today, "5", AtPar)),
                SlipPicture.Of(LeavingTheTry.StaysOpen),
                SlipPicture.Of(LeavingTheTry.IsLost),
                TicketOf(KeptDailyBooks.Ticket(book: null)),
            };

            IReadOnlyList<string> strings = PictureStrings.Of(pictures);

            Assert.True(strings.Count > 100, "The walk found only " + Number(strings.Count) + " strings.");
            Assert.Empty(strings.SelectMany(text => CopyRules.BrokenBy(text).Select(rule => "'" + text + "' " + rule)));
        }

        private static DailyTicketPicture TicketOf(DailyPage page) => DailyTicketPicture.Of(page, Option.None<LeagueInShort>());

        private static DailyPicture Picture(JObject? book) => DailyPicture.Of(Page(book));

        /// <summary>The owner's navigator with today's first try in play, its server gone offline after serving the lot.</summary>
        private static Navigator Playing()
        {
            var now = new System.DateTimeOffset(2026, 12, 17, 12, 0, 0, System.TimeSpan.Zero);
            var server = new ModuleDailyServer(now);
            server.Pool(Today, Board);
            Navigator navigator = StartedOver(new MemoryDailyBooks(), server, now);
            navigator.ShowDaily();
            navigator.PlayDaily();
            server.IsOffline = true;
            return navigator;
        }

        private static GameSession SessionInPlay(Navigator navigator) => Held(navigator.Screen.SessionInPlay);

        private static EveryonePicture.Figures FiguresOf(DailyPicture page) => Assert.IsType<EveryonePicture.Figures>(Held(page.Everyone));

        private static DailyDaysPicture.Running Running(DailyPicture page) => Assert.IsType<DailyDaysPicture.Running>(page.Days);

        private static DailyDaysPicture.Totals Totals(DailyPicture page) => Assert.IsType<DailyDaysPicture.Totals>(page.Days);

        /// <summary>The book of the same player once they have turned their streak off.</summary>
        private static JObject WithTheStreakOff(JObject book)
        {
            book["streakOff"] = true;
            return book;
        }

        private static T Held<T>(Option<T> option)
            where T : class => option.TryGet(out T? held) ? held : throw new XunitException("There is no " + typeof(T).Name + ".");

        private static IEnumerable<int> IndicesOf<T>(IEnumerable<T> items, System.Func<T, bool> matches) =>
            items.Select((item, index) => (item, index)).Where(pair => matches(pair.item)).Select(pair => pair.index);

        /// <summary>The row in short: each day's name, "*" for a punched hole, "o" for a ring, nothing for whole paper, and its points.</summary>
        private static string Row(IEnumerable<DailyDayPicture> row) => string.Join("|", row.Select(day =>
        {
            string hole = day.Hole switch { DayHole.Punched => " *", DayHole.Ring => " o", _ => string.Empty };
            return day.Name + hole + (day.Points.TryGet(out string? points) ? points : string.Empty);
        }));

        private static string Line(Option<RewardLine> reward) => reward.TryGet(out RewardLine? line) ? line.Days + " " + line.Given : string.Empty;

        /// <summary>What a win came to: "SOLVED Three, 3 BAYS PAR 3, +30 GOLD".</summary>
        private static string Words(DailyWinPicture win) =>
            win.Stamp + " " + win.Stars + ", " + string.Join(" ", win.Bays, win.BaysWord, win.ParWord, win.Par) + ", " + win.Gold + " " + win.GoldWord;

        private static string Words(SlipPicture slip) => slip.Heading + "/" + string.Join("+", slip.Sentence) + "/" + string.Join("+", slip.Lines);

        private static string Plate(SlipPlate plate) =>
            plate.Act + " " + plate.Look + " " + plate.Text + (plate.Under.TryGet(out string? under) ? " (" + under + ")" : string.Empty);

        private static string Ticket(DailyTicketPicture ticket) =>
            ticket.DayOfMonth + " " + ticket.State
            + (ticket.Stars.TryGet(out StarRating stars) ? " " + stars : string.Empty)
            + (ticket.IsCovered ? " covered" : string.Empty)
            + (ticket.Badge.TryGet(out string? badge) ? " " + badge : string.Empty);

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
