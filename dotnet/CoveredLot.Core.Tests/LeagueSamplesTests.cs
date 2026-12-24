using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The captures run's samples of the league show what the picked design's pages show (docs/design-q198/STATES.md and
    /// pick/league.html, with the players of kit/data.js and pick/states.js): the same words and numbers in each state, on 17
    /// December 2026, so the captures can be laid beside the design's pictures.
    /// </summary>
    public sealed class LeagueSamplesTests
    {
        [Fact]
        public void The_week_s_page_says_what_the_design_s_says()
        {
            LeaguePicture page = PageOf(LeagueSample.Week);

            Assert.Equal(("LEAGUE", "WEEK", "MONTH", LeagueKind.Weekly), (page.Title, page.WeekTab, page.MonthTab, page.Kind));
            Assert.Equal(("WEEK OF 14 DECEMBER", "DAY 4 OF 7", "Your best 5 days count."), (page.Period, page.Day, page.BestDays));
            Assert.Equal(new[] { "AT PAR 3", "ONE OVER 2", "OTHER WINS 1" }, page.Points.Select(rule => rule.Win + " " + rule.Points));
            Assert.Equal(new[] { "1ST", "2ND", "3RD", "TOP 10", "TOP 20", "TOP 30" }, page.Tags.Select(tag => tag.Text));
            Assert.Equal("Your tag shows beside your name next week.", page.TagsShow);
            Assert.False(page.Slip.HasValue);
            Assert.False(page.Signs.HasValue);
        }

        [Fact]
        public void The_month_s_page_says_what_the_design_s_says()
        {
            LeaguePicture page = PageOf(LeagueSample.Month);

            Assert.Equal((LeagueKind.Monthly, "DECEMBER", "DAY 17 OF 31", "Your best 20 days count."), (page.Kind, page.Period, page.Day, page.BestDays));
            Assert.Equal(new[] { "1ST", "2ND", "3RD", "TOP 10", "TOP 20", "TOP 100" }, page.Tags.Select(tag => tag.Text));
            Assert.Equal("Your tag shows beside your name next month.", page.TagsShow);
        }

        [Fact]
        public void The_player_s_plate_holds_the_design_s_place_and_points()
        {
            LeagueYouPicture week = TableOf(LeagueSample.Week).You;
            LeagueYouPicture month = TableOf(LeagueSample.Month).You;

            Assert.Equal("YOU Snail TOP 20 4TH OF 30 11 POINTS", Said(week));
            Assert.Equal("YOU Snail TOP 100 12TH OF 100 38 POINTS", Said(month));
        }

        /// <summary>The members of the design's week, in its order, but for the player and the words the game's names do not hold.</summary>
        [Fact]
        public void The_week_s_rows_are_the_design_s()
        {
            LeagueRowPicture[] rows = RowsOf(TableOf(LeagueSample.Week).Whole);

            Assert.Equal(29, rows.Length);
            Assert.Equal(
                new[] { "1 Cup Amber Heron TOP 10 12", "1 Wave Brisk Otter 1ST 12", "1 Calm Badger 12", "4 Thumb Copper Finch 11", "6 Dusty Lynx TOP 10 10" },
                rows.Take(5).Select(Said));
            Assert.Equal("30 Patient Elk 0", Said(rows[^1]));
        }

        [Fact]
        public void The_week_s_sheet_is_torn_where_the_design_s_is()
        {
            LeagueTablePicture table = TableOf(LeagueSample.Week);

            Assert.Equal("3/1ST 0/ YOU 6/TOP 10 11/TOP 20 9/TOP 30", Cut(table.Whole));
            Assert.Equal(new[] { "3/1ST 0/ YOU 6/TOP 10 5/", "6/TOP 20 9/TOP 30" }, table.Columns.Select(Cut));
        }

        [Fact]
        public void The_month_s_sheet_is_torn_where_the_design_s_is()
        {
            LeagueTablePicture table = TableOf(LeagueSample.Month);

            Assert.Equal(new[] { "1/1ST 2/2ND 7/TOP 10 1/ YOU 2/", "7/TOP 20 79/TOP 100" }, table.Columns.Select(Cut));
            Assert.Equal(99, RowsOf(table.Whole).Length);
        }

        [Theory]
        [InlineData(LeagueSample.Week, "3 2 3 3 o o o")]
        [InlineData(LeagueSample.Month, "- 3 2 3 1 3 2 | 3 3 1 3 1 0 2 | 3 2 3 3 o o o | o o o o o o o | o o o o - - -")]
        [InlineData(LeagueSample.Waiting, "o o o o o o o")]
        public void The_days_hold_the_design_s_points(LeagueSample sample, string days)
        {
            LeagueDaysPicture picture = PageOf(sample).Days;

            Assert.Equal(new[] { "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN" }, picture.Names);
            Assert.Equal(days, Holes(picture));
        }

        [Fact]
        public void The_intro_says_what_the_design_s_says()
        {
            Assert.IsType<AppScreen.LeagueIntro>(PlayerOn(LeagueSample.Intro).Screen);
            LeagueIntroPicture intro = LeagueIntroPicture.Instance;

            Assert.Equal(new[] { "THE LEAGUE" }, LeagueIntroPicture.TitleOn(TicketForm.Phone));
            Assert.Equal(new[] { "THE LEAGUE" }, LeagueIntroPicture.TitleOn(TicketForm.Split));
            Assert.Equal(new[] { "THE LEAGUE" }, LeagueIntroPicture.TitleOn(TicketForm.Tall));
            Assert.Equal(new[] { "THE", "LEAGUE" }, LeagueIntroPicture.TitleOn(TicketForm.Square));
            Assert.Equal(new[] { "THE", "LEAGUE" }, LeagueIntroPicture.TitleOn(TicketForm.Wide));
            Assert.Equal(("Every week about 30 players play the same seven lots.", "The best rewards are tags beside your name."), (intro.InAWeek, intro.Rewards));
            Assert.Equal(("I AM IN", "STAY OUT", "You can change this in SETTINGS."), (intro.InPlate, intro.OutPlate, intro.Foot));
            Assert.Equal(new[] { "1ST", "2ND", "3RD", "TOP 10", "TOP 20", "TOP 30" }, intro.Tags.Select(tag => tag.Text));
        }

        [Theory]
        [InlineData(LeagueSample.Closed, "LAST WEEK 14TH OF 30 12 POINTS 3 3 1 3 1 0 2 TOP 20")]
        [InlineData(LeagueSample.ClosedFirst, "LAST WEEK 1ST OF 30 15 POINTS 3 3 3 2 3 3 0 1ST")]
        public void Last_week_s_result_is_the_design_s(LeagueSample sample, string says)
        {
            LeagueClosedPicture closed = LeagueClosedPicture.Of(Assert.IsType<AppScreen.LeagueClosed>(PlayerOn(sample).Screen));

            Assert.Equal(says, string.Join(" ", closed.Heading, closed.Place.Whole, closed.Place.Of, closed.Points, closed.PointsWord, Holes(Held(closed.Days)), closed.Tag.Text));
            Assert.Equal(("LEAGUE", Option.Some("It shows beside your name until Monday."), "THIS WEEK"), (closed.Title, closed.TagShows, closed.Plate));
        }

        [Fact]
        public void A_week_that_waits_for_its_first_lot_says_what_the_design_s_says()
        {
            LeaguePicture page = PageOf(LeagueSample.Waiting);
            LeagueStartPicture start = Assert.IsType<LeagueBodyPicture.Start>(page.Body).Waiting;

            Assert.Equal(("WEEK OF 14 DECEMBER", "DAY 1 OF 7"), (page.Period, page.Day));
            Assert.Equal(("You join a group of about 30 players.", "DAILY LOT"), (start.Group, start.Plate));
            Assert.Equal(new[] { "YOUR WEEK", "STARTS WITH", "TODAY'S LOT" }, start.LinesOn(TicketForm.Phone));
            Assert.Equal(new[] { "YOUR WEEK STARTS", "WITH TODAY'S LOT" }, start.LinesOn(TicketForm.Tall));
            Assert.Equal(new[] { "YOUR WEEK STARTS WITH", "TODAY'S LOT" }, start.LinesOn(TicketForm.Wide));
        }

        [Fact]
        public void The_choice_of_a_sign_shows_the_design_s_nine_plates_with_the_player_s_own_picked()
        {
            SignsPicture signs = Held(PageOf(LeagueSample.Sign).Signs);

            Assert.Equal(("YOUR SIGN", "Everyone in your group sees it.", "DONE"), (signs.Heading, signs.SeenBy, signs.Done));
            Assert.Equal(new[] { "QUIET", "MARTEN" }, signs.Name);
            Assert.Equal((Option.Some(Icon.Snail), "TOP 20"), (signs.Sign, Held(signs.Tag).Text));
            Assert.Equal(
                new[] { "Thumb", "Wave", "Flag", "Cup", "Moon", "Hat", "Snail picked", "Heart", "NONE" },
                signs.Plates.Select(plate => (plate.Icon.TryGet(out Icon icon) ? icon.ToString() : plate.Word) + (plate.IsPicked ? " picked" : string.Empty)));
        }

        [Fact]
        public void While_the_table_is_asked_for_the_page_has_its_days_and_no_slip()
        {
            LeaguePicture page = PageOf(LeagueSample.Asking);

            Assert.Equal("ONE MOMENT", Assert.IsType<LeagueBodyPicture.Asking>(page.Body).OneMoment);
            Assert.False(page.Slip.HasValue);
            Assert.Equal("3 2 3 3 o o o", Holes(page.Days));
        }

        [Fact]
        public void Without_a_connection_the_slip_says_what_the_table_needs()
        {
            LeaguePicture page = PageOf(LeagueSample.Offline);
            SlipPicture slip = Held(page.Slip);

            Assert.IsType<LeagueBodyPicture.Empty>(page.Body);
            Assert.Equal(("NO CONNECTION", "Levels play without it."), (slip.Heading, Assert.Single(slip.Lines)));
            Assert.Equal(new[] { "Your table needs", "the internet." }, slip.Sentence);
            Assert.Equal(new[] { "TryAgain Main TRY AGAIN", "Back Plain BACK" }, slip.Plates.Select(plate => plate.Act + " " + plate.Look + " " + plate.Text));
        }

        /// <summary>
        /// The Daily Lot's page and home's ticket beside the design's: 4th with 11 points once today's lot is solved at par, 5th
        /// with 10 once with a bay more, and 10th with 8 before.
        /// </summary>
        [Theory]
        [InlineData(DailySample.FirstDay, "LEAGUE NEW", "17")]
        [InlineData(DailySample.NotPlayed, "LEAGUE 10TH OF 30 8 POINTS", "10TH LEAGUE OF 30")]
        [InlineData(DailySample.Solved, "LEAGUE 4TH OF 30 +3 11 POINTS", "4TH LEAGUE OF 30")]
        [InlineData(DailySample.SolvedOverPar, "LEAGUE 5TH OF 30 +2 10 POINTS", "5TH LEAGUE OF 30")]
        [InlineData(DailySample.NotSolved, "LEAGUE 10TH OF 30 +0 8 POINTS", "10TH LEAGUE OF 30")]
        public void The_Daily_Lot_s_page_and_home_show_the_design_s_place(DailySample sample, string onThePlate, string onTheTicket)
        {
            DailyDesk daily = DailySamples.DeskOf(sample, new DiskLevelTexts());
            Navigator navigator = PlayerWith(daily, LeagueSamples.DeskBeside(sample, daily));
            AppScreen.Home home = Assert.IsType<AppScreen.Home>(navigator.Screen);
            navigator.ShowDaily();
            LeaguePlatePicture plate = Held(DailyPicture.Of(Assert.IsType<AppScreen.Daily>(navigator.Screen)).League);
            DailyTicketPicture ticket = DailyTicketPicture.Of(Held(home.DailyTicket), home.LeagueInShort);

            Assert.Equal(onThePlate, Words(plate.Title, plate.Place.TryGet(out PlacePicture? place) ? place.Whole + " " + place.Of : string.Empty, plate.Gained.Or(string.Empty), plate.Points, plate.Badge.Or(string.Empty)));
            Assert.Equal(onTheTicket, ticket.LeaguePlace.TryGet(out PlacePicture? inTheLeague) ? inTheLeague.Whole + " " + ticket.League + " " + inTheLeague.Of : ticket.DayOfMonth);
        }

        private static LeaguePicture PageOf(LeagueSample sample) => LeaguePicture.Of(Assert.IsType<AppScreen.League>(PlayerOn(sample).Screen));

        private static LeagueTablePicture TableOf(LeagueSample sample) => Assert.IsType<LeagueBodyPicture.Table>(PageOf(sample).Body).Group;

        private static Navigator PlayerOn(LeagueSample sample)
        {
            DailyDesk daily = LeagueSamples.DailyOf(sample, new DiskLevelTexts());
            Navigator navigator = PlayerWith(daily, LeagueSamples.DeskOf(sample, daily));
            LeagueSamples.Open(sample, navigator);
            return navigator;
        }

        private static Navigator PlayerWith(DailyDesk daily, LeagueDesk league) => new(
            new MemorySaves(DailySamples.Save),
            new RecordingCatalogues().Load,
            OwnerCode.Shipped,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            Desks.None.With(daily).With(league));

        private static LeagueRowPicture[] RowsOf(LeagueSheetPicture sheet) => sheet.Above.Concat(sheet.Below).SelectMany(page => page.Rows).ToArray();

        private static string Said(LeagueRowPicture row) => Words(row.Place, NameOf(row.Sign), row.Name, TextOf(row.Tag), row.Points);

        private static string Said(LeagueYouPicture you) =>
            Words(you.You, NameOf(you.Sign), TextOf(you.Tag), you.Place.Whole, you.Place.Of, you.Points, you.PointsWord);

        private static string NameOf(Option<Icon> sign) => sign.TryGet(out Icon icon) ? icon.ToString() : string.Empty;

        private static string TextOf(Option<PlaceTagPicture> tag) => tag.TryGet(out PlaceTagPicture? held) ? held.Text : string.Empty;

        /// <summary>A sheet's pages as their count of rows with the tag at their foot, and the player's plate among them.</summary>
        private static string Cut(LeagueSheetPicture sheet) => Words(
            string.Join(" ", sheet.Above.Select(Cut)),
            sheet.You.HasValue ? "YOU" : string.Empty,
            string.Join(" ", sheet.Below.Select(Cut)));

        private static string Cut(LeaguePagePicture page) => page.Rows.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/" + TextOf(page.Tag);

        /// <summary>The weeks' days: their points, a ring, whole paper, or a place without a day.</summary>
        private static string Holes(LeagueDaysPicture days) => string.Join(" | ", days.Weeks.Select(week => string.Join(" ", week.Select(HoleOf))));

        private static string HoleOf(Option<LeagueDayPicture> place) => !place.TryGet(out LeagueDayPicture? day) ? "-"
            : day.Points.TryGet(out string? points) ? points
            : day.Hole == DayHole.Ring ? "o" : "whole";

        private static string Words(params string[] words) => string.Join(" ", words.Where(word => word.Length > 0));

        private static T Held<T>(Option<T> option)
            where T : class => option.TryGet(out T? value) ? value : throw new XunitException("Nothing is held.");
    }
}
