using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the league's screens show of any group, beyond the design's own (LeagueSamplesTests): where a table is torn and
    /// how a wide window's columns share it, the holes of a period's days, a closed month and periods closed long ago, the
    /// place's endings, and the copy rules of every word. The books are written as the phone keeps them.
    /// </summary>
    public sealed class LeaguePictureTests
    {
        private const string Today = KeptDailyBooks.Today;

        /// <summary>
        /// The sheet as its pages' counts of rows, each with the tag at its foot, around the player's plate. A band no place
        /// falls in has no tag, and the last one holds every place from the 21st on.
        /// </summary>
        [Theory]
        [InlineData("a group of one", LeagueKind.Weekly, "3", 0, "0/ YOU 0/1ST")]
        [InlineData("the middle of three", LeagueKind.Weekly, "3 2 1", 1, "1/1ST 0/ YOU 0/2ND 1/3RD")]
        [InlineData("all in the 1st place", LeagueKind.Weekly, "3 3 3", 2, "2/ YOU 0/1ST")]
        [InlineData("four in the 1st place", LeagueKind.Weekly, "3 3 3 3 0", 4, "4/1ST 0/ YOU 0/TOP 10")]
        [InlineData("the first row", LeagueKind.Weekly, "5 4 3 2", 0, "0/ YOU 0/1ST 1/2ND 1/3RD 1/TOP 10")]
        [InlineData("a week with no 21st place", LeagueKind.Weekly, "15 14 13 12 11 10 9 8 7 6 5 0*21", 10, "1/1ST 1/2ND 1/3RD 7/TOP 10 0/ YOU 21/TOP 20")]
        [InlineData("more than a week's thirty", LeagueKind.Weekly, "15 14 13 12 11 10 9 8 7 6 5*12 0*10", 31, "1/1ST 1/2ND 1/3RD 7/TOP 10 12/TOP 20 9/ YOU 0/TOP 30")]
        [InlineData("a month's last", LeagueKind.Monthly, "60..28", 32, "1/1ST 1/2ND 1/3RD 7/TOP 10 10/TOP 20 12/ YOU 0/TOP 100")]
        public void A_table_is_torn_where_a_band_ends(string group, LeagueKind kind, string points, int you, string cut)
        {
            string whole = Cut(TableOf(kind, points, you).Whole);

            Assert.True(cut == whole, group + ": " + whole);
        }

        /// <summary>A wide window's first column is as high as the design's fifteen rows with two tears, so the more tears, the fewer rows.</summary>
        [Theory]
        [InlineData("0*16", 3, "3/ YOU 12/1ST")]
        [InlineData("0*17", 3, "3/ YOU 12/", "1/1ST")]
        [InlineData("0*17", 16, "16/", "0/ YOU 0/1ST")]
        [InlineData("60..28", 32, "1/1ST 1/2ND 1/3RD 7/TOP 10 3/", "7/TOP 20 12/ YOU 0/TOP 100")]
        public void A_wide_window_tears_a_long_table_once_more(string points, int you, params string[] columns) =>
            Assert.Equal(columns, TableOf(LeagueKind.Monthly, points, you).Columns.Select(Cut));

        [Fact]
        public void The_player_s_plate_has_the_word_for_one_point_and_no_sign_or_tag_they_do_not_have()
        {
            LeagueYouPicture you = TableOf(LeagueKind.Weekly, "2 1", 1).You;

            Assert.Equal(("2ND", "OF 2", "1", "POINT"), (you.Place.Whole, you.Place.Of, you.Points, you.PointsWord));
            Assert.Equal((false, false), (you.Sign.HasValue, you.Tag.HasValue));
        }

        /// <summary>A day the first try has ended on has its points, none included; a past day not played is whole paper; today not tried and the days to come are rings.</summary>
        [Fact]
        public void A_day_s_hole_is_punched_once_its_first_try_has_ended()
        {
            LeaguePicture page = PageOf(Started(KeptDailyBooks.Days("2026-12-14", "501"), In()), LeagueKind.Weekly);

            Assert.Equal(new[] { "3", "None", "0", "Ring", "Ring", "Ring", "Ring" }, Assert.Single(page.Days.Weeks).Select(HoleOf));
        }

        [Fact]
        public void A_month_that_begins_on_a_Monday_has_no_empty_place_before_it()
        {
            LeagueDaysPicture days = PageOf(Started(daily: null, In(), day: "2027-02-10"), LeagueKind.Monthly).Days;

            Assert.Equal(4, days.Weeks.Count);
            Assert.All(days.Weeks.SelectMany(week => week), place => Assert.True(place.HasValue));
        }

        [Theory]
        [InlineData(TicketForm.Phone, "YOUR MONTH|STARTS WITH|TODAY'S LOT")]
        [InlineData(TicketForm.Split, "YOUR MONTH|STARTS WITH|TODAY'S LOT")]
        [InlineData(TicketForm.Square, "YOUR MONTH|STARTS WITH|TODAY'S LOT")]
        [InlineData(TicketForm.Tall, "YOUR MONTH STARTS|WITH TODAY'S LOT")]
        [InlineData(TicketForm.Wide, "YOUR MONTH STARTS WITH|TODAY'S LOT")]
        public void A_month_waits_for_its_first_lot_as_a_week_does(TicketForm form, string lines)
        {
            LeaguePicture page = PageOf(Started(daily: null, In()), LeagueKind.Monthly);
            LeagueStartPicture start = Assert.IsType<LeagueBodyPicture.Start>(page.Body).Waiting;

            Assert.Equal(lines, string.Join("|", start.LinesOn(form)));
            Assert.Equal("You join a group of about 100 players.", start.Group);
        }

        /// <summary>A tag shows through the period after the one it was won in, so an older one shows no more.</summary>
        [Theory]
        [InlineData("weekly", "2026-12-07", Today, "LAST WEEK|It shows beside your name until Monday.|THIS WEEK")]
        [InlineData("weekly", "2026-11-30", Today, "WEEK OF 30 NOVEMBER||THIS WEEK")]
        [InlineData("monthly", "2026-11", Today, "LAST MONTH|It shows beside your name until January.|THIS MONTH")]
        [InlineData("monthly", "2026-12", "2027-01-05", "LAST MONTH|It shows beside your name until February.|THIS MONTH")]
        [InlineData("monthly", "2026-10", Today, "OCTOBER||THIS MONTH")]
        public void A_closed_period_says_which_it_was_and_how_long_its_tag_shows(string kind, string period, string day, string says)
        {
            LeagueClosedPicture closed = ClosedOf(kind, period, place: 2, size: 9, day);

            Assert.Equal(says, closed.Heading + "|" + closed.TagShows.Or(string.Empty) + "|" + closed.Plate);
            Assert.Equal(kind == "weekly", closed.Days.HasValue);
        }

        [Theory]
        [InlineData(1, "1ST", "1|ST")]
        [InlineData(2, "2ND", "2|ND")]
        [InlineData(3, "3RD", "3|RD")]
        [InlineData(4, "4TH", "TOP|10")]
        [InlineData(10, "10TH", "TOP|10")]
        [InlineData(11, "11TH", "TOP|20")]
        [InlineData(12, "12TH", "TOP|20")]
        [InlineData(13, "13TH", "TOP|20")]
        [InlineData(20, "20TH", "TOP|20")]
        [InlineData(21, "21ST", "TOP|100")]
        [InlineData(22, "22ND", "TOP|100")]
        [InlineData(93, "93RD", "TOP|100")]
        [InlineData(101, "101ST", "TOP|100")]
        [InlineData(111, "111TH", "TOP|100")]
        [InlineData(113, "113TH", "TOP|100")]
        public void A_place_has_its_ending_and_its_band_s_tag(int place, string whole, string tag)
        {
            LeagueClosedPicture closed = ClosedOf("monthly", "2026-11", place, size: 120, Today);

            Assert.Equal((whole, "OF 120"), (closed.Place.Whole, closed.Place.Of));
            Assert.Equal(tag, closed.Tag.Start + "|" + closed.Tag.End);
        }

        [Fact]
        public void Every_string_of_the_league_s_pictures_keeps_the_copy_rules()
        {
            object[] pictures =
            {
                LeagueIntroPicture.Instance,
                Enum.GetValues<TicketForm>().Select(form => LeagueIntroPicture.TitleOn(form)),
                PageOf(PlayerOn(LeagueSample.Week), LeagueKind.Weekly),
                PageOf(PlayerOn(LeagueSample.Month), LeagueKind.Monthly),
                PageOf(PlayerOn(LeagueSample.Sign), LeagueKind.Weekly),
                PageOf(PlayerOn(LeagueSample.Asking), LeagueKind.Weekly),
                PageOf(PlayerOn(LeagueSample.Offline), LeagueKind.Weekly),
                PageOf(PlayerOn(LeagueSample.Waiting), LeagueKind.Weekly),
                ClosedOf("weekly", "2026-12-07", place: 1, size: 30, Today),
                ClosedOf("monthly", "2026-11", place: 30, size: 100, Today),
                ClosedOf("monthly", "2026-10", place: 11, size: 100, Today),
                Enum.GetValues<TicketForm>().Select(form => StartOf(LeagueKind.Weekly).LinesOn(form).Concat(StartOf(LeagueKind.Monthly).LinesOn(form))),
            };

            IReadOnlyList<string> strings = PictureStrings.Of(pictures);

            Assert.True(strings.Count > 600, "The walk found only " + Number(strings.Count) + " strings.");
            Assert.Empty(strings.SelectMany(text => CopyRules.BrokenBy(text).Select(rule => "'" + text + "' " + rule)));
        }

        private static LeagueStartPicture StartOf(LeagueKind kind) =>
            Assert.IsType<LeagueBodyPicture.Start>(PageOf(Started(daily: null, In()), kind).Body).Waiting;

        /// <summary>The table of a group with these points, from the most down: "3 2 1", "0*16" for sixteen with none, "60..28" for one at each.</summary>
        private static LeagueTablePicture TableOf(LeagueKind kind, string points, int you)
        {
            LeaguePoints[] all = points.Split(' ').SelectMany(PointsIn).Select(value => new LeaguePoints(value)).ToArray();
            IReadOnlyList<LeaguePlace> places = LeagueRules.PlacesOf(all);
            var rows = new JArray();
            for (int index = 0; index < all.Length; index++)
            {
                var row = new JObject { ["name"] = new JArray(index, index), ["place"] = places[index].Value, ["points"] = all[index].Value };
                if (index == you)
                {
                    row["you"] = true;
                }

                rows.Add(row);
            }

            string period = kind == LeagueKind.Weekly ? "2026-12-14" : "2026-12";
            JObject book = In();
            book[kind == LeagueKind.Weekly ? "week" : "month"] = new JObject { ["days-left"] = 3, ["period"] = period, ["rows"] = rows };
            return Assert.IsType<LeagueBodyPicture.Table>(PageOf(Started(daily: null, book), kind).Body).Group;
        }

        private static IEnumerable<int> PointsIn(string part)
        {
            string[] repeated = part.Split('*');
            string[] range = part.Split("..");
            return repeated.Length == 2 ? Enumerable.Repeat(Value(repeated[0]), Value(repeated[1]))
                : range.Length == 2 ? Enumerable.Range(Value(range[1]), Value(range[0]) - Value(range[1]) + 1).Reverse()
                : new[] { Value(part) };
        }

        private static LeagueClosedPicture ClosedOf(string kind, string period, int place, int size, string day)
        {
            JObject book = In();
            book["results"] = new JArray(new JObject
            {
                ["band"] = LeagueAnswerJson.NameOf(LeagueRules.BandOf(new LeaguePlace(place))),
                ["kind"] = kind,
                ["period"] = period,
                ["place"] = place,
                ["points"] = 7,
                ["size"] = size,
            });
            Navigator navigator = Started(daily: null, book, day);
            navigator.ShowDaily();
            navigator.ShowLeague();
            return LeagueClosedPicture.Of(Assert.IsType<AppScreen.LeagueClosed>(navigator.Screen));
        }

        /// <summary>The league's page on the tab, opened from the Daily Lot's page unless it is open.</summary>
        private static LeaguePicture PageOf(Navigator navigator, LeagueKind kind)
        {
            if (navigator.Screen is not AppScreen.League)
            {
                navigator.ShowDaily();
                navigator.ShowLeague();
            }

            navigator.ShowLeague(kind);
            return LeaguePicture.Of(Assert.IsType<AppScreen.League>(navigator.Screen));
        }

        private static Navigator PlayerOn(LeagueSample sample)
        {
            DailyDesk daily = LeagueSamples.DailyOf(sample, new DiskLevelTexts());
            Navigator navigator = StartedOver(daily, LeagueSamples.DeskOf(sample, daily));
            LeagueSamples.Open(sample, navigator);
            return navigator;
        }

        /// <summary>The game started over the kept books, the league's server answering nothing yet.</summary>
        private static Navigator Started(JObject? daily, JObject league, string day = Today)
        {
            var server = new ModuleDailyServer(new DateTimeOffset(DateTime.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture), TimeSpan.Zero).AddHours(12))
            {
                HoldsAnswers = true,
            };
            var books = new MemoryDailyBooks { Kept = daily is null ? Option.None<string>() : Option.Some(daily.ToString()) };
            var desk = new DailyDesk(books, server, () => new UtcInstant(server.Now.ToUnixTimeSeconds()), new ManualClock(0));
            return StartedOver(desk, new LeagueDesk(new MemoryLeagueBooks { Kept = Option.Some(league.ToString()) }, new ModuleLeagueServer(server), desk));
        }

        private static Navigator StartedOver(DailyDesk daily, LeagueDesk league) => new(
            new MemorySaves(DailySamples.Save),
            new RecordingCatalogues().Load,
            OwnerCode.Shipped,
            new ManualClock(0),
            new RecordingAttemptLog(),
            new RecordingOfferBook(),
            new LaterAnalyst(),
            Option.Some(daily),
            Option.Some(league));

        /// <summary>The book of a player in the league with no table yet.</summary>
        private static JObject In() => new()
        {
            ["format"] = "covered-lot-league",
            ["formatVersion"] = 1,
            ["membership"] = "in",
            ["results"] = new JArray(),
        };

        private static string Cut(LeagueSheetPicture sheet) =>
            string.Join(" ", sheet.Above.Select(Cut).Concat(sheet.You.HasValue ? new[] { "YOU" } : Array.Empty<string>()).Concat(sheet.Below.Select(Cut)));

        private static string Cut(LeaguePagePicture page) => Number(page.Rows.Count) + "/" + (page.Tag.TryGet(out PlaceTagPicture? tag) ? tag.Text : string.Empty);

        private static string HoleOf(Option<LeagueDayPicture> place) =>
            place.TryGet(out LeagueDayPicture? day) ? day.Points.Or(day.Hole.ToString()) : throw new XunitException("The week has a place without a day.");

        private static int Value(string digits) => int.Parse(digits, CultureInfo.InvariantCulture);

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
