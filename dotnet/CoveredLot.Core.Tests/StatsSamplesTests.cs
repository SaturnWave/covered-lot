using System;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Stats;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The captures run's samples of the stats show what the approved drawings show (docs/design-q198/STATES-Q228.md, 2.3, and
    /// pick/stats.html), stub by stub; and a single level or day has its word in the singular.
    /// </summary>
    public sealed class StatsSamplesTests
    {
        [Theory]
        [InlineData(StatsSample.Player, "CAMPAIGN: 33 LEVELS PASSED, 71 stars, 9 OF 12 COVERED LEVELS+WITHOUT INSIGHT")]
        [InlineData(StatsSample.NewPlayer, "CAMPAIGN: 8 LEVELS PASSED, 19 stars")]
        [InlineData(StatsSample.NoDaySolved, "CAMPAIGN: 33 LEVELS PASSED, 71 stars, 9 OF 12 COVERED LEVELS+WITHOUT INSIGHT")]
        public void The_campaign_s_stub_says_what_the_design_s_says(StatsSample sample, string says)
        {
            StatsCampaignPicture campaign = PageOf(sample).Campaign;

            Assert.Equal(says, WordsOf(campaign));
        }

        [Theory]
        [InlineData(StatsSample.Player, "MOST BAYS USED: 14 AT PAR in Blue, PAR, 10 ONE OVER in Yellow, 9 MORE in Green")]
        [InlineData(StatsSample.NewPlayer, "MOST BAYS USED: 5 AT PAR in Blue, PAR, 1 ONE OVER in Yellow, 2 MORE in Green")]
        public void The_bays_stub_sorts_the_levels_passed(StatsSample sample, string says)
        {
            StatsBaysPicture bays = PageOf(sample).Bays;
            string[] words = bays.Bays.Select(bay => bay.Count + " " + bay.Word + " in " + bay.Colour).ToArray();

            Assert.Equal(says, bays.Heading + ": " + words[0] + ", " + bays.Par + ", " + words[1] + ", " + words[2]);
            Assert.Equal(bays.Bays.Select(bay => bay.Count), bays.Bays.Select(bay => DuelWords.Number(bay.Levels)));
        }

        [Theory]
        [InlineData(StatsSample.Player, "DAILY LOT: 23 DAYS+SOLVED, 17 ON THE+FIRST TRY, 11 BEST+STREAK")]
        [InlineData(StatsSample.NewPlayer, "DAILY LOT: Opens when you+pass level 20.")]
        [InlineData(StatsSample.NoDaySolved, "DAILY LOT: No day+solved yet.")]
        public void The_Daily_Lot_s_stub_says_what_the_design_s_says(StatsSample sample, string says) => Assert.Equal(says, WordsOf(PageOf(sample).Daily));

        [Fact]
        public void The_page_is_called_stats() => Assert.Equal("STATS", PageOf(StatsSample.Player).Title);

        [Fact]
        public void A_large_window_prints_the_words_of_a_figure_in_one_line()
        {
            StatsDailyPicture.Totals daily = Assert.IsType<StatsDailyPicture.Totals>(PageOf(StatsSample.Player).Daily);

            Assert.Equal(new[] { "DAYS SOLVED", "ON THE FIRST TRY", "BEST STREAK" }, new[] { daily.Solved, daily.OnTheFirstTry, daily.BestStreak }.Select(figure => figure.InOneLine));
        }

        [Fact]
        public void One_level_and_one_day_are_counted_in_the_singular()
        {
            // The owner of these books has won level 20 alone, at par.
            StatsPicture page = Of(KeptDailyBooks.Started(KeptDailyBooks.Days("2026-12-16", "2")));

            Assert.Equal("CAMPAIGN: 1 LEVEL PASSED, 3 stars", WordsOf(page.Campaign));
            Assert.Equal("DAILY LOT: 1 DAY+SOLVED, 0 ON THE+FIRST TRY, 1 BEST+STREAK", WordsOf(page.Daily));
        }

        [Fact]
        public void Every_word_of_the_stats_keeps_the_rules_of_the_game_s_text()
        {
            object[] pictures = Enum.GetValues<StatsSample>().Select(sample => (object)PageOf(sample)).ToArray();

            Assert.All(PictureStrings.Of(pictures), text => Assert.Empty(CopyRules.BrokenBy(text)));
        }

        private static StatsPicture PageOf(StatsSample sample) => Of(SamplePlayers.WithStats(sample));

        private static StatsPicture Of(Navigator navigator) =>
            navigator.Stats.TryGet(out PlayerStats? stats) ? StatsPicture.Of(stats) : throw new XunitException("The player has no stats.");

        private static string WordsOf(StatsCampaignPicture campaign) =>
            campaign.Heading + ": " + campaign.Passed + " " + campaign.PassedWords + ", " + campaign.Stars + " stars"
            + (campaign.Covered.TryGet(out StatsFigure? covered) ? ", " + WordsOf(covered) : string.Empty);

        private static string WordsOf(StatsDailyPicture daily) => daily.Heading + ": " + daily switch
        {
            StatsDailyPicture.StillToCome waiting => string.Join("+", waiting.Sentence),
            StatsDailyPicture.Totals totals => WordsOf(totals.Solved) + ", " + WordsOf(totals.OnTheFirstTry) + ", " + WordsOf(totals.BestStreak),
            _ => throw new XunitException("Not a stub of the Daily Lot."),
        };

        /// <summary>"17 ON THE+FIRST TRY"</summary>
        private static string WordsOf(StatsFigure figure) => figure.Figure + " " + string.Join("+", figure.Lines);
    }
}
