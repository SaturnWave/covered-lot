using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;
using Motion = CoveredLot.Core.Settings.Motion;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The owner's Insight on the play screen in the user's design (Covered Lot v2), on the Example, whose tarps are piece 3
    /// (blue) and piece 7 (red), for the owner of form A, in a 360 x 800 panel with the game's theme. While Insight picks, a
    /// press on an open piece does nothing, and the outline round the tarps pulses, or stands with reduced motion, with the
    /// screens otherwise at rest; a peek shows the picked tarp's colour and leaves the other tarp covered. The
    /// level's Insight carries over Restart (Q42): the tarp still shows its colour, the booster is still spent. A tarp seen
    /// through the carried Insight is the same tarp as one seen by a peek: it still comes off as its piece leaves, with its
    /// toast, and the ledger highlight dims it as after the peek. These are the simple UI's InsightScreenTests, which the
    /// design's first commit dropped, in the design's look, and the review's finding 8.
    /// </summary>
    [HostileCulture]
    public sealed class InsightScreenTests : UITestFixture
    {
        private const int ExampleVehicles = 9;
        private static readonly Vector2 PhonePanel = new(360, 800);

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void A_press_on_an_open_piece_while_Insight_picks_does_nothing()
        {
            ScreenHost host = ShowExample();
            Click(simulate, host, host.Play, StyleNames.Booster, 0);

            Tap(simulate, host, 4);

            Assert.That(Tiles(host), Is.EqualTo(Enumerable.Range(0, ExampleVehicles)), "the pieces in the lot: none left");
            Assert.That(Texts(host.Play, StyleNames.BoosterCaption), Is.EqualTo(new[] { "CANCEL", "MARK" }), "the boosters' captions: Insight still picks");
            Assert.That(Texts(host.Play, StyleNames.BoosterCount), Is.EqualTo(new[] { "1" }), "the Insight's count, still unspent");
        }

        [Test]
        public void While_Insight_picks_the_outline_pulses_and_the_screens_are_at_rest()
        {
            ScreenHost host = ShowExample();
            Click(simulate, host, host.Play, StyleNames.Booster, 0);

            bool isAtRest = host.IsIdle;
            (float faintest, float fullest) = OutlineOverTwoPulses(host);

            Assert.That(isAtRest, Is.True, "whether the screens are at rest once the prompt has come");
            Assert.That(faintest, Is.EqualTo(0.1f).Within(0.01f), "the outline at its faintest");
            Assert.That(fullest, Is.EqualTo(1f).Within(0.01f), "the outline at its fullest");
        }

        [Test]
        public void With_reduced_motion_the_outline_stands_while_Insight_picks()
        {
            ScreenHost host = ShowExample();
            host.ScriptChangeSettings(host.Navigator.Settings.WithMotion(Motion.Reduced));
            Click(simulate, host, host.Play, StyleNames.Booster, 0);

            Assert.That(OutlineOverTwoPulses(host), Is.EqualTo((1f, 1f)), "the outline at its faintest and at its fullest");
        }

        [Test]
        public void A_peek_shows_the_picked_tarp_s_colour_and_leaves_the_other_tarp_covered()
        {
            ScreenHost host = ShowExample();

            PeekAt(host, 7);

            Assert.That(TileOf(host, 7).Colour.HasValue, Is.True, "whether piece 7 shows its colour");
            Assert.That(TileOf(host, 3).Colour.HasValue, Is.False, "whether piece 3 shows its colour");
        }

        [Test]
        public void The_level_s_Insight_carries_over_Restart_the_tarp_still_in_its_colour_and_the_booster_spent()
        {
            ScreenHost host = ShowExample();
            PeekAt(host, 7);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 2);

            Assert.That(TileOf(host, 7).Colour.HasValue, Is.True, "whether piece 7 shows its colour after Restart");
            Assert.That(TileOf(host, 3).Colour.HasValue, Is.False, "whether piece 3 shows its colour after Restart");
            Assert.That(Texts(host.Play, StyleNames.BoosterCount), Is.EqualTo(new[] { "0" }), "the Insight's count after Restart");
            VisualElement column = Plates(host.Play, StyleNames.Booster)[0].parent;
            Assert.That(ShownElements.IsShown(column.Q(className: StyleNames.Veil)), Is.True, "whether the spent Insight's column shows its veil after Restart");
        }

        /// <summary>
        /// Insight on piece 3, then Restart: the new attempt shows piece 3's colour through its tarp, and the tarp still comes
        /// off as the piece leaves, toasting it, as after a peek in the same attempt.
        /// </summary>
        [Test]
        public void A_tarp_seen_through_the_carried_Insight_still_comes_off_its_piece_with_its_toast()
        {
            ScreenHost host = ShowExample();
            PeekAt(host, 3);
            Click(simulate, host, TopBar(host), StyleNames.Press4, 2);

            Slide(simulate, host, 0);
            host.Play.Scene.ScriptSlide(new PuzzleCore.PieceId(3));
            for (int step = 0; step < 4; step++)
            {
                host.Advance(100f);
                simulate.FrameUpdate();
            }

            string toast = Toast(host);
            Settle(simulate, host);

            Assert.That(toast, Is.EqualTo("Cover lifted: blue."), "the toast as piece 3 leaves");
            Assert.That(Tiles(host), Has.No.Member(3), "the pieces in the lot after piece 3 left");
        }

        /// <summary>The ledger highlight dims a tarp whose colour Insight has shown, as no colour it outlines: after the peek, and the same after Restart.</summary>
        [Test]
        public void The_ledger_highlight_dims_a_tarp_seen_through_the_carried_Insight_as_after_the_peek()
        {
            ScreenHost host = ShowExample();
            PeekAt(host, 7);
            Click(simulate, host, host.Play, StyleNames.Pill, 1);
            bool dimmedAfterThePeek = TileOf(host, 7).Faded;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 2);

            Click(simulate, host, host.Play, StyleNames.Pill, 1);

            Assert.That(dimmedAfterThePeek, Is.True, "the premise: whether blue's highlight dims piece 7 after the peek");
            Assert.That(TileOf(host, 7).Faded, Is.True, "whether blue's highlight dims piece 7 after Restart");
            Assert.That(TileOf(host, 3).Faded, Is.False, "whether blue's highlight dims piece 3, which could be blue");
        }

        /// <summary>The least and the most opacity of the outline round the tarps in 1.8 s, in which the design has it pulse twice.</summary>
        private static (float Faintest, float Fullest) OutlineOverTwoPulses(ScreenHost host)
        {
            PickFigure outline = host.Play.Q<PickFigure>() ?? throw new AssertionException("The lot has no outline for a pick.");
            float faintest = 1f;
            float fullest = 0f;
            for (int step = 0; step < 60; step++)
            {
                host.Advance(30f);
                faintest = Mathf.Min(faintest, outline.style.opacity.value);
                fullest = Mathf.Max(fullest, outline.style.opacity.value);
            }

            return (faintest, fullest);
        }

        /// <summary>Insight picks, and the tap on the piece lifts its tarp's colour into view.</summary>
        private void PeekAt(ScreenHost host, int piece)
        {
            Click(simulate, host, host.Play, StyleNames.Booster, 0);
            Tap(simulate, host, piece);
            Assert.That(TileOf(host, piece).Colour.HasValue, Is.True, "the premise: whether the peek shows piece " + piece.ToString(System.Globalization.CultureInfo.InvariantCulture) + "'s colour");
        }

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
