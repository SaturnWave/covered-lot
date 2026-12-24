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
    /// The screens' forms (Q174) on the windows of Q173's designs (docs/design-q173/tools/jobs.mjs), each with its safe
    /// area in units: design A's column on the cover screen, the split and a tablet upright; design B's square on the
    /// inner screen upright and sideways; B's wide on a tablet sideways. Levels 76 (covered) and 83 (no covers) open
    /// with the cells the designs measured. The home is design C's on square and wide windows (Q180): its menu keeps
    /// the inner screen's fold clear of its plates, upright and sideways, its strip holds 12 levels there and 16 on a
    /// wide window, its CAMPAIGN ticket counts the next level and the stars won, and a change of window lays it out
    /// and paints it again; the owner's home bar holds LEVELS, SETTINGS and Rules whole on every window (Q179). Each window is
    /// laid out at the pixels per unit of a device that shows it, as the game's panel is (design-v2 Unity plan, section
    /// 3): the Pixel's cover screen 3 (1080 / 360), its inner screen 2152 / 800 upright and 2076 / 800 sideways, a 1200
    /// x 1920 tablet 2.4 upright and 1.5 sideways. The panel snaps each row to its pixels, so at one pixel a unit a row
    /// of clues can come out a unit taller than the designs draw it, and the lot's room loses that unit once per row.
    /// </summary>
    [HostileCulture]
    public sealed class ScreenFormsTests : UITestFixture
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>The levels of form B, the tester K7Q2MU's.</summary>
        private const int FormBLevels = 91;

        /// <summary>Where a window's fold runs: none on the cover screen, a tablet or the split; down the inner screen upright, across it sideways.</summary>
        public enum Fold
        {
            None,
            Down,
            Across,
        }

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        /// <summary>The designs' cells: docs/design-q173/A/notes.md for the column, B/notes.md for the square and the wide.</summary>
        [TestCase(360, 808, 51, 0, 3f, ScreenLayout.Column, 36, 41)]
        [TestCase(396, 800, 24, 52, 2.69f, ScreenLayout.Column, 31, 46)]
        [TestCase(500, 800, 0, 40, 2.4f, ScreenLayout.Column, 37, 54)]
        [TestCase(772, 800, 0, 52, 2.69f, ScreenLayout.Square, 62, 62)]
        [TestCase(829, 800, 0, 52, 2.595f, ScreenLayout.Square, 62, 62)]
        [TestCase(1280, 800, 0, 40, 1.5f, ScreenLayout.Wide, 86, 86)]
        public void Levels_76_and_83_open_with_the_cells_the_designs_measured(int width, int height, int top, int bottom, float pixelsPerUnit, ScreenLayout layout, int cell76, int cell83)
        {
            pixelsPerPoint = pixelsPerUnit;
            panelSize = new Vector2(width, height);
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(76);
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);
            host.Pad(Insets(width, height, top, bottom));
            Settle(simulate, host);
            int at76 = CellOf(host);
            string rows76 = Rows(host);

            navigator.Open(83);
            host.Repaint();
            Settle(simulate, host);

            Assert.That(host.ClassListContains(StyleNames.Of(layout)), Is.True, "whether the screens show the layout " + layout);
            Assert.That(new[] { at76, CellOf(host) }, Is.EqualTo(new[] { cell76, cell83 }), "the cells of Levels 76 and 83; the play screen's rows at 76: " + rows76);
        }

        /// <summary>
        /// The home's attract lot takes the cells the designs measured: A's on the cover screen, the split and a tablet
        /// upright; C's 90 on the inner screen upright (docs/design-q173/C/notes.md), and 101 sideways, where the window is
        /// wider. On a tablet sideways the bays lie under the lot (Q180), where C stands them beside it, so the lot takes
        /// 124 of C's 141.
        /// </summary>
        [TestCase(360, 808, 51, 0, 3f, 59)]
        [TestCase(396, 800, 24, 52, 2.69f, 56)]
        [TestCase(500, 800, 0, 40, 2.4f, 63)]
        [TestCase(772, 800, 0, 52, 2.69f, 90)]
        [TestCase(829, 800, 0, 52, 2.595f, 101)]
        [TestCase(1280, 800, 0, 40, 1.5f, 124)]
        public void The_home_s_attract_lot_takes_the_cells_the_designs_measured(int width, int height, int top, int bottom, float pixelsPerUnit, int cell)
        {
            pixelsPerPoint = pixelsPerUnit;
            ScreenHost host = ShowTesterHome(width, height, top, bottom);

            Assert.That(host.Home.Scene.Geometry.TryGet(out LotGeometry? lot) ? lot.Cell : 0, Is.EqualTo(cell), "the attract lot's cell");
        }

        /// <summary>
        /// Upright on the inner screen the fold runs down the window's middle, in a band 24 units wide: design C's menu,
        /// with its title, ends short of the band, and no plate shows on it; the attract lot crosses the fold, as C's
        /// does (docs/design-q173/C/notes.md).
        /// </summary>
        [Test]
        public void Upright_on_the_inner_screen_the_home_s_menu_ends_short_of_the_fold()
        {
            pixelsPerPoint = 2.69f;
            ScreenHost host = ShowTesterHome(772, 800, 0, 52);
            float middle = host.worldBound.center.x;
            Rect menu = BoundOf(host.Home, StyleNames.HomeMenu);

            Assert.That(host.ClassListContains(StyleNames.LayoutSquare), Is.True, "whether the screens show the square layout");
            Assert.That(menu.xMax, Is.LessThanOrEqualTo(middle - 12f + 0.5f), "the menu's right edge, against the fold band's near edge");
            Assert.That(BoundOf(host.Home, StyleNames.TitleRow).xMax, Is.LessThanOrEqualTo(menu.xMax + 0.5f), "the title's right edge, against the menu's");
            Assert.That(PlatesOn(host, plate => plate.xMax > middle - 12f && plate.xMin < middle + 12f), Is.Empty, "the shown plates on the fold's band");
        }

        /// <summary>
        /// Sideways on the inner screen, and letterboxed square on it, the fold runs across the window's middle: design C's
        /// title, CAMPAIGN ticket and PLAY end over its band, the level cells start under it, and no plate shows on it
        /// (Q180).
        /// </summary>
        [TestCase(829, 800, 0, 52)]
        [TestCase(800, 800, 0, 52)]
        public void Sideways_on_the_inner_screen_the_home_s_PLAY_and_level_cells_stand_either_side_of_the_fold(int width, int height, int top, int bottom)
        {
            pixelsPerPoint = 2.595f;
            ScreenHost host = ShowTesterHome(width, height, top, bottom);
            float middle = host.worldBound.center.y;

            Assert.That(host.ClassListContains(StyleNames.LayoutSquare), Is.True, "whether the screens show the square layout");
            Assert.That(BoundOf(host.Home, StyleNames.PlayButton).yMax, Is.LessThanOrEqualTo(middle - 12f + 0.5f), "PLAY's foot, against the fold band's top");
            Assert.That(Plates(host.Home, StyleNames.LevelCell)[0].worldBound.yMin, Is.GreaterThanOrEqualTo(middle + 12f - 0.5f), "the first level cell's top, against the fold band's foot");
            Assert.That(PlatesOn(host, plate => plate.yMax > middle - 12f && plate.yMin < middle + 12f), Is.Empty, "the shown plates on the fold's band");
        }

        /// <summary>
        /// Design C's strip (Q180) holds three rows of four levels on the inner screen and four rows on a tablet sideways:
        /// with Level 5 next, Levels 1 to 12 or 1 to 16, the fifth cell the cream one.
        /// </summary>
        [TestCase(772, 800, 0, 52, 2.69f, 12)]
        [TestCase(1280, 800, 0, 40, 1.5f, 16)]
        public void Design_C_s_strip_shows_as_many_levels_as_the_window_holds(int width, int height, int top, int bottom, float pixelsPerUnit, int cells)
        {
            pixelsPerPoint = pixelsPerUnit;
            ScreenHost host = ShowTesterHome(width, height, top, bottom);

            Assert.That(Texts(host.Home, StyleNames.CellNumber), Is.EqualTo(Numbers(1, cells)), "the strip's level cells");
            Assert.That(Plates(host.Home, StyleNames.LevelCell).Select(cell => cell.ClassListContains(StyleNames.ToneOn)), Is.EqualTo(Enumerable.Range(1, cells).Select(level => level == 5)), "which cell is the next level's");
        }

        /// <summary>
        /// Design C's CAMPAIGN ticket (Q180) reads CAMPAIGN and its serial, the next level under NEXT LEVEL and the stars of
        /// every level won under STARS, over the menu's PLAY, which reads PLAY alone: the next level's line is the column's.
        /// </summary>
        [Test]
        public void The_CAMPAIGN_ticket_counts_the_next_level_and_the_stars_won_over_PLAY()
        {
            pixelsPerPoint = 2.69f;
            TestSave save = TesterAt(5);
            LevelStars stars = LevelStars.None
                .Won(new LevelNumber(1), StarRating.Three)
                .Won(new LevelNumber(2), StarRating.Two)
                .Won(new LevelNumber(3), StarRating.One)
                .Won(new LevelNumber(4), StarRating.Three);
            ScreenHost host = ShowHome(new TestSave(save.Player, save.Pack, save.Next, save.Gold, save.FirstGame, save.FreeSpares, stars), 772, 800, 0, 52);

            Assert.That(Texts(host.Home, StyleNames.TicketHead), Is.EqualTo(new[] { Copy.CampaignHeading }), "the ticket's head");
            Assert.That(Texts(host.Home, StyleNames.TicketNumber), Is.EqualTo(new[] { Copy.TicketNumber }), "the ticket's serial");
            Assert.That(Texts(host.Home, StyleNames.TicketKicker), Is.EqualTo(new[] { Copy.NextLevelKicker, Copy.StarsKicker }), "the ticket's small words");
            Assert.That(Texts(host.Home, StyleNames.TicketValue), Is.EqualTo(new[] { "5" }), "the next level's number");
            Assert.That(Texts(host.Home, StyleNames.TicketTotal), Is.EqualTo(new[] { "9" }), "the stars won: 3, 2, 1 and 3");
            Assert.That(Texts(host.Home, StyleNames.ButtonLabel).Where(label => label == Copy.Caps(Copy.Play)).Count(), Is.EqualTo(1), "the PLAY words shown");
            Assert.That(Shows(host.Home, StyleNames.PlayLine), Is.False, "whether the column's line under PLAY shows");
        }

        /// <summary>On a tablet sideways the bar tops design C's menu, over the title (Q180); on the inner screen it runs across, over the menu and the attract lot.</summary>
        [TestCase(1280, 800, 0, 40, 1.5f, StyleNames.HomeMenu)]
        [TestCase(772, 800, 0, 52, 2.69f, StyleNames.HomeContent)]
        public void The_home_s_bar_stands_where_design_C_puts_it(int width, int height, int top, int bottom, float pixelsPerUnit, string holder)
        {
            pixelsPerPoint = pixelsPerUnit;
            ScreenHost host = ShowTesterHome(width, height, top, bottom);
            VisualElement bar = host.Home.Q(className: StyleNames.HomeBar) ?? throw new AssertionException("The home screen has no bar.");

            Assert.That(bar.parent.ClassListContains(holder), Is.True, "whether the bar stands in " + holder + "; it stands in " + string.Join(" ", bar.parent.GetClasses()));
            Assert.That(bar.worldBound.yMax, Is.LessThanOrEqualTo(BoundOf(host.Home, StyleNames.TitleRow).yMin + 0.5f), "the bar's foot, against the title's top");
        }

        /// <summary>
        /// A change of window lays the home out again and paints its strip again (Q180): the cover screen's four cells, then
        /// the inner screen's twelve, then the four again, the next level's cell cream in each, and one PLAY throughout.
        /// </summary>
        [Test]
        public void Opening_and_closing_the_phone_paints_the_home_s_strip_again()
        {
            pixelsPerPoint = 3f;
            ScreenHost host = ShowTesterHome(360, 808, 51, 0);
            List<string> closed = Texts(host.Home, StyleNames.CellNumber);

            panelSize = new Vector2(772, 800);
            Settle(simulate, host);
            List<string> open = Texts(host.Home, StyleNames.CellNumber);
            int openPlays = Plates(host.Home, StyleNames.PlayButton).Count;
            int openCream = Plates(host.Home, StyleNames.LevelCell).Count(cell => cell.ClassListContains(StyleNames.ToneOn));

            panelSize = new Vector2(360, 808);
            Settle(simulate, host);

            Assert.That(closed, Is.EqualTo(Numbers(2, 4)), "the cells on the cover screen");
            Assert.That(open, Is.EqualTo(Numbers(1, 12)), "the cells on the inner screen");
            Assert.That(new[] { openPlays, openCream }, Is.EqualTo(new[] { 1, 1 }), "the PLAY plates and the cream cells shown on the inner screen");
            Assert.That(Texts(host.Home, StyleNames.CellNumber), Is.EqualTo(Numbers(2, 4)), "the cells on the cover screen again");
            Assert.That(Texts(host.Home, StyleNames.PlayLine), Is.EqualTo(new[] { "LEVEL 5" }), "the line under PLAY on the cover screen again");
        }

        /// <summary>
        /// Once every level is played, design C's menu shows the note that the test is over in the CAMPAIGN ticket's and
        /// PLAY's place (Q180), and its strip its last three rows, Levels 81 to 91, none of them cream and none locked
        /// (Q181).
        /// </summary>
        [Test]
        public void After_the_last_level_design_C_s_menu_shows_the_note_in_the_ticket_s_place()
        {
            pixelsPerPoint = 2.69f;
            ScreenHost host = ShowHome(TesterAt(FormBLevels + 1), 772, 800, 0, 52);

            Assert.That(Texts(host.Home, StyleNames.DoneNote), Is.EqualTo(new[] { Copy.TestDone }), "the note that the test is over");
            Assert.That(Shows(host.Home, StyleNames.Ticket), Is.False, "whether the CAMPAIGN ticket shows");
            Assert.That(Plates(host.Home, StyleNames.PlayButton), Is.Empty, "the PLAY plates shown");
            Assert.That(Texts(host.Home, StyleNames.LevelsHead), Is.EqualTo(new[] { Copy.LevelsHeading, Copy.AllPlayedLine(FormBLevels) }), "the levels head");
            Assert.That(Texts(host.Home, StyleNames.CellNumber), Is.EqualTo(Numbers(FormBLevels - 10, 11)), "the strip's level cells: the last three rows");
            Assert.That(Plates(host.Home, StyleNames.LevelCell).Where(cell => cell.ClassListContains(StyleNames.ToneOn)), Is.Empty, "the cream cells");
            Assert.That(ShownElements.WithClass(host.Home, StyleNames.CellLock), Is.Empty, "the locks shown");
        }

        /// <summary>
        /// Once every level is played, a wide window's home settles with the note in the ticket's place and its strip's last
        /// four rows, Levels 77 to 91 (Q180, Q181): on a tablet sideways and in PlayMode's editor window, 1280 x 960 units.
        /// In the editor's window it once never settled, as the title's box followed the title row's height, rounded to the
        /// pixels, up and down.
        /// </summary>
        [TestCase(1280, 800, 0, 40, 1.5f)]
        [TestCase(1280, 960, 0, 0, 0.5f)]
        public void After_the_last_level_a_wide_window_s_menu_shows_the_note_and_the_last_four_rows(int width, int height, int top, int bottom, float pixelsPerUnit)
        {
            pixelsPerPoint = pixelsPerUnit;
            ScreenHost host = ShowHome(TesterAt(FormBLevels + 1), width, height, top, bottom);

            Assert.That(host.ClassListContains(StyleNames.LayoutWide), Is.True, "whether the screens show the wide layout");
            Assert.That(Texts(host.Home, StyleNames.DoneNote), Is.EqualTo(new[] { Copy.TestDone }), "the note that the test is over");
            Assert.That(Texts(host.Home, StyleNames.CellNumber), Is.EqualTo(Numbers(FormBLevels - 14, 15)), "the strip's level cells: the last four rows");
        }

        /// <summary>
        /// The owner's home (Q179) on each window: its bar holds LEVELS, SETTINGS and Rules in that order, whole inside it
        /// and apart, their words whole, and on the inner screen, upright and sideways, no plate shows on the fold's band.
        /// </summary>
        [TestCase(360, 808, 51, 0, 3f, Fold.None)]
        [TestCase(396, 800, 24, 52, 2.69f, Fold.None)]
        [TestCase(500, 800, 0, 40, 2.4f, Fold.None)]
        [TestCase(772, 800, 0, 52, 2.69f, Fold.Down)]
        [TestCase(829, 800, 0, 52, 2.595f, Fold.Across)]
        [TestCase(1280, 800, 0, 40, 1.5f, Fold.None)]
        public void The_owner_s_home_bar_holds_LEVELS_SETTINGS_and_Rules_whole_and_apart_off_the_fold(int width, int height, int top, int bottom, float pixelsPerUnit, Fold fold)
        {
            pixelsPerPoint = pixelsPerUnit;
            ScreenHost host = ShowHome(TestSave.Start(new TestPlayer.Owner(TestForm.A)), width, height, top, bottom);
            VisualElement bar = host.Home.Q(className: StyleNames.HomeBar) ?? throw new AssertionException("The home screen has no bar.");
            List<PlateButton> plates = Plates(bar, StyleNames.Press4);
            Vector2 middle = host.worldBound.center;
            string[] onTheFold = fold switch
            {
                Fold.None => System.Array.Empty<string>(),
                Fold.Down => PlatesOn(host, plate => plate.xMax > middle.x - 12f && plate.xMin < middle.x + 12f),
                Fold.Across => PlatesOn(host, plate => plate.yMax > middle.y - 12f && plate.yMin < middle.y + 12f),
                _ => throw new AssertionException("No such fold: " + fold),
            };

            Assert.That(plates.Count, Is.EqualTo(3), "the owner's home bar's plates");
            Assert.That(
                new[] { plates[0].ClassListContains(StyleNames.HomeLevels), plates[1].ClassListContains(StyleNames.HomeSettings), plates[2].ClassListContains(StyleNames.HomeBar) },
                Is.EqualTo(new[] { true, true, true }),
                "whether the bar's plates are LEVELS, SETTINGS and Rules, in that order");
            Assert.That(plates[0].worldBound.xMin, Is.GreaterThanOrEqualTo(bar.worldBound.xMin - 0.5f), "LEVELS's left edge, against the bar's");
            Assert.That(plates[0].worldBound.xMax, Is.LessThanOrEqualTo(plates[1].worldBound.xMin + 0.5f), "LEVELS's right edge, against SETTINGS's left");
            Assert.That(plates[1].worldBound.xMax, Is.LessThanOrEqualTo(plates[2].worldBound.xMin + 0.5f), "SETTINGS's right edge, against Rules' left");
            Assert.That(plates[2].worldBound.xMax, Is.LessThanOrEqualTo(bar.worldBound.xMax + 0.5f), "Rules' right edge, against the bar's");
            Assert.That(SqueezedLabels(bar), Is.Empty, "the home bar's words with less room than they need");
            Assert.That(onTheFold, Is.Empty, "the shown plates on the fold's band");
        }

        /// <summary>A tester's home with Level 5 next, in a window this large with these insets, every motion played out.</summary>
        private ScreenHost ShowTesterHome(int width, int height, int top, int bottom) => ShowHome(TesterAt(5), width, height, top, bottom);

        /// <summary>The save of a tester (code K7Q2MU, form B) with this level next, no level won.</summary>
        private static TestSave TesterAt(int next)
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new AssertionException("K7Q2MU does not parse as a tester's code.");
            return TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(next));
        }

        /// <summary>The numbers of this many levels from the first, as the cells show them.</summary>
        private static string[] Numbers(int first, int count) =>
            Enumerable.Range(first, count).Select(level => level.ToString(CultureInfo.InvariantCulture)).ToArray();

        /// <summary>The home of the save's player, in a window this large with these insets, every motion played out.</summary>
        private ScreenHost ShowHome(TestSave save, int width, int height, int top, int bottom)
        {
            panelSize = new Vector2(width, height);
            var saves = new MemorySaves(save);
            var navigator = new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, BuildKind.Release, Option.Some<IPlayDataChoice>(new AnsweredChoice()));
            rootVisualElement.Add(host);
            host.Pad(Insets(width, height, top, bottom));
            Settle(simulate, host);
            return host;
        }

        /// <summary>The insets of a window this large whose safe area leaves this many units at its top and at its foot.</summary>
        private static SafeInsets Insets(int width, int height, int top, int bottom) => SafeInsets.ToPanel(
            new PixelSize(new HorizontalPixels(width), new VerticalPixels(height)),
            new PixelRect(new HorizontalPixels(0), new VerticalPixels(bottom), new PixelSize(new HorizontalPixels(width), new VerticalPixels(height - top - bottom))),
            new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(height)));

        private static int CellOf(ScreenHost host) => host.Play.Scene.Geometry.TryGet(out LotGeometry? lot) ? lot.Cell : 0;

        /// <summary>
        /// The play body's rows, each by its first class name, with its height: what the lot's room was measured from; where
        /// each clue row stands in the list of clues, with its margins, which set how tall the list's lines are; and what the
        /// first clue's face holds, which a clue row is as tall as.
        /// </summary>
        private static string Rows(ScreenHost host)
        {
            VisualElement body = host.Play.Q(className: StyleNames.PlayBody) ?? throw new AssertionException("The play screen has no body.");
            string rows = string.Join(", ", body.Children().Select(row => row.GetClasses().FirstOrDefault() + " " + Units(row.layout.height)));
            PlateButton? clue = host.Play.Q<PlateButton>(className: StyleNames.TagRow);
            if (clue is null)
            {
                return rows;
            }

            string clues = string.Join(", ", host.Play.Query<PlateButton>(className: StyleNames.TagRow).ToList().Select(Placed));
            string face = string.Join(", ", clue.Face.Children().Select(Box));
            string words = clue.Face.Q(className: StyleNames.TagWords) is { } held ? string.Join(", ", held.Query<VisualElement>().ToList().Skip(1).Select(Box)) : "none";
            return rows + "; the clues at " + clues + "; the first clue's face holding " + face + "; its words " + words;
        }

        /// <summary>Where an element stands in its parent, its size, and its top and bottom margins.</summary>
        private static string Placed(VisualElement element) =>
            Units(element.layout.x) + "," + Units(element.layout.y) + " " + Units(element.layout.width) + "x" + Units(element.layout.height)
            + " (" + Units(element.resolvedStyle.marginTop) + "/" + Units(element.resolvedStyle.marginBottom) + ")";

        /// <summary>An element's first class, or its type's name, its height and its top and bottom margins.</summary>
        private static string Box(VisualElement element) =>
            (element.GetClasses().FirstOrDefault() ?? element.GetType().Name) + " " + Units(element.layout.height)
            + " (" + Units(element.resolvedStyle.marginTop) + "/" + Units(element.resolvedStyle.marginBottom) + ")";

        private static string Units(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>The class names of each of the home's shown plates whose bounds the test picks.</summary>
        private static string[] PlatesOn(ScreenHost host, System.Func<Rect, bool> picked) =>
            host.Home.Query<PlateButton>().Where(plate => ShownElements.IsShown(plate) && picked(plate.worldBound))
                .ToList().Select(plate => string.Join(" ", plate.GetClasses())).ToArray();

        private static Rect BoundOf(VisualElement within, string className) =>
            (within.Q(className: className) ?? throw new AssertionException("Nothing shows " + className + ".")).worldBound;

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
