using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;
using PlayDataConsent = CoveredLot.Core.Data.PlayDataConsent;
using UtcInstant = SharedClient.UtcInstant;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The home's strip of level cells under a finger (Q181), a tester's with Level 5 next. On the cover screen it slides
    /// sideways and rests on whole cells, further on after a flick; it gives past Level 1 and springs back once let go; a
    /// touch while it settles holds it, and plays nothing; a slide that starts on the next level's cell plays nothing, and a
    /// tap on that cell still plays it, as one on a passed level's cell plays that level (Q212), while a tap on a locked
    /// level's plays nothing. On the inner screen it slides up and down by rows, and a sideways slide leaves it where it is.
    /// The levels past the next one show a lock in their stars' place. On the owner's home, with Levels 1 to 4 won, a slide
    /// that starts on a passed level's cell plays nothing, and a tap on one plays that level.
    /// </summary>
    [HostileCulture]
    public sealed class HomeStripTests : UITestFixture
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [Test]
        public void On_the_cover_screen_a_slide_shows_later_levels_and_rests_on_whole_cells_with_the_levels_not_reached_locked()
        {
            ScreenHost host = ShowCoverScreen();
            float pitch = Pitch(host);
            Vector2 centre = Window(host).worldBound.center;
            List<string> opened = CellNumbers(host);
            List<bool> lockedWhenOpened = Locked(host);

            SlideSlowly(host, centre, centre + new Vector2(-2.3f * pitch, 0f));

            Assert.That(opened, Is.EqualTo(new[] { "2", "3", "4", "5" }), "the cells the strip opens with");
            Assert.That(lockedWhenOpened, Is.EqualTo(new[] { false, false, false, false }), "which cells show a lock when it opens");
            Assert.That(CellNumbers(host), Is.EqualTo(new[] { "4", "5", "6", "7" }), "the cells after a slide of 2.3 cells to the left");
            Assert.That(Locked(host), Is.EqualTo(new[] { false, false, true, true }), "which cells show a lock after the slide");
            Assert.That(Cells(host)[0].worldBound.xMin, Is.EqualTo(Window(host).worldBound.xMin).Within(0.5f), "the first cell's left edge, against the window's");
        }

        [Test]
        public void A_flick_carries_the_strip_further_on_than_a_slow_slide_of_the_same_length()
        {
            ScreenHost host = ShowCoverScreen();
            Vector2 centre = Window(host).worldBound.center;

            SlideSlowly(host, centre, centre + new Vector2(-90f, 0f));
            List<string> slid = CellNumbers(host);
            simulate.MouseDown(centre);
            for (int step = 1; step <= 3; step++)
            {
                host.Advance(16f);
                simulate.MouseMove(centre + new Vector2(-30f * step, 0f));
            }

            simulate.MouseUp(centre + new Vector2(-90f, 0f));
            Settle(simulate, host);

            Assert.That(slid, Is.EqualTo(new[] { "3", "4", "5", "6" }), "the cells after a slow slide of 90 units: one cell on");
            Assert.That(int.Parse(CellNumbers(host)[0], CultureInfo.InvariantCulture), Is.GreaterThanOrEqualTo(6), "the first cell after a flick of the same 90 units: three cells on at least");
            Assert.That(Cells(host)[0].worldBound.xMin, Is.EqualTo(Window(host).worldBound.xMin).Within(0.5f), "the first cell's left edge after the flick");
        }

        [Test]
        public void Past_Level_1_the_strip_gives_less_than_the_finger_and_once_let_go_springs_back()
        {
            ScreenHost host = ShowCoverScreen();
            float pitch = Pitch(host);
            Rect window = Window(host).worldBound;
            simulate.MouseDown(window.center);
            for (int step = 1; step <= 10; step++)
            {
                host.Advance(16f);
                simulate.MouseMove(window.center + new Vector2(3f * pitch * step / 10f, 0f));
            }

            simulate.FrameUpdate();
            string heldFirst = CellNumbers(host)[0];
            float heldGap = Cells(host)[0].worldBound.xMin - window.xMin;
            host.Advance(200f);
            simulate.MouseUp(window.center + new Vector2(3f * pitch, 0f));
            Settle(simulate, host);

            Assert.That(heldFirst, Is.EqualTo("1"), "the first cell while the finger pulls the strip two cells past Level 1");
            Assert.That(heldGap, Is.InRange(0.3f * pitch, 1.5f * pitch), "how far the band lets Level 1's cell from the window's left edge");
            Assert.That(CellNumbers(host), Is.EqualTo(new[] { "1", "2", "3", "4" }), "the cells once let go");
            Assert.That(Cells(host)[0].worldBound.xMin, Is.EqualTo(window.xMin).Within(0.5f), "Level 1's left edge once let go");
        }

        [Test]
        public void A_touch_while_the_strip_settles_holds_it_plays_nothing_and_once_let_go_the_strip_rests_on_whole_cells()
        {
            ScreenHost host = ShowCoverScreen();
            Rect window = Window(host).worldBound;
            simulate.MouseDown(window.center);
            for (int step = 1; step <= 3; step++)
            {
                host.Advance(16f);
                simulate.MouseMove(window.center + new Vector2(-30f * step, 0f));
            }

            simulate.MouseUp(window.center + new Vector2(-90f, 0f));
            host.Advance(32f);
            simulate.FrameUpdate();
            (string Number, float Left) settling = FirstCell(host);
            host.Advance(16f);
            simulate.FrameUpdate();
            (string Number, float Left) caught = FirstCell(host);
            simulate.MouseDown(window.center);
            host.Advance(200f);
            simulate.FrameUpdate();
            (string Number, float Left) held = FirstCell(host);
            simulate.MouseUp(window.center);
            Settle(simulate, host);

            Assert.That(caught, Is.Not.EqualTo(settling), "the premise: the strip still moved in the frame before the touch");
            Assert.That(held, Is.EqualTo(caught), "the first cell's level and left edge 200 ms after the touch caught the strip");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home still shows after the touch");
            Assert.That(Cells(host)[0].worldBound.xMin, Is.EqualTo(window.xMin).Within(0.5f), "the first cell's left edge once let go");
        }

        [Test]
        public void A_slide_that_starts_on_the_next_level_s_cell_plays_nothing_and_a_tap_on_that_cell_then_plays_it()
        {
            ScreenHost host = ShowCoverScreen();
            float pitch = Pitch(host);
            Vector2 next = NextCell(host).worldBound.center;

            SlideSlowly(host, next, next + new Vector2(-2f * pitch, 0f));
            List<string> slid = CellNumbers(host);
            bool homeAfterSlide = Shows(host, StyleNames.Home);
            simulate.Click(NextCell(host));
            Settle(simulate, host);

            Assert.That(homeAfterSlide, Is.True, "whether the home still shows after the slide");
            Assert.That(slid, Is.EqualTo(new[] { "4", "5", "6", "7" }), "the cells after the slide");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "5" }), "the plate's number after a tap on the next level's cell");
        }

        [Test]
        public void On_a_tester_s_home_a_tap_on_a_locked_level_s_cell_plays_nothing_and_one_on_a_passed_level_s_plays_that_level()
        {
            ScreenHost host = ShowCoverScreen();
            Vector2 centre = Window(host).worldBound.center;
            SlideSlowly(host, centre, centre + new Vector2(-2f * Pitch(host), 0f));

            simulate.Click(CellShowing(host, "6"));
            Settle(simulate, host);
            bool homeAfterTheLocked = Shows(host, StyleNames.Home);
            List<string> cells = CellNumbers(host);
            simulate.Click(CellShowing(host, "4"));
            Settle(simulate, host);

            Assert.That(homeAfterTheLocked, Is.True, "whether the home still shows after a tap on Level 6's cell");
            Assert.That(cells, Is.EqualTo(new[] { "4", "5", "6", "7" }), "the cells after the slide and that tap");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "4" }), "the plate's number after a tap on Level 4's cell");
        }

        [Test]
        public void On_the_owner_s_home_a_slide_that_starts_on_a_passed_level_s_cell_plays_nothing_and_a_tap_on_one_plays_that_level()
        {
            pixelsPerPoint = 3f;
            ScreenHost host = ShowHome(OwnerWithFourWon(), 360, 808, 51, 0);
            float pitch = Pitch(host);
            List<string> opened = CellNumbers(host);
            Vector2 three = CellShowing(host, "3").worldBound.center;

            SlideSlowly(host, three, three + new Vector2(pitch, 0f));
            List<string> slid = CellNumbers(host);
            bool homeAfterSlide = Shows(host, StyleNames.Home);
            simulate.Click(CellShowing(host, "2"));
            Settle(simulate, host);

            Assert.That(opened, Is.EqualTo(new[] { "2", "3", "4", "5" }), "the cells the owner's strip opens with");
            Assert.That(homeAfterSlide, Is.True, "whether the home still shows after a slide that started on Level 3's cell");
            Assert.That(slid, Is.EqualTo(new[] { "1", "2", "3", "4" }), "the cells after a slide of a cell to the right");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "2" }), "the plate's number after a tap on Level 2's cell");
        }

        [Test]
        public void On_the_inner_screen_the_strip_slides_up_and_down_by_rows_and_a_sideways_slide_leaves_it()
        {
            pixelsPerPoint = 2.69f;
            ScreenHost host = ShowHome(TesterAt(5), 772, 800, 0, 52);
            Vector2 centre = Window(host).worldBound.center;
            float row = Cells(host)[LevelStrip.RowLength].worldBound.yMin - Cells(host)[0].worldBound.yMin;

            SlideSlowly(host, centre, centre + new Vector2(-100f, 0f));
            List<string> sideways = CellNumbers(host);
            SlideSlowly(host, centre, centre + new Vector2(0f, -1.4f * row));

            Assert.That(sideways, Is.EqualTo(Levels(1, 12)), "the cells after a sideways slide");
            Assert.That(CellNumbers(host), Is.EqualTo(Levels(5, 12)), "the cells after a slide of 1.4 rows up");
            Assert.That(Locked(host), Is.EqualTo(Enumerable.Range(5, 12).Select(level => level > 5)), "which cells show a lock");
            Assert.That(Cells(host)[0].worldBound.yMin, Is.EqualTo(Window(host).worldBound.yMin).Within(0.5f), "the first row's top, against the window's");
        }

        /// <summary>The cover screen's home of a tester with Level 5 next.</summary>
        private ScreenHost ShowCoverScreen()
        {
            pixelsPerPoint = 3f;
            return ShowHome(TesterAt(5), 360, 808, 51, 0);
        }

        /// <summary>A tester's save (code K7Q2MU, form B) with this level next and no level won.</summary>
        private static TestSave TesterAt(int next)
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new AssertionException("K7Q2MU does not parse as a tester's code.");
            return TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(next));
        }

        /// <summary>The owner's save of form A with Levels 1 to 4 won, so that Level 5 is the first not won.</summary>
        private static TestSave OwnerWithFourWon() =>
            TestSave.Start(new TestPlayer.Owner(TestForm.A))
                .WithLevelWon(new LevelNumber(1), StarRating.Three)
                .WithLevelWon(new LevelNumber(2), StarRating.One)
                .WithLevelWon(new LevelNumber(3), StarRating.Two)
                .WithLevelWon(new LevelNumber(4), StarRating.Three);

        /// <summary>The home of this save in a window this large with these insets.</summary>
        private ScreenHost ShowHome(TestSave save, int width, int height, int top, int bottom)
        {
            panelSize = new Vector2(width, height);
            var saves = new MemorySaves(save);
            var navigator = new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, BuildKind.Release, Option.Some<IPlayDataChoice>(new AnsweredChoice()));
            rootVisualElement.Add(host);
            host.Pad(SafeInsets.ToPanel(
                new PixelSize(new HorizontalPixels(width), new VerticalPixels(height)),
                new PixelRect(new HorizontalPixels(0), new VerticalPixels(bottom), new PixelSize(new HorizontalPixels(width), new VerticalPixels(height - top - bottom))),
                new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(height))));
            Settle(simulate, host);
            return host;
        }

        /// <summary>
        /// Slides a finger from one point to another, a frame a step, holds it still until its speed has gone, lets go, and
        /// lets the strip settle.
        /// </summary>
        private void SlideSlowly(ScreenHost host, Vector2 from, Vector2 to)
        {
            simulate.MouseDown(from);
            for (int step = 1; step <= 10; step++)
            {
                host.Advance(16f);
                simulate.MouseMove(Vector2.Lerp(from, to, step / 10f));
            }

            host.Advance(200f);
            simulate.MouseUp(to);
            Settle(simulate, host);
        }

        private static VisualElement Window(ScreenHost host) =>
            host.Home.Q(className: StyleNames.LevelWindow) ?? throw new AssertionException("The home has no strip.");

        /// <summary>The strip's shown cells, in the order of its slots.</summary>
        private static List<PlateButton> Cells(ScreenHost host) => Plates(host.Home, StyleNames.LevelCell);

        private static PlateButton NextCell(ScreenHost host) => Cells(host).Single(cell => cell.ClassListContains(StyleNames.ToneOn));

        /// <summary>The shown cell of the level with this number.</summary>
        private static PlateButton CellShowing(ScreenHost host, string number) =>
            Cells(host).Single(cell => Texts(cell, StyleNames.CellNumber).SequenceEqual(new[] { number }));

        private static List<string> CellNumbers(ScreenHost host) => Texts(host.Home, StyleNames.CellNumber);

        /// <summary>Whether each shown cell shows a lock.</summary>
        private static List<bool> Locked(ScreenHost host) =>
            Cells(host).Select(cell => ShownElements.WithClass(cell, StyleNames.CellLock).Count == 1).ToList();

        /// <summary>How far apart two cells side by side stand on the cover screen's strip.</summary>
        private static float Pitch(ScreenHost host) => Cells(host)[1].worldBound.xMin - Cells(host)[0].worldBound.xMin;

        private static (string Number, float Left) FirstCell(ScreenHost host) =>
            (Texts(Cells(host)[0], StyleNames.CellNumber)[0], Cells(host)[0].worldBound.xMin);

        /// <summary>The numbers of this many levels from the first, as the cells show them.</summary>
        private static string[] Levels(int first, int count) =>
            Enumerable.Range(first, count).Select(level => level.ToString(CultureInfo.InvariantCulture)).ToArray();

        /// <summary>A player's kept answer to the play data's consent, playing without sending, so that no consent screen covers the home.</summary>
        private sealed class AnsweredChoice : IPlayDataChoice
        {
            public Option<PlayDataConsent> Consent { get; } =
                Option.Some<PlayDataConsent>(new PlayDataConsent.NotSending(PlayDataConsent.CurrentNotice, new UtcInstant(1_796_000_000)));

            public void SendMyPlayData() => throw new AssertionException("The home asks for no answer.");

            public void PlayWithoutSending() => throw new AssertionException("The home asks for no answer.");

            public void StopAndDelete() => throw new AssertionException("The home asks for no answer.");
        }
    }
}
