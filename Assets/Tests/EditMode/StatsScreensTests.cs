using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The player's stats (Q101, drawn as Q229 approved), opened as a player opens them, for the players of
    /// <see cref="StatsSamples"/>. The settings have the plate that leads to them once a level is won, and Back leads there
    /// again. The ticket lies whole in every window the design was drawn in and in two narrower ones, with a year of days too;
    /// on an inner screen its long tear line lies on the fold, and the settings' plates keep clear of it.
    /// </summary>
    [HostileCulture]
    public sealed class StatsScreensTests : PaperScreensFixture
    {
        /// <summary>How far two things may lie from where they belong: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        private static readonly PaperWindow[] Windows = PaperWindow.All.Concat(PaperWindow.Narrower).ToArray();

        [Test]
        public void The_ticket_lies_whole_in_every_window([Values] StatsSample sample) => CheckInEveryWindow(() => PlayerOf(sample));

        [Test]
        public void The_ticket_holds_a_year_of_days_in_every_window() => CheckInEveryWindow(PlayerOfAYear);

        /// <summary>
        /// Sizes are rounded to the display's pixels, so a part that takes its room from another's size may rest at one density
        /// and go back and forth for ever at the next. The panel then logs an error, which fails the test.
        /// </summary>
        [Test]
        public void The_ticket_comes_to_rest_at_other_densities_too([Values(2f, 2.3f, 2.56f, 3.2f, 3.6f)] float pixelsPerUnit)
        {
            foreach (PaperWindow window in Windows.Where(each => each.Size.x < 1000f))
            {
                ScreenHost host = OpenTheStats(PlayerOf(StatsSample.Player), window.At(pixelsPerUnit));
                Assert.That(BoundOf(host.Stats, StyleNames.StatsPaper).height, Is.GreaterThan(0f), "the paper's height at " + window);
                host.RemoveFromHierarchy();
            }
        }

        [Test]
        public void A_phone_s_ticket_has_the_campaign_the_bays_and_the_daily_lot_one_under_the_other()
        {
            ScreenHost host = OpenTheStats(PlayerOf(StatsSample.Player), PaperWindow.Phone);

            Assert.That(ShownElements.LabelTexts(host.Stats), Is.EqualTo(new[]
            {
                "CAMPAIGN", "33", "LEVELS PASSED", "71", "9 OF 12", "COVERED LEVELS", "WITHOUT INSIGHT",
                "MOST BAYS USED", "14", "10", "9", "AT PAR", "ONE OVER", "MORE", "PAR",
                "DAILY LOT", "23", "DAYS", "SOLVED", "17", "ON THE", "FIRST TRY", "11", "BEST", "STREAK",
                "STATS",
            }));
        }

        [Test]
        public void An_open_ticket_has_the_bays_last_and_each_day_s_figure_over_one_line()
        {
            ScreenHost host = OpenTheStats(PlayerOf(StatsSample.Player), PaperWindow.TabletSide);

            Assert.That(ShownElements.LabelTexts(host.Stats), Is.EqualTo(new[]
            {
                "CAMPAIGN", "33", "LEVELS PASSED", "71", "9 OF 12", "COVERED LEVELS", "WITHOUT INSIGHT",
                "DAILY LOT", "23", "DAYS SOLVED", "17", "ON THE FIRST TRY", "11", "BEST STREAK",
                "MOST BAYS USED", "14", "10", "9", "AT PAR", "ONE OVER", "MORE", "PAR",
                "STATS",
            }));
        }

        [TestCase(StatsSample.NewPlayer, "Opens when you", "pass level 20.")]
        [TestCase(StatsSample.NoDaySolved, "No day", "solved yet.")]
        public void Before_the_first_day_solved_the_daily_lot_s_stub_has_a_sentence_and_the_day_s_lot(StatsSample sample, string first, string second)
        {
            ScreenHost host = OpenTheStats(PlayerOf(sample), PaperWindow.Phone);

            Assert.That(ShownElements.LabelTexts(TheOne(host.Stats, StyleNames.StatsDaily)), Is.EqualTo(new[] { "DAILY LOT", first, second }));
            Assert.That(BoundOf(host.Stats, StyleNames.StatsLot).width, Is.GreaterThan(0f), "the lot's width");
        }

        [Test]
        public void Without_a_covered_level_won_the_stars_stand_alone()
        {
            ScreenHost host = OpenTheStats(PlayerOf(StatsSample.NewPlayer), PaperWindow.Phone);

            Assert.That(ShownElements.LabelTexts(TheOne(host.Stats, StyleNames.StatsGot)), Is.EqualTo(new[] { "19" }));
        }

        [Test]
        public void An_inner_screen_s_fold_lies_on_the_ticket_s_long_tear_line()
        {
            foreach (PaperWindow window in Windows.Where(each => each.Size.x is > 600f and < 800f))
            {
                ScreenHost host = OpenTheStats(PlayerOf(StatsSample.Player), window);

                Rect campaign = BoundOf(host.Stats, StyleNames.StatsCampaign);
                Rect daily = BoundOf(host.Stats, StyleNames.StatsDaily);
                Rect bays = BoundOf(host.Stats, StyleNames.StatsBays);
                Assert.That(bays.xMin, Is.EqualTo(window.Size.x / 2f).Within(Rounding), "the bays' left end at " + window);
                Assert.That(campaign.xMax, Is.EqualTo(bays.xMin).Within(Rounding), "the campaign's right end at " + window);
                Assert.That(daily.yMin, Is.EqualTo(campaign.yMax).Within(Rounding), "the Daily Lot's top, under the campaign, at " + window);
                Assert.That(daily.yMax, Is.EqualTo(bays.yMax).Within(Rounding), "the two halves' feet at " + window);
                host.RemoveFromHierarchy();
            }
        }

        /// <summary>The figure keeps its line's width, so with more digits it is set smaller.</summary>
        [TestCase("33")]
        [TestCase("133")]
        [TestCase("1033")]
        public void The_levels_passed_are_as_wide_as_the_line_under_them(string levels)
        {
            pixelsPerPoint = PaperWindow.Phone.PixelsPerUnit;
            panelSize = PaperWindow.Phone.Size;
            var figure = new GiantFigure(StyleNames.StatsGiant, levels);
            var line = new Label("LEVELS PASSED");
            line.AddToClassList(StyleNames.StatsPassed);
            var stub = new VisualElement();
            stub.AddToClassList(StyleNames.StatsCampaign);
            stub.Add(figure);
            stub.Add(line);
            rootVisualElement.Add(stub);
            simulate.FrameUpdate();
            simulate.FrameUpdate();

            Assert.That(figure.layout.width, Is.GreaterThanOrEqualTo(WidthOfWords(figure) - Rounding), "the figure's box, which holds the blank beside its digits too");
            Assert.That(WidthOfWords(figure) + (2f * figure.resolvedStyle.marginLeft), Is.EqualTo(WidthOfWords(line)).Within(5f), "the digits' width, beside the line's");
            Assert.That(figure.layout.height, Is.EqualTo(0.69f * figure.resolvedStyle.fontSize).Within(Rounding), "its box's height, as high as its digits");
        }

        [Test]
        public void The_settings_have_no_way_to_the_stats_before_the_first_level_won()
        {
            ScreenHost host = OpenTheSettings(PlayerOver(TestSave.Start(new TestPlayer.Owner(TestForm.A)), Desks.None), PaperWindow.Phone);

            Assert.That(Plates(host.SettingsView, StyleNames.SettingsStats), Is.Empty);
        }

        [Test]
        public void The_plate_in_the_settings_opens_the_stats_and_both_ways_back_lead_to_the_settings()
        {
            ScreenHost host = OpenTheSettings(PlayerOf(StatsSample.Player), PaperWindow.Phone);
            List<string> plate = Texts(TheOne(host.SettingsView, StyleNames.SettingsStats), StyleNames.ButtonLabel);
            Click(simulate, host, host.SettingsView, StyleNames.SettingsStats);
            bool open = Shows(host, StyleNames.Stats) && !Shows(host, StyleNames.Settings);

            Click(simulate, host, host.Stats.Q<PaperBar>(), StyleNames.Press4);
            bool backByThePlate = Shows(host, StyleNames.Settings) && !Shows(host, StyleNames.Stats);
            Click(simulate, host, host.SettingsView, StyleNames.SettingsStats);
            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(plate, Is.EqualTo(new[] { "STATS" }), "the plate's word");
            Assert.That(open, Is.True, "whether the plate opened the stats in the settings' place");
            Assert.That(backByThePlate, Is.True, "whether the page's plate led to the settings again");
            Assert.That(taken, Is.True, "whether the screens took Android's Back");
            Assert.That(Shows(host, StyleNames.Settings), Is.True, "whether Back led to the settings again");
            Assert.That(Shows(host, StyleNames.Stats), Is.False, "whether the stats show after Back");
        }

        [Test]
        public void The_settings_show_whole_with_no_plate_on_a_fold()
        {
            var faults = new List<string>();
            foreach (PaperWindow window in Windows)
            {
                ScreenHost host = OpenTheSettings(PlayerOf(StatsSample.Player), window);
                faults.AddRange(FaultsOf(host.SettingsView, window).Select(fault => "at " + window + " " + fault));
                faults.AddRange(ShownElements.OfType<PlateButton>(host.SettingsView).Where(plate => window.FoldsThrough(plate.worldBound))
                    .Select(plate => "at " + window + " on the fold: " + string.Join(".", plate.GetClasses()) + " at " + plate.worldBound));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        private void CheckInEveryWindow(System.Func<Navigator> player)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in Windows)
            {
                ScreenHost host = OpenTheStats(player(), window);
                faults.AddRange(FaultsOf(host.Stats, window).Select(fault => "at " + window + " " + fault));
                faults.AddRange(CrowdedIn(host.Stats).Select(fault => "at " + window + " " + fault));
                Rect paper = BoundOf(host.Stats, StyleNames.StatsPaper);
                if (!window.HoldsClear(paper))
                {
                    faults.Add("at " + window + " the paper runs off the window: " + paper);
                }

                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        /// <summary>The figures of the days that run into each other, and the counts over the bays that run into the heading over them.</summary>
        private static IEnumerable<string> CrowdedIn(VisualElement page)
        {
            Rect heading = BoundOf(TheOne(page, StyleNames.StatsBays), StyleNames.StatsHead);
            foreach (VisualElement count in ShownElements.WithClass(page, StyleNames.StatsCount).Where(count => count.worldBound.yMin < heading.yMax - Rounding))
            {
                yield return "a count at " + count.worldBound + " runs into its heading at " + heading;
            }

            if (ShownElements.WithClass(page, StyleNames.StatsSolved).FirstOrDefault() is { } solved
                && solved.worldBound.Overlaps(BoundOf(page, StyleNames.StatsOthers)))
            {
                yield return "the days solved at " + solved.worldBound + " run into the others";
            }
        }

        private ScreenHost OpenTheSettings(Navigator navigator, PaperWindow window)
        {
            ScreenHost host = Show(navigator, window);
            Click(simulate, host, host.Home, StyleNames.HomeSettings);

            return host;
        }

        private ScreenHost OpenTheStats(Navigator navigator, PaperWindow window)
        {
            ScreenHost host = OpenTheSettings(navigator, window);
            Click(simulate, host, host.SettingsView, StyleNames.SettingsStats);

            return host;
        }

        private static Navigator PlayerOf(StatsSample sample) => PlayerOver(StatsSamples.SaveOf(sample), StatsSamples.DesksOf(sample, new ResourcesLevelTexts()));

        private static Navigator PlayerOfAYear() =>
            PlayerOver(StatsSamples.SaveOf(StatsSample.Player), Desks.None.With(DailySamples.DeskAfterAYear(new ResourcesLevelTexts())));
    }
}
