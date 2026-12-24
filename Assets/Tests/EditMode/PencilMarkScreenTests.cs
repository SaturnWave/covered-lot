using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The pencil marks on the play screen in the user's design (Covered Lot v2: the mark sheet and the tarps' tape), on the
    /// Example, whose tarps are piece 3 (blue) and piece 7 (red), for the owner of form A, in a 360 x 800 panel with the
    /// game's theme: the sheet offers exactly the level's colours, red, blue and yellow, none marked; a colour pressed
    /// marks the tarp, pressed again takes the mark off; the tarp's tape shows the marked colours on the lot; a tap on the
    /// blocked tarp 7 bumps it and opens no sheet; a press that slips off a tarp and back, through the panel's own pointer
    /// events, opens nothing and taps nothing; and Restart closes an open sheet. These are the simple UI's
    /// PencilMarkScreenTests, which the design's first commit dropped, in the design's look.
    /// </summary>
    [HostileCulture]
    public sealed class PencilMarkScreenTests : UITestFixture
    {
        private const int ExampleVehicles = 9;
        private static readonly Vector2 PhonePanel = new(360, 800);

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        /// <summary>A test that steps the pointer's events a frame of 16 ms at a time leaves the framework's own frame for the next.</summary>
        [TearDown]
        public void PutTheSimulatedFrameBack() => simulate.ResetTimePerSimulatedFrameToDefault();

        [Test]
        public void The_sheet_offers_exactly_the_level_s_colours_none_marked()
        {
            ScreenHost host = ShowExample();

            Hold(simulate, host, 3);

            Assert.That(Texts(host.Play, StyleNames.SheetColour), Is.EqualTo(new[] { "R", "B", "Y" }), "the sheet's colours, by their letters");
            Assert.That(Plates(host.Play, StyleNames.SheetColour).Count(plate => plate.ClassListContains(StyleNames.ToneOn)), Is.EqualTo(0), "the colours shown marked");
        }

        [Test]
        public void A_colour_pressed_marks_the_tarp_and_its_tape_shows_it_on_the_lot_and_pressed_again_takes_it_off()
        {
            ScreenHost host = ShowExample();
            Hold(simulate, host, 3);

            Click(simulate, host, host.Play, StyleNames.SheetColour, 1);
            Click(simulate, host, host.Play, StyleNames.SheetColour, 2);
            List<Swatch> taped = TileOf(host, 3).TapeMarks.ToList();
            Click(simulate, host, host.Play, StyleNames.SheetColour, 2);
            List<bool> marked = Plates(host.Play, StyleNames.SheetColour).Select(plate => plate.ClassListContains(StyleNames.ToneOn)).ToList();
            Click(simulate, host, Plates(host.Play, StyleNames.Sheet)[0], StyleNames.ToneAccent);

            Assert.That(taped, Is.EqualTo(new[] { Swatch.Blue, Swatch.Yellow }), "the colours piece 3's tape shows once blue and yellow are marked");
            Assert.That(marked, Is.EqualTo(new[] { false, true, false }), "the colours shown marked once yellow is pressed again");
            Assert.That(TileOf(host, 3).TapeMarks, Is.EqualTo(new[] { Swatch.Blue }), "the colours piece 3's tape shows after Done");
            Assert.That(Session(host).MarksOn(new PieceId(3)).Colours.Select(colour => (int)colour.Value), Is.EqualTo(new[] { 2 }), "the colours the session holds on piece 3: blue alone");
            Assert.That(TileOf(host, 7).TapeMarks, Is.Empty, "the colours piece 7's tape shows, which was never marked");
        }

        [Test]
        public void A_tap_on_the_blocked_tarp_7_bumps_it_and_opens_no_sheet()
        {
            ScreenHost host = ShowExample();

            Tap(simulate, host, 7);

            Assert.That(Shows(host.Play.Scene, StyleNames.Blocker), Is.True, "whether the blocker's ring shows");
            Assert.That(Shows(host.Play, StyleNames.Sheet), Is.False, "whether the sheet opened");
            Assert.That(Tiles(host), Is.EqualTo(Enumerable.Range(0, ExampleVehicles)), "the pieces in the lot: the bump moved none out");
        }

        /// <summary>
        /// A finger pressed on the tarp, slid off it sideways and back before the long press, and let go: a press that moved
        /// is neither a tap nor a long press, and a sideways slide arms no exit, so nothing opens and the session is not tapped.
        /// </summary>
        [Test]
        public void A_press_that_slips_off_the_tarp_and_back_opens_nothing_and_taps_nothing()
        {
            ScreenHost host = ShowExample();
            simulate.timePerSimulatedFrameMs = 16;
            PieceFigure three = TileOf(host, 3);
            var rest = new Vector2(three.X, three.Y);
            Vector2 centre = PickedCentre(simulate, host, 3);
            Vector2 aside = centre + new Vector2(three.W, 0f);

            simulate.MouseDown(centre);
            simulate.MouseMove(centre, aside);
            simulate.MouseMove(aside, centre);
            for (int step = 0; step < 12; step++)
            {
                simulate.FrameUpdate(0.05);
            }

            simulate.MouseUp(centre);
            Settle(simulate, host);

            Assert.That(Shows(host.Play, StyleNames.Sheet), Is.False, "whether the sheet opened");
            Assert.That(Tiles(host), Is.EqualTo(Enumerable.Range(0, ExampleVehicles)), "the pieces in the lot");
            Assert.That(Session(host).LastTap, Is.InstanceOf<TapFeedback.None>(), "the session's last tap: none");
            Assert.That(new Vector2(three.X, three.Y), Is.EqualTo(rest), "piece 3's place, against its rest");
        }

        /// <summary>On a large screen and in a split one the display's own bar lies over the window's foot, where the sheet stands.</summary>
        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void The_sheet_s_plates_lie_clear_of_the_display_s_bar(PaperWindow window)
        {
            pixelsPerPoint = window.PixelsPerUnit;
            panelSize = window.Size;
            ScreenHost host = ShowExample();
            host.Pad(window.Insets);
            Settle(simulate, host);

            Hold(simulate, host, 3);

            PlateButton sheet = Plates(host.Play, StyleNames.Sheet).Single();
            List<Rect> plates = ShownElements.OfType<PlateButton>(sheet).Where(plate => plate != sheet).Select(plate => plate.worldBound).ToList();
            Assert.That(plates.Count, Is.EqualTo(4), "the sheet's plates: three colours and DONE");
            Assert.That(plates.Where(plate => !window.HoldsClear(plate)), Is.Empty, "the plates that reach into the bar");
        }

        [Test]
        public void Restart_closes_an_open_sheet()
        {
            ScreenHost host = ShowExample();
            Hold(simulate, host, 3);
            bool open = Shows(host.Play, StyleNames.Sheet);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 2);

            Assert.That(open, Is.True, "the premise: whether the sheet opened");
            Assert.That(Shows(host.Play, StyleNames.Sheet), Is.False, "whether the sheet shows after Restart");
            Assert.That(Shows(host.Play, StyleNames.Card), Is.False, "whether an end card shows after Restart");
        }

        /// <summary>The session in play.</summary>
        private static GameSession Session(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Playing playing ? playing.Session : throw new AssertionException("No level is in play.");

        private static VisualElement TopBar(ScreenHost host) => host.Play.Q(className: StyleNames.TopBar) ?? throw new AssertionException("The play screen has no top bar.");

        private ScreenHost ShowExample()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(0);
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }
    }
}
