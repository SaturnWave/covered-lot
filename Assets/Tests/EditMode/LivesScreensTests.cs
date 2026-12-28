using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleMeta;
using SharedClient;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The player's lives on the home (Q102, Q104, drawn as Q229 approved), driven as a player drives them, for the picked
    /// design's own player (<see cref="LivesSamples"/>), in the windows the design was drawn in. Their count stands beside the
    /// gold. PLAY without a life opens the card in place of the level: it lies whole in every window, with what is pressed
    /// clear of a fold, says how long the next life takes, keeps up with the time and stands still when a life comes back. An
    /// ad brings one, the Daily Lot needs none, and BACK, the card's and Android's, puts the card away.
    /// </summary>
    [HostileCulture]
    public sealed class LivesScreensTests : PaperScreensFixture
    {
        /// <summary>How far two things may lie into each other, or one from where it was: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        private const string WatchAnAd = "WATCH AN AD: +1 LIFE";

        private static readonly LivesSample[] Cards = { LivesSample.NoneHeld, LivesSample.NoAdLeft, LivesSample.OneBack };

        [Test]
        [LongerInSwedish]
        public void The_card_lies_whole_in_every_window([ValueSource(nameof(Cards))] LivesSample sample)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = Show(AtHome(sample), window);
                faults.AddRange(FaultsOf(CardOver(host), window).Select(fault => "at " + window + " " + fault));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [TestCase(1)]
        [TestCase(9)]
        [TestCase(30)]
        public void Any_minutes_to_the_next_life_fit_the_card(int minutes)
        {
            UtcInstant now = MinutesBeforeTheNext(minutes);
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = Show(AtHomeBy(() => now), window);
                Assert.That(FigureOf(host), Is.EqualTo(minutes.ToString(CultureInfo.InvariantCulture)), "the minutes at " + window);
                faults.AddRange(FaultsOf(CardOver(host), window).Select(fault => "at " + window + " " + fault));
                Rect figure = BoundOf(CardOver(host), StyleNames.LivesFigure);
                Rect unit = BoundOf(CardOver(host), StyleNames.LivesUnit);
                if (figure.xMax > unit.xMin + Rounding)
                {
                    faults.Add("at " + window + " the figure " + figure + " runs into its unit " + unit);
                }

                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        /// <summary>
        /// Sizes are rounded to the display's pixels, so a part that takes its room from another's size may rest at one density
        /// and go back and forth for ever at the next. The panel then logs an error, which fails the test.
        /// </summary>
        [Test]
        public void The_card_comes_to_rest_at_other_densities_too([Values(2f, 2.3f, 2.56f, 3.2f, 3.6f)] float pixelsPerUnit)
        {
            foreach (PaperWindow window in PaperWindow.All.Where(each => each.Size.x <= 500f).Append(PaperWindow.InnerSide))
            {
                foreach (LivesSample sample in new[] { LivesSample.FourHeld, LivesSample.NoneHeld, LivesSample.OneBack })
                {
                    ScreenHost host = Show(AtHome(sample), window.At(pixelsPerUnit));
                    Assert.That(TheOne(host.Home, StyleNames.Lives).worldBound.height, Is.GreaterThan(0f), "the count's height at " + window);
                    host.RemoveFromHierarchy();
                }
            }
        }

        [Test]
        public void The_card_says_when_the_next_life_comes_and_what_needs_none()
        {
            ScreenHost host = ShowOnAPhone(AtHome(LivesSample.NoneHeld));

            Assert.That(ShownElements.LabelTexts(CardOver(host)), Is.EqualTo(new[]
            {
                "NEXT LIFE IN", "25", "MIN", "One comes back every 30 minutes.", "Passed levels and the Daily Lot need no life.",
                WatchAnAd, "DAILY LOT", "BACK",
            }));
        }

        [Test]
        public void A_large_window_sets_the_two_sentences_side_by_side_in_two_lines_each()
        {
            ScreenHost host = Show(AtHome(LivesSample.NoneHeld), PaperWindow.TabletSide);

            Assert.That(ShownElements.LabelTexts(CardOver(host)), Is.EqualTo(new[]
            {
                "NEXT LIFE IN", "25", "MIN", "One comes back", "every 30 minutes.", "Passed levels and the", "Daily Lot need no life.",
                WatchAnAd, "DAILY LOT", "BACK",
            }));
            List<Rect> sentences = ShownElements.WithClass(CardOver(host), StyleNames.LivesSay).Select(sentence => sentence.worldBound).ToList();
            Assert.That(sentences[1].xMin, Is.GreaterThan(sentences[0].xMax), "the second sentence's left end, against the first's right end");
        }

        [Test]
        public void Without_an_ad_left_the_daily_lot_is_the_way_on()
        {
            ScreenHost host = ShowOnAPhone(AtHome(LivesSample.NoAdLeft));

            Assert.That(ShownElements.LabelTexts(TheOne(CardOver(host), StyleNames.SlipPlates)), Is.EqualTo(new[] { "DAILY LOT", "BACK" }));
        }

        [Test]
        public void Play_without_a_life_opens_the_card_over_the_home_and_back_puts_it_away()
        {
            Navigator navigator = PlayerWith(LivesSample.NoneHeld);
            ScreenHost host = ShowOnAPhone(navigator);
            bool openAtFirst = Shows(host, StyleNames.LivesCard);

            Click(simulate, host, host.Home, StyleNames.PlayButton);
            bool open = Shows(host, StyleNames.LivesCard);
            ClickReading(simulate, host, CardOver(host), "BACK");

            Assert.That(openAtFirst, Is.False, "whether the card showed before PLAY");
            Assert.That(open, Is.True, "whether PLAY opened it");
            Assert.That(Shows(host, StyleNames.LivesCard), Is.False, "whether it shows after BACK");
            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.Home>());
        }

        [Test]
        public void Android_s_back_puts_the_card_away_and_the_home_itself_takes_none()
        {
            ScreenHost host = ShowOnAPhone(AtHome(LivesSample.NoneHeld));

            bool first = StepBack(host);
            bool shows = Shows(host, StyleNames.LivesCard);
            bool second = StepBack(host);

            Assert.That(first, Is.True, "whether the card took Back");
            Assert.That(shows, Is.False, "whether it shows afterwards");
            Assert.That(second, Is.False, "whether the home alone took Back");
        }

        [Test]
        public void An_ad_brings_a_life_with_which_the_level_plays()
        {
            Navigator navigator = AtHome(LivesSample.NoneHeld);
            ScreenHost host = ShowOnAPhone(navigator);

            ClickReading(simulate, host, CardOver(host), WatchAnAd);
            List<string> words = ShownElements.LabelTexts(CardOver(host));
            string held = CountOf(host);
            Click(simulate, host, CardOver(host), StyleNames.PlayButton);

            Assert.That(words, Is.EqualTo(new[] { "YOU HAVE", "1", "LIFE", "Only a failed new level takes one.", "PLAY", "LEVEL 34", "BACK" }));
            Assert.That(held, Is.EqualTo("1"), "the count beside the gold");
            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.Playing>());
        }

        [TestCase(1, "0")]
        [TestCase(TestAds.SecondsToTheReward + 1, "1")]
        public void An_ad_that_covers_the_game_brings_its_life_once_it_is_closed_after_its_seconds_and_no_sooner(int secondsWatched, string livesAfterwards)
        {
            var ads = new TestAds();
            Navigator navigator = PlayerOver(LivesSamples.Save, DesksWith(LivesSamples.DeskOf(LivesSample.NoneHeld)), ads);
            navigator.Play();
            ScreenHost host = ShowOnAPhone(navigator);
            host.ShowAdsOf(ads);

            simulate.Click(PlateReading(CardOver(host), WatchAnAd));
            Pass(host, secondsWatched);
            bool covers = ads.IsShowing;
            string livesUnderIt = CountOf(host);
            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(covers, Is.True, "whether the ad covered the game until it was closed");
            Assert.That(livesUnderIt, Is.EqualTo("0"), "the lives while it did");
            Assert.That(taken, Is.True, "whether Back closed it");
            Assert.That(ads.IsShowing, Is.False, "whether an ad still shows");
            Assert.That(CountOf(host), Is.EqualTo(livesAfterwards), "the lives afterwards");
            Assert.That(Shows(host, StyleNames.LivesCard), Is.True, "whether the card stands over the home");
        }

        [Test]
        public void The_daily_lot_opens_from_the_card_and_the_card_is_gone_after_it()
        {
            ScreenHost host = ShowOnAPhone(AtHome(LivesSample.NoneHeld));

            ClickReading(simulate, host, CardOver(host), "DAILY LOT");
            bool onTheDaysPage = Shows(host, StyleNames.Daily);
            Click(simulate, host, host.Daily.Q<PaperBar>(), StyleNames.Press4);

            Assert.That(onTheDaysPage, Is.True, "whether the day's page showed");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home shows after it");
            Assert.That(Shows(host, StyleNames.LivesCard), Is.False, "whether the card shows over it");
        }

        [Test]
        public void The_card_counts_the_minutes_down_and_says_when_a_life_is_back()
        {
            UtcInstant now = MinutesBeforeTheNext(25);
            ScreenHost host = ShowOnAPhone(AtHomeBy(() => now));
            VisualElement sheet = TheOne(CardOver(host), StyleNames.SlipSheet);

            now = MinutesBeforeTheNext(9);
            Pass(host, seconds: 1);
            string figure = FigureOf(host);
            bool sameSheet = TheOne(CardOver(host), StyleNames.SlipSheet) == sheet;
            now = MinutesBeforeTheNext(0);
            Pass(host, seconds: 1);

            Assert.That(figure, Is.EqualTo("9"), "the minutes a while later");
            Assert.That(sameSheet, Is.True, "whether a passing minute changed the figure alone");
            Assert.That(ShownElements.LabelTexts(CardOver(host)).Take(3), Is.EqualTo(new[] { "YOU HAVE", "1", "LIFE" }));
            Assert.That(CountOf(host), Is.EqualTo("1"), "the count beside the gold");
        }

        /// <summary>An hour in the background brings two lives, for which the card has the word LIVES.</summary>
        [Test]
        public void Two_lives_back_fit_the_card_too()
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every)
            {
                UtcInstant now = MinutesBeforeTheNext(25);
                Navigator navigator = AtHomeBy(() => now);
                now = MinutesBeforeTheNext(-30);
                ScreenHost host = Show(navigator, window);
                Assert.That(ShownElements.LabelTexts(CardOver(host)).Take(3), Is.EqualTo(new[] { "YOU HAVE", "2", "LIVES" }), "the card at " + window);
                faults.AddRange(FaultsOf(CardOver(host), window).Select(fault => "at " + window + " " + fault));
                Rect paper = BoundOf(CardOver(host), StyleNames.LivesPart);
                Rect unit = BoundOf(CardOver(host), StyleNames.LivesUnit);
                if (unit.xMax > paper.xMax)
                {
                    faults.Add("at " + window + " LIVES " + unit + " runs off the paper " + paper);
                }

                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void The_card_stays_where_it_is_when_a_life_comes_back(PaperWindow window)
        {
            UtcInstant now = MinutesBeforeTheNext(25);
            ScreenHost host = Show(AtHomeBy(() => now), window);
            Rect sheet = BoundOf(CardOver(host), StyleNames.SlipSheet);
            Rect strip = BoundOf(CardOver(host), StyleNames.LivesStrip);

            now = MinutesBeforeTheNext(0);
            Pass(host, seconds: 1);

            Assert.That(FigureOf(host), Is.EqualTo("1"), "the premise: the lives on the card");
            AssertAt(sheet, BoundOf(CardOver(host), StyleNames.SlipSheet), "the paper");
            AssertAt(strip, BoundOf(CardOver(host), StyleNames.LivesStrip), "the strip");
        }

        /// <summary>On an inner screen held sideways the fold runs between the figure and the strip (docs/design-q198/pick/home.css, ".slip.life").</summary>
        [Test]
        public void The_fold_across_an_inner_screen_runs_between_the_figure_and_the_strip()
        {
            ScreenHost host = Show(AtHome(LivesSample.NoneHeld), PaperWindow.InnerSide);
            float fold = PaperWindow.InnerSide.Size.y / 2f;

            Assert.That(BoundOf(CardOver(host), StyleNames.LivesFigure).yMax, Is.LessThan(fold), "the figure's foot");
            Assert.That(BoundOf(CardOver(host), StyleNames.LivesStrip).yMin, Is.GreaterThan(fold), "the strip's head");
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void The_count_stands_whole_between_the_widest_gold_and_the_plates_beside_it(PaperWindow window)
        {
            ScreenHost host = Show(PlayerOver(LivesSamples.Save.WithGold(new Gold(12450)), DesksWith(LivesSamples.DeskOf(LivesSample.FourHeld))), window);
            VisualElement count = TheOne(host.Home, StyleNames.Lives);
            Rect levels = TheOne(host.Home, StyleNames.HomeLevels).worldBound;

            Assert.That(ShownElements.LabelTexts(TheOne(host.Home, StyleNames.HomeGold)).First(), Is.EqualTo("12,450"), "the premise: the gold");
            Assert.That(CountOf(host), Is.EqualTo("4"));
            Assert.That(window.HoldsClear(count.worldBound), Is.True, "whether the count lies whole in the window: " + count.worldBound);
            Assert.That(count.worldBound.xMin, Is.GreaterThan(TheOne(host.Home, StyleNames.HomeGold).worldBound.xMax), "the count's left end, against the gold's plate");
            Assert.That(count.worldBound.xMax, Is.LessThan(levels.xMin), "its right end, against LEVELS");
            Assert.That(levels.xMax, Is.LessThan(TheOne(host.Home, StyleNames.HomeSettings).worldBound.xMin), "the right end of LEVELS, against SETTINGS");
            Assert.That(SqueezedLabels(host.Home), Is.Empty, "the home's words with less room than they need");
        }

        [Test]
        public void A_phone_s_bar_shows_levels_without_its_word_beside_the_lives()
        {
            ScreenHost with = ShowOnAPhone(AtHome(LivesSample.FourHeld));
            List<string> beside = ShownElements.LabelTexts(TheOne(with.Home, StyleNames.HomeLevels));
            with.RemoveFromHierarchy();
            ScreenHost without = ShowOnAPhone(PlayerWith(DailySample.Solved));

            Assert.That(beside, Is.Empty, "the words of LEVELS beside the lives");
            Assert.That(ShownElements.LabelTexts(TheOne(without.Home, StyleNames.HomeLevels)), Is.EqualTo(new[] { "LEVELS" }), "those without them");
            Assert.That(Shows(without, StyleNames.Lives), Is.False, "whether a home without lives counts them");
        }

        /// <summary>The navigator of the design's player at their home, the card open in the samples that have it.</summary>
        private static Navigator AtHome(LivesSample sample)
        {
            Navigator navigator = PlayerWith(sample);
            LivesSamples.Open(sample, navigator);

            return navigator;
        }

        /// <summary>The same with no life held and the card open, by this clock.</summary>
        private static Navigator AtHomeBy(Func<UtcInstant> now)
        {
            Navigator navigator = PlayerOver(LivesSamples.Save, DesksWith(LivesSamples.DeskOf(LivesSample.NoneHeld, now)));
            navigator.Play();

            return navigator;
        }

        private static Navigator PlayerWith(LivesSample sample) => PlayerOver(LivesSamples.Save, DesksWith(LivesSamples.DeskOf(sample)));

        private static Desks DesksWith(LivesDesk lives)
        {
            DailyDesk daily = DailySamples.DeskOf(DailySample.NotPlayed, new ResourcesLevelTexts());
            return Desks.None.With(daily).With(LeagueSamples.DeskBeside(DailySample.NotPlayed, daily)).With(ShopSamples.DeskOf(ShopSample.Page)).With(lives);
        }

        /// <summary>The moment so many minutes before the samples' next life is back; with a negative number, after it.</summary>
        private static UtcInstant MinutesBeforeTheNext(int minutes) => new(DailySamples.Noon.UnixSeconds + ((25 - minutes) * 60));

        private static VisualElement CardOver(ScreenHost host) => TheOne(host.Home, StyleNames.LivesCard);

        private static string FigureOf(ScreenHost host) => ((Label)TheOne(CardOver(host), StyleNames.LivesFigure)).text;

        /// <summary>The number beside the heart on the bar.</summary>
        private static string CountOf(ScreenHost host) => ((Label)TheOne(host.Home, StyleNames.LivesHeld)).text;

        private bool StepBack(ScreenHost host)
        {
            bool taken = host.Back();
            Settle(simulate, host);

            return taken;
        }

        /// <summary>Lets so many seconds of the screens' clocks pass, and no more, unlike a press that waits until all is still.</summary>
        private void Pass(ScreenHost host, int seconds)
        {
            for (int step = 0; step < seconds * 10; step++)
            {
                host.Advance(100f);
                simulate.FrameUpdate();
            }
        }

        private static void AssertAt(Rect before, Rect after, string what)
        {
            Assert.That(after.xMin, Is.EqualTo(before.xMin).Within(Rounding), what + "'s left side");
            Assert.That(after.yMin, Is.EqualTo(before.yMin).Within(Rounding), what + "'s head");
            Assert.That(after.xMax, Is.EqualTo(before.xMax).Within(Rounding), what + "'s right side");
            Assert.That(after.yMax, Is.EqualTo(before.yMax).Within(Rounding), what + "'s foot");
        }
    }
}
