using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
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
    /// The captures run's samples of the Daily Lot show what the picked design's pages show (docs/design-q198/pick/daily.html
    /// and home.html, with the figures of kit/data.js): the same words and numbers in each state, on 17 December 2026, so the
    /// captures can be laid beside the design's pictures.
    /// </summary>
    public sealed class DailySamplesTests
    {
        [Theory]
        [InlineData(DailySample.FirstDay, "17 NOT PLAYED YET NEW")]
        [InlineData(DailySample.NotPlayed, "17 NOT PLAYED YET")]
        [InlineData(DailySample.TryOpen, "17 TRY IS OPEN")]
        [InlineData(DailySample.Solved, "17 SOLVED")]
        [InlineData(DailySample.SolvedOverPar, "17 SOLVED")]
        [InlineData(DailySample.NotSolved, "17 NOT SOLVED")]
        [InlineData(DailySample.SolvedLater, "17 SOLVED LATER")]
        [InlineData(DailySample.Offline, "17 NOT PLAYED YET")]
        public void Home_s_ticket_says_how_the_design_s_player_stands(DailySample sample, string says)
        {
            AppScreen.Home home = Assert.IsType<AppScreen.Home>(PlayerWith(sample).Screen);
            DailyTicketPicture ticket = TicketOf(Held(home.DailyTicket));

            Assert.Equal(says, string.Join(" ", new[] { ticket.DayOfMonth, ticket.State, ticket.Badge.Or(string.Empty) }.Where(word => word.Length > 0)));
            Assert.Equal(Option.Some(new LevelNumber(34)), home.Next);
        }

        [Fact]
        public void The_page_is_dated_as_the_design_s()
        {
            DailyPicture page = PageOf(DailySample.NotPlayed);

            Assert.Equal(("DAILY LOT", "THURSDAY", "17", "DECEMBER", "PLAY"), (page.Title, page.Weekday, page.DayOfMonth, page.Month, page.Plate));
        }

        [Theory]
        [InlineData(DailySample.NotPlayed, 23, 6, 11)]
        [InlineData(DailySample.TryOpen, 23, 6, 11)]
        [InlineData(DailySample.NotSolved, 23, 6, 11)]
        [InlineData(DailySample.Solved, 24, 7, 11)]
        [InlineData(DailySample.SolvedOverPar, 24, 7, 11)]
        [InlineData(DailySample.SolvedLater, 24, 7, 11)]
        public void The_player_s_totals_are_the_design_s(DailySample sample, int solved, int running, int best)
        {
            DailyCounts counts = Assert.IsType<AppScreen.Daily>(PageOn(sample).Screen).Page.Counts;

            Assert.Equal((solved, running, best), (counts.Solved, counts.Running, counts.Best));
        }

        /// <summary>The design's page of a player without a running count (pick/daily.html, "young"), but for the skin the reward will have.</summary>
        [Fact]
        public void With_their_streak_off_the_player_s_totals_are_the_design_s()
        {
            Navigator navigator = PageOn(DailySample.NotPlayed);
            navigator.LeaveDaily();
            navigator.SwitchStreak(StreakSwitch.Off);
            navigator.ShowDaily();

            DailyDaysPicture.Totals totals = Assert.IsType<DailyDaysPicture.Totals>(DailyPicture.Of(Assert.IsType<AppScreen.Daily>(navigator.Screen)).Days);

            Assert.Equal("23 DAYS SOLVED, 11 BEST STREAK", totals.Solved + " " + totals.SolvedWord + ", " + totals.Best + " " + totals.BestWord);
            Assert.Equal("At 30 days: 300 gold and a skin.", LineOf(totals.Reward));
        }

        [Fact]
        public void A_year_of_days_but_today_s_makes_the_longest_totals_and_the_longest_reward_to_come()
        {
            DailyDesk desk = DailySamples.DeskAfterAYear(new DiskLevelTexts());

            DailyPage page = desk.PageOf(desk.Today);

            Assert.IsType<DailyStanding.NotPlayed>(page.Standing);
            Assert.Equal((364, 364, 364), (page.Counts.Solved, page.Counts.Running, page.Counts.Best));
        }

        [Fact]
        public void Everyone_s_first_tries_are_the_design_s()
        {
            EveryonePicture.Figures everyone = Assert.IsType<EveryonePicture.Figures>(Held(PageOf(DailySample.Solved).Everyone));

            Assert.Equal("64%", everyone.Percent);
            Assert.Equal(new[] { "3 214", "4 391", "5 158", "6 49" }, everyone.Wins.Select(bar => bar.Label + " " + bar.Players));
            Assert.Equal("465", everyone.Unsolved.Players);
        }

        /// <summary>The design's page with the day won, with a bay more than par, and won on a later try (pick/daily.html, "won", "won2" and "later").</summary>
        [Fact]
        public void What_a_win_came_to_is_the_design_s()
        {
            DailyWinPicture atPar = Assert.IsType<DailyFacePicture.Solved>(PageOf(DailySample.Solved).Face).Win;
            DailyWinPicture overPar = Assert.IsType<DailyFacePicture.Solved>(PageOf(DailySample.SolvedOverPar).Face).Win;
            DailyWinPicture later = Assert.IsType<DailyFacePicture.SolvedLater>(PageOf(DailySample.SolvedLater).Face).Win;

            Assert.Equal(new[] { "Three 3 of 3 +30", "Two 4 of 3 +20", "Two 4 of 3 +20" }, new[] { atPar, overPar, later }.Select(win => win.Stars + " " + win.Bays + " of " + win.Par + " " + win.Gold));
        }

        /// <summary>The highest the chart gets: par's bar and the next one are both the fullest, with the longest counts there are.</summary>
        [Fact]
        public void An_easy_day_has_its_two_fullest_bars_side_by_side_with_the_longest_counts()
        {
            Navigator navigator = PlayerOver(DailySamples.DeskOnAnEasyDay(DailySample.SolvedOverPar, new DiskLevelTexts()));
            navigator.ShowDaily();
            DailyPicture page = DailyPicture.Of(Assert.IsType<AppScreen.Daily>(navigator.Screen));

            EveryonePicture.Figures everyone = Assert.IsType<EveryonePicture.Figures>(Held(page.Everyone));

            Assert.Equal(new[] { "3 9999 100", "4 9999 100 yours", "5 0 6", "6 0 6" }, everyone.Wins.Select(bar =>
                bar.Label + " " + bar.Players + " " + bar.HeightIn(new VerticalPanelUnits(100)).Value + (bar.IsYours ? " yours" : string.Empty)));
        }

        /// <summary>docs/design-q198/pick/share.html.</summary>
        [Fact]
        public void The_picture_SHARE_sends_says_what_the_design_s_says()
        {
            SharedDayPicture shared = Held(PageOf(DailySample.Solved).Shared);

            Assert.Equal(
                "DAILY LOT 17 DECEMBER, SOLVED Three, 3 BAYS PAR 3",
                shared.Name + " " + shared.DayOfMonth + " " + shared.Month + ", " + shared.Stamp + " " + shared.Stars + ", "
                    + string.Join(" ", shared.Bays, shared.BaysWord, shared.ParWord, shared.Par));
        }

        [Fact]
        public void Without_a_connection_PLAY_brings_the_design_s_notice()
        {
            Navigator navigator = PageOn(DailySample.Offline);
            navigator.PlayDaily();

            SlipPicture slip = Held(DailyPicture.Of(Assert.IsType<AppScreen.Daily>(navigator.Screen)).Slip);

            Assert.Equal("NO CONNECTION", slip.Heading);
        }

        [Fact]
        public void A_first_try_begins_at_a_covered_lot_with_the_design_s_par_and_bays()
        {
            Navigator navigator = PageOn(DailySample.TryOpen);
            navigator.PlayDaily();

            GameSession session = Held(navigator.Screen.SessionInPlay);

            Assert.Equal((3, 6), (session.Entry.PeakPar.Bays.Value, session.Entry.Level.Bays.Value));
            Assert.Contains(session.Entry.Level.Vehicles, vehicle => vehicle.StartsCovered);
            Assert.Equal(0, session.MovesMade.Value);
        }

        private static string LineOf(Option<RewardLine> reward) => Held(reward).Days + " " + Held(reward).Given;

        private static DailyTicketPicture TicketOf(DailyPage page) => DailyTicketPicture.Of(page, Option.None<LeagueInShort>());

        private static DailyPicture PageOf(DailySample sample) => DailyPicture.Of(Assert.IsType<AppScreen.Daily>(PageOn(sample).Screen));

        private static Navigator PageOn(DailySample sample)
        {
            Navigator navigator = PlayerWith(sample);
            navigator.ShowDaily();
            return navigator;
        }

        private static Navigator PlayerWith(DailySample sample) => PlayerOver(DailySamples.DeskOf(sample, new DiskLevelTexts()));

        private static Navigator PlayerOver(DailyDesk desk) => new(
            new MemorySaves(DailySamples.Save),
            new RecordingCatalogues().Load,
            OwnerCode.Shipped,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            Desks.None.With(desk));

        private static T Held<T>(Option<T> option)
            where T : class => option.TryGet(out T? value) ? value : throw new XunitException("Nothing is held.");
    }
}
