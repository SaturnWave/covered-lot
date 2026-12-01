using System.Collections.Generic;
using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The ledger highlight on the play screen (P12 item 4), clicked as a player clicks it, in a 360 x 800 panel with the
    /// game's theme, on the Example of form A, whose covers are the blue 3 and the red 7: a click on the blue pill fills
    /// it and outlines both covers, a second click clears both; the yellow pill, of which no vehicle is covered, outlines
    /// none; Restart clears the highlight, while the rules and Back keep it; a bump's blocker keeps its yellow outline on a
    /// highlighted cover; the blue 3 marked red alone on the pencil-mark wheel is not outlined for blue (the rule by
    /// pencil marks, the user's choice); and every pill is a 48-unit target.
    /// </summary>
    [HostileCulture]
    public sealed class LedgerHighlightScreenTests : UITestFixture
    {
        /// <summary>The panel updates a click needs: the repaint's styles, the layout, and the layout a geometry change makes.</summary>
        private const int UpdatesToSettle = 3;

        private const float SmallestTarget = 48f;

        /// <summary>Longer than the 500 ms a press is held for a long press, which opens the pencil-mark wheel.</summary>
        private const long HeldPressMs = 600;

        private static readonly Vector2 PhonePanel = new Vector2(360, 800);

        /// <summary>The blocker's outline, CoveredLot.uss's --cl-blocker, #FFD400.</summary>
        private static readonly Color32 BlockerColour = new Color32(0xFF, 0xD4, 0x00, 0xFF);

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void The_blue_pill_outlines_both_covers_until_it_is_clicked_again()
        {
            ScreenHost host = ShowExample();

            ClickPill(host, "B 1");

            Assert.That(OutlinedTiles(host), Is.EqualTo(new[] { 3, 7 }), "the tiles outlined for blue");
            Assert.That(SelectedPills(host), Is.EqualTo(new[] { "B 1" }), "the pills filled");
            ClickPill(host, "B 1");
            Assert.That(OutlinedTiles(host), Is.Empty, "the tiles outlined after the second click");
            Assert.That(SelectedPills(host), Is.Empty, "the pills filled after the second click");
        }

        [Test]
        public void The_yellow_pill_outlines_no_tile_and_Restart_clears_the_highlight()
        {
            ScreenHost host = ShowExample();

            ClickPill(host, "Y 0");
            Assert.That(OutlinedTiles(host), Is.Empty, "the tiles outlined for yellow, of which no vehicle is covered");
            Assert.That(SelectedPills(host), Is.EqualTo(new[] { "Y 0" }), "the pills filled");
            ClickPill(host, "B 1");
            ClickButton(host, Copy.Restart);

            Assert.That(OutlinedTiles(host), Is.Empty, "the tiles outlined after Restart");
            Assert.That(SelectedPills(host), Is.Empty, "the pills filled after Restart");
        }

        [Test]
        public void A_cover_marked_red_alone_is_not_outlined_for_blue()
        {
            ScreenHost host = ShowExample();
            VisualElement tile = host.Query(className: StyleNames.Tile).ToList()[3];
            simulate.MouseDown(tile);
            simulate.FrameUpdateMs(HeldPressMs);
            simulate.MouseUp(tile);
            Settle();
            ClickButton(host, "R");
            ClickButton(host, Copy.Done);

            ClickPill(host, "B 1");

            Assert.That(OutlinedTiles(host), Is.EqualTo(new[] { 7 }), "the tiles outlined for blue once the blue 3 is marked red alone");
        }

        [Test]
        public void A_bump_s_blocker_keeps_its_yellow_outline_on_a_highlighted_cover()
        {
            ScreenHost host = ShowExample();
            ClickPill(host, "B 1");

            // The yellow 2 drives east into the covered blue 3 first.
            simulate.Click(host.Query(className: StyleNames.Tile).ToList()[2]);
            Settle();

            VisualElement blocker = host.Query(className: StyleNames.Tile).ToList()[3];
            Assert.That(blocker.ClassListContains(StyleNames.Highlighted) && blocker.ClassListContains(StyleNames.Blocker), Is.True, "whether tile 3 is both highlighted and the blocker");
            Assert.That((Color32)blocker.resolvedStyle.borderTopColor, Is.EqualTo(BlockerColour), "tile 3's outline: the blocker's yellow, --cl-blocker");
        }

        [Test]
        public void The_rules_and_Back_keep_the_highlight()
        {
            ScreenHost host = ShowExample();
            ClickPill(host, "B 1");

            ClickButton(host, Copy.RulesButton);
            ClickButton(host, Copy.Back);

            Assert.That(OutlinedTiles(host), Is.EqualTo(new[] { 3, 7 }), "the tiles outlined after the rules");
            Assert.That(SelectedPills(host), Is.EqualTo(new[] { "B 1" }), "the pills filled after the rules");
        }

        [Test]
        public void Every_pill_is_a_48_unit_target()
        {
            ScreenHost host = ShowExample();

            List<VisualElement> pills = ShownElements.WithClass(host, StyleNames.Pill);
            Assert.That(pills.Count, Is.EqualTo(3), "the pills shown");
            foreach (VisualElement pill in pills)
            {
                Assert.That(pill.layout.width, Is.GreaterThanOrEqualTo(SmallestTarget), "the width of the pill " + ((Label)pill).text);
                Assert.That(pill.layout.height, Is.GreaterThanOrEqualTo(SmallestTarget), "the height of the pill " + ((Label)pill).text);
            }
        }

        /// <summary>The screens of a release build over form A's catalogue, as the owner plays it, with the Example open.</summary>
        private ScreenHost ShowExample()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(0);
            var host = new ScreenHost(navigator, BuildKind.Release);
            rootVisualElement.Add(host);
            Settle();
            return host;
        }

        private void ClickPill(ScreenHost host, string text)
        {
            foreach (Label pill in ShownElements.OfType<Label>(host))
            {
                if (pill.ClassListContains(StyleNames.Pill) && pill.text == text)
                {
                    simulate.Click(pill);
                    Settle();
                    return;
                }
            }

            throw new AssertionException("No shown pill reads " + text + ".");
        }

        private void ClickButton(ScreenHost host, string text)
        {
            foreach (Button button in ShownElements.OfType<Button>(host))
            {
                if (button.text == text)
                {
                    simulate.Click(button);
                    Settle();
                    return;
                }
            }

            throw new AssertionException("No shown button reads " + text + ".");
        }

        private void Settle()
        {
            for (int update = 0; update < UpdatesToSettle; update++)
            {
                simulate.FrameUpdate();
            }
        }

        /// <summary>The vehicles whose tiles are outlined by the highlight, in PieceId order (the tile layer holds one tile for each vehicle).</summary>
        private static List<int> OutlinedTiles(ScreenHost host)
        {
            var pieces = new List<int>();
            List<VisualElement> tiles = host.Query(className: StyleNames.Tile).ToList();
            for (int piece = 0; piece < tiles.Count; piece++)
            {
                if (tiles[piece].ClassListContains(StyleNames.Highlighted))
                {
                    pieces.Add(piece);
                }
            }

            return pieces;
        }

        private static List<string> SelectedPills(ScreenHost host)
        {
            var texts = new List<string>();
            foreach (Label pill in ShownElements.OfType<Label>(host))
            {
                if (pill.ClassListContains(StyleNames.Pill) && pill.ClassListContains(StyleNames.Selected))
                {
                    texts.Add(pill.text);
                }
            }

            return texts;
        }
    }
}
