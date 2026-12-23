using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The Daily Lot on the design's screens (Q199), driven as a player drives it, for the picked design's own player
    /// (<see cref="DailySamples"/>), in the windows the design was drawn in, each with its safe area in units. The home's
    /// ticket says how the day stands, keeps clear of a fold, and opens the day's page; a tester has none. The page's
    /// ticket lies whole over its plate in every state and window, its words whole and its print sharp. PLAY begins the
    /// first try, which has the day on the play screen's plate, no Insight and no Restart; leaving it asks in a slip, which
    /// holds the play clock; a win goes to the day's page at once, and a fail says why first. With no connection PLAY
    /// brings a slip that says so.
    /// </summary>
    [HostileCulture]
    public sealed class DailyScreensTests : UITestFixture
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>Half the band around a fold that nothing to press may touch, in units.</summary>
        private const float FoldBand = 12f;

        /// <summary>How many times larger than its glyphs were sampled print may be drawn before its corners show round.</summary>
        private const float MostStretch = 3f;

        private long _steadyMs;

        /// <summary>Where a window's fold runs.</summary>
        public enum Fold
        {
            None,
            Down,
            Across,
        }

        /// <summary>The design's windows: their size, the insets at the top and the foot, their pixels per unit and their fold.</summary>
        private static readonly object[] Windows =
        {
            new object[] { 360, 808, 51, 0, 3f, Fold.None },
            new object[] { 396, 800, 24, 52, 2.69f, Fold.None },
            new object[] { 500, 800, 0, 40, 2.4f, Fold.None },
            new object[] { 772, 800, 0, 52, 2.69f, Fold.Down },
            new object[] { 829, 800, 0, 52, 2.595f, Fold.Across },
            new object[] { 1280, 800, 0, 40, 1.5f, Fold.None },
        };

        private static readonly DailySample[] PagesDrawn =
        {
            DailySample.FirstDay, DailySample.NotPlayed, DailySample.TryOpen, DailySample.Solved, DailySample.NotSolved, DailySample.SolvedLater,
        };

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void StopTheSteadyClock() => _steadyMs = 0;

        [TestCaseSource(nameof(Windows))]
        public void The_home_s_ticket_lies_whole_over_the_levels_and_off_the_fold(int width, int height, int top, int bottom, float pixelsPerUnit, Fold fold)
        {
            pixelsPerPoint = pixelsPerUnit;
            ScreenHost host = Show(PlayerWith(DailySample.NotPlayed), width, height, top, bottom);
            HomeTicket ticket = TicketOf(host);
            Rect levels = BoundOf(host.Home, StyleNames.Levels);

            Assert.That(ShownElements.IsShown(ticket), Is.True, "whether the ticket shows");
            Assert.That(ticket.worldBound.xMin, Is.GreaterThanOrEqualTo(host.worldBound.xMin), "the ticket's left edge, against the window's");
            Assert.That(ticket.worldBound.xMax, Is.LessThanOrEqualTo(host.worldBound.xMax), "the ticket's right edge, against the window's");
            Assert.That(ticket.worldBound.yMax, Is.LessThanOrEqualTo(levels.yMin), "the ticket's foot, against the top of LEVELS");
            Assert.That(ticket.worldBound.Overlaps(BoundOf(host.Home, StyleNames.Attract)), Is.False, "whether the ticket lies on the attract lot's box");
            Assert.That(levels.yMax, Is.LessThanOrEqualTo(host.worldBound.yMax - bottom), "the levels' foot, against the window's under them");
            Assert.That(StretchedPrint(ticket, pixelsPerUnit), Is.Empty, "the ticket's print drawn too large for its glyphs");
            Assert.That(SqueezedLabels(ticket), Is.Empty, "the ticket's words with less room than they need");
            Assert.That(IsOnTheFold(ticket.worldBound, host, fold), Is.False, "whether the ticket lies on the fold's band: " + ticket.worldBound);
        }

        [TestCase(DailySample.FirstDay, "NOT PLAYED YET", true, true, 0)]
        [TestCase(DailySample.NotPlayed, "NOT PLAYED YET", true, false, 0)]
        [TestCase(DailySample.TryOpen, "TRY IS OPEN", true, false, 0)]
        [TestCase(DailySample.Solved, "SOLVED", false, false, 3)]
        [TestCase(DailySample.NotSolved, "NOT SOLVED", false, false, 0)]
        [TestCase(DailySample.SolvedLater, "SOLVED LATER", false, false, 0)]
        public void The_home_s_ticket_says_how_the_day_stands(DailySample sample, string says, bool isCovered, bool isNew, int stars)
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(sample));
            HomeTicket ticket = TicketOf(host);

            Assert.That(Texts(ticket, StyleNames.HomeTicketName), Is.EqualTo(new[] { "DAILY LOT" }), "the ticket's name");
            Assert.That(Texts(ticket, StyleNames.HomeTicketDay), Is.EqualTo(new[] { "17" }), "the ticket's day");
            Assert.That(Texts(ticket, StyleNames.HomeTicketWord), Is.EqualTo(new[] { says }), "how the day stands");
            Assert.That(Shows(ticket, StyleNames.CoveredLot), Is.EqualTo(isCovered), "whether the covered lot lies on the ticket");
            Assert.That(Texts(ticket, StyleNames.HomeTicketBadge), Is.EqualTo(isNew ? new[] { "NEW" } : System.Array.Empty<string>()), "the ticket's badge");
            Assert.That(ShownElements.WithClass(ticket, StyleNames.Won).Count, Is.EqualTo(stars), "the stars won");
        }

        [Test]
        public void A_press_on_the_home_s_ticket_opens_the_day_s_page_and_Back_leads_home()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.FirstDay));

            simulate.Click(TicketOf(host));
            Settle(simulate, host);
            bool pageShows = Shows(host, StyleNames.Daily);
            Click(simulate, host, host.Daily, StyleNames.Press4);

            Assert.That(pageShows, Is.True, "whether the day's page showed");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home shows after Back");
            Assert.That(Shows(TicketOf(host), StyleNames.HomeTicketBadge), Is.False, "whether the ticket is new once the page has been seen");
        }

        [Test]
        public void A_tester_s_home_has_no_ticket_and_its_levels_stand_where_they_stood()
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new AssertionException("K7Q2MU does not parse as a tester's code.");
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(5)));
            ScreenHost host = ShowOnAPhone(new Navigator(saves, Catalogue, TestOwner));

            Assert.That(ShownElements.IsShown(TicketOf(host)), Is.False, "whether the ticket shows");
            Assert.That(host.Home.ClassListContains(StyleNames.HomeWithTicket), Is.False, "whether the home is laid out for a ticket");
        }

        [Test]
        public void The_day_s_ticket_lies_whole_over_its_plate_in_every_window_and_state([ValueSource(nameof(PagesDrawn))] DailySample sample)
        {
            foreach (object[] window in Windows.Cast<object[]>())
            {
                pixelsPerPoint = (float)window[4];
                Navigator navigator = PlayerWith(sample);
                navigator.ShowDaily();
                ScreenHost host = Show(navigator, (int)window[0], (int)window[1], (int)window[2], (int)window[3]);
                Rect room = Inside(host.worldBound, top: (int)window[2], bottom: (int)window[3]);
                Rect paper = BoundOf(host.Daily, StyleNames.DailyPaper);
                WordPlate plate = host.Daily.Query<WordPlate>().ToList().Single(ShownElements.IsShown);
                string where = " at " + window[0] + " x " + window[1];

                Assert.That(Holds(room, paper), Is.True, "whether the ticket lies in the window" + where + ": " + paper + " in " + room);
                Assert.That(Holds(room, plate.worldBound), Is.True, "whether the plate lies in the window" + where + ": " + plate.worldBound + " in " + room);
                Assert.That(paper.yMax, Is.LessThanOrEqualTo(plate.worldBound.yMin + 0.5f), "the ticket's foot, against the plate's top" + where);
                Assert.That(SqueezedLabels(host.Daily), Is.Empty, "the page's words with less room than they need" + where);
                Assert.That(StretchedPrint(host.Daily, pixelsPerPoint), Is.Empty, "the page's print drawn too large for its glyphs" + where);
                Assert.That(IsOnTheFold(plate.worldBound, host, (Fold)window[5]), Is.False, "whether the plate lies on the fold's band" + where + ": " + plate.worldBound);
                host.RemoveFromHierarchy();
            }
        }

        /// <summary>
        /// The design's day, THU 17 DECEMBER, is not the longest there is. The wide window's stub is the one the longest run past:
        /// they are drawn smaller there, and a short one after them at its own size again.
        /// </summary>
        [TestCase(StyleNames.DailyWeekday, "WEDNESDAY", "MONDAY")]
        [TestCase(StyleNames.DailyNumber, "24", "7")]
        [TestCase(StyleNames.DailyMonth, "SEPTEMBER", "MAY")]
        public void A_date_longer_than_its_stub_is_drawn_smaller_until_it_fits(string className, string longest, string shortest)
        {
            const float StubWidth = 418f;
            var page = new VisualElement();
            page.AddToClassList(StyleNames.Screen);
            page.AddToClassList(StyleNames.Daily);
            PaperSize.SetOn(page, TicketForm.Wide);
            var stub = new VisualElement();
            stub.style.width = StubWidth;
            stub.style.alignItems = Align.FlexStart;
            var line = new FittedLabel(className);
            stub.Add(line);
            page.Add(stub);
            rootVisualElement.Add(page);

            line.Show(longest);
            Settle();
            float room = StubWidth - line.resolvedStyle.marginLeft;
            float atItsSize = WidthOfWords(line);
            float asDrawn = WidthAsDrawn(line);
            line.Show(shortest);
            Settle();

            Assert.That(atItsSize, Is.GreaterThan(room), longest + " at its own size, against the stub's room");
            Assert.That(asDrawn, Is.EqualTo(room).Within(0.5f), longest + " as drawn, against the stub's room");
            Assert.That(WidthAsDrawn(line), Is.EqualTo(WidthOfWords(line)), shortest + " as drawn, against its own size");

            void Settle()
            {
                simulate.FrameUpdate();
                simulate.FrameUpdate();
            }
        }

        [Test]
        public void PLAY_begins_the_first_try_with_the_day_on_the_plate_and_no_help()
        {
            ScreenHost host = ShowOnAPhone(OnThePageOf(DailySample.NotPlayed));

            ClickReading(simulate, host, host.Daily, "PLAY");

            Assert.That(host.Navigator.Screen, Is.InstanceOf<AppScreen.PlayingDaily>(), "the screen after PLAY");
            Assert.That(Texts(host.Play, StyleNames.PlateKicker), Is.EqualTo(new[] { "DAILY LOT" }), "the plate's kicker");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "THU 17" }), "the plate's day");
            Assert.That(InsightOf(host).resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden), "whether INSIGHT is hidden, in the place it keeps");
            Assert.That(Plates(TopBar(host), StyleNames.Press4).Count, Is.EqualTo(2), "the top bar's plates: Home and Rules, no Restart");
        }

        [Test]
        public void Home_over_a_first_try_asks_in_a_slip_that_holds_the_play_clock_and_KEEP_PLAYING_goes_on()
        {
            var clock = new FrontPlayClock(() => _steadyMs);
            Navigator navigator = PlayerWith(DailySample.TryOpen);
            ScreenHost host = ShowOnAPhone(navigator);
            StallHooks.Connect(host, clock);
            Begin(host);

            _steadyMs = 2_000;
            Click(simulate, host, TopBar(host), StyleNames.Press4);
            List<string> asked = Texts(Slip(host), StyleNames.ButtonLabel);
            List<string> quiet = Texts(Slip(host), StyleNames.SlipQuietWord);
            _steadyMs = 9_000;
            ElapsedMs underTheSlip = clock.Elapsed;
            ClickReading(simulate, host, Slip(host), "KEEP PLAYING");
            _steadyMs = 10_000;

            Assert.That(asked.Concat(quiet), Is.EqualTo(new[] { "KEEP PLAYING", "LEAVE", "GIVE UP" }), "the slip's plates");
            Assert.That(underTheSlip, Is.EqualTo(new ElapsedMs(2_000)), "the play time while the slip lay over the lot");
            Assert.That(clock.Elapsed, Is.EqualTo(new ElapsedMs(3_000)), "the play time a second after KEEP PLAYING");
            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.PlayingDaily>(), "the screen after KEEP PLAYING");
            Assert.That(Shows(host.Play, StyleNames.SlipCard), Is.False, "whether the slip still shows");
        }

        [Test]
        public void LEAVE_keeps_the_first_try_open_and_the_page_goes_on_with_it()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.TryOpen));
            Begin(host);

            Click(simulate, host, TopBar(host), StyleNames.Press4);
            ClickReading(simulate, host, Slip(host), "LEAVE");

            Assert.That(Shows(host, StyleNames.Daily), Is.True, "whether the day's page shows");
            Assert.That(PlateReading(host.Daily, "CONTINUE"), Is.Not.Null, "the page's plate");
        }

        [Test]
        public void GIVE_UP_ends_the_first_try_unsolved()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.TryOpen));
            Begin(host);

            Click(simulate, host, TopBar(host), StyleNames.Press4);
            Click(simulate, host, Slip(host), StyleNames.SlipQuiet);

            Assert.That(PictureOf(host).Face, Is.InstanceOf<DailyFacePicture.NotSolved>(), "the day's face after GIVE UP");
        }

        [Test]
        public void A_first_try_won_goes_to_the_day_s_page_with_its_stamp()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.TryOpen));
            LotLevel lot = Begin(host).Entry.Level;

            SlideAll(simulate, host, ParPathOf(lot));

            Assert.That(PictureOf(host).Face, Is.InstanceOf<DailyFacePicture.Solved>(), "the day's face after the win");
            Assert.That(Shows(host, StyleNames.WinCard), Is.False, "whether the levels' win card shows");
        }

        [Test]
        public void A_first_try_lost_says_why_before_the_day_s_page()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.TryOpen));
            int[] losing = LosingTaps.For(Begin(host).Entry);
            SlideAll(simulate, host, losing.Take(losing.Length - 1).ToArray());

            host.Play.Scene.ScriptSlide(new PieceId((byte)losing[losing.Length - 1]));
            var said = new HashSet<string>();
            for (int step = 0; step < 200 && host.Navigator.Screen is AppScreen.PlayingDaily; step++)
            {
                host.Advance(100f);
                simulate.FrameUpdate();
                said.Add(Toast(host));
            }

            Settle(simulate, host);

            Assert.That(said.Any(text => text.Length > 0), Is.True, "whether a toast said why the try ended");
            Assert.That(Shows(host, StyleNames.FailCard), Is.False, "whether the levels' fail card shows");
            Assert.That(PictureOf(host).Face, Is.InstanceOf<DailyFacePicture.NotSolved>(), "the day's face after the fail");
        }

        [TestCaseSource(nameof(Windows))]
        public void Without_a_connection_PLAY_brings_a_slip_whole_and_off_the_fold_and_BACK_puts_it_away(int width, int height, int top, int bottom, float pixelsPerUnit, Fold fold)
        {
            pixelsPerPoint = pixelsPerUnit;
            ScreenHost host = Show(OnThePageOf(DailySample.Offline), width, height, top, bottom);

            ClickReading(simulate, host, host.Daily, "PLAY");
            VisualElement slip = host.Daily.Q(className: StyleNames.Slip) ?? throw new AssertionException("The page has no slip.");
            List<WordPlate> plates = slip.Query<WordPlate>().ToList().Where(ShownElements.IsShown).ToList();
            List<string> words = plates.Select(plate => plate.Word).ToList();
            List<string> squeezed = SqueezedLabels(slip);
            bool isWhole = Holds(host.worldBound, BoundOf(slip, StyleNames.SlipSheet)) && plates.All(plate => Holds(host.worldBound, plate.worldBound));
            bool isOnTheFold = plates.Any(plate => IsOnTheFold(plate.worldBound, host, fold));
            ClickReading(simulate, host, slip, "BACK");

            Assert.That(words, Is.EquivalentTo(new[] { "TRY AGAIN", "BACK" }), "the slip's plates");
            Assert.That(squeezed, Is.Empty, "the slip's words with less room than they need");
            Assert.That(isWhole, Is.True, "whether the slip and its plates lie in the window");
            Assert.That(isOnTheFold, Is.False, "whether a plate of the slip lies on the fold's band");
            Assert.That(Shows(host.Daily, StyleNames.SlipCard), Is.False, "whether the slip still shows after BACK");
        }

        /// <summary>Begins the day's first try from the page.</summary>
        private GameSession Begin(ScreenHost host)
        {
            host.Navigator.ShowDaily();
            host.Navigator.PlayDaily();
            host.Repaint();
            Settle(simulate, host);
            return host.Navigator.Screen.SessionInPlay.TryGet(out GameSession? session) ? session : throw new AssertionException("No try is in play.");
        }

        private static int[] ParPathOf(LotLevel lot) =>
            LotSolver.PeakPar(lot, lot.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path.Select(exit => (int)exit.Piece.Value).ToArray()
                : throw new AssertionException("The engine finds no winning order.");

        private static DailyPicture PictureOf(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Daily page ? DailyPicture.Of(page) : throw new AssertionException("The day's page does not show.");

        private static HomeTicket TicketOf(ScreenHost host) => host.Home.Q<HomeTicket>() ?? throw new AssertionException("The home has no ticket.");

        private static VisualElement TopBar(ScreenHost host) => host.Play.Q(className: StyleNames.TopBar) ?? throw new AssertionException("The play screen has no top bar.");

        /// <summary>INSIGHT, by its count: the one booster that has one.</summary>
        private static VisualElement InsightOf(ScreenHost host) => host.Play.Q(className: StyleNames.BoosterCount) ?? throw new AssertionException("The play screen has no INSIGHT.");

        private static VisualElement Slip(ScreenHost host) => host.Play.Q(className: StyleNames.Slip) ?? throw new AssertionException("The play screen has no slip.");

        private static Rect BoundOf(VisualElement within, string className) =>
            (within.Q(className: className) ?? throw new AssertionException("Nothing shows " + className + ".")).worldBound;

        /// <summary>The print shown larger than <see cref="MostStretch"/> times the size its font asset samples its glyphs at.</summary>
        private static List<string> StretchedPrint(VisualElement within, float pixelsPerUnit) => within.Query<Label>().ToList()
            .Where(label => ShownElements.IsShown(label) && label.text.Length > 0)
            .Where(label => label.resolvedStyle.fontSize * pixelsPerUnit > FontAssetOf(label).faceInfo.pointSize * MostStretch)
            .Select(label => label.text)
            .ToList();

        /// <summary>The label's font asset. A sheet imported while the asset it names was missing gives the label none.</summary>
        private static FontAsset FontAssetOf(Label label)
        {
            FontAsset asset = label.resolvedStyle.unityFontDefinition.fontAsset;
            return asset != null ? asset : throw new AssertionException("No font asset draws: " + label.text);
        }

        private static Rect Inside(Rect window, int top, int bottom) => new(window.x, window.y + top, window.width, window.height - top - bottom);

        /// <summary>Whether the outer rectangle holds the inner one, to half a unit.</summary>
        private static bool Holds(Rect outer, Rect inner) =>
            inner.xMin >= outer.xMin - 0.5f && inner.xMax <= outer.xMax + 0.5f && inner.yMin >= outer.yMin - 0.5f && inner.yMax <= outer.yMax + 0.5f;

        private static bool IsOnTheFold(Rect bound, ScreenHost host, Fold fold)
        {
            Vector2 middle = host.worldBound.center;
            return fold switch
            {
                Fold.None => false,
                Fold.Down => bound.xMax > middle.x - FoldBand && bound.xMin < middle.x + FoldBand,
                Fold.Across => bound.yMax > middle.y - FoldBand && bound.yMin < middle.y + FoldBand,
                _ => throw new AssertionException("No such fold: " + fold),
            };
        }

        private static CatalogueResult Catalogue(TestForm form) => LevelCatalogue.Load(new ResourcesLevelTexts(), form);

        private static Navigator OnThePageOf(DailySample sample)
        {
            Navigator navigator = PlayerWith(sample);
            navigator.ShowDaily();
            return navigator;
        }

        private static Navigator PlayerWith(DailySample sample) => new(
            new MemorySaves(DailySamples.Save),
            Catalogue,
            TestOwner,
            StoppedClock.Instance,
            NoAttemptLog.Instance,
            NoOfferBook.Instance,
            AnalystOnTheSpot.Instance,
            Option.Some(DailySamples.DeskOf(sample, new ResourcesLevelTexts())),
            Option.None<LeagueDesk>());

        private ScreenHost ShowOnAPhone(Navigator navigator) => Show(navigator, 360, 808, 51, 0);

        private ScreenHost Show(Navigator navigator, int width, int height, int top, int bottom)
        {
            panelSize = new Vector2(width, height);
            var host = new ScreenHost(navigator, BuildKind.Release);
            rootVisualElement.Add(host);
            host.Pad(SafeInsets.ToPanel(
                new PixelSize(new HorizontalPixels(width), new VerticalPixels(height)),
                new PixelRect(new HorizontalPixels(0), new VerticalPixels(bottom), new PixelSize(new HorizontalPixels(width), new VerticalPixels(height - top - bottom))),
                new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(height))));
            Settle(simulate, host);
            return host;
        }
    }
}
