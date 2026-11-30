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
    /// The pencil marks on the play screen (P12 item 4), pressed and clicked as a player does, in a 360 x 800 panel with
    /// the game's theme, on the Example, whose vehicles 3 (blue) and 7 (red) start covered: a press held on a covered
    /// tile opens the wheel with the level's colours and Done, a colour clicked marks the tile, Done closes the wheel and
    /// the press taps nothing; a press held on an open tile opens nothing and taps its vehicle as a click does; and the
    /// ghost of a cover marked with its colour shows the tick once the cover lifts.
    /// </summary>
    [HostileCulture]
    public sealed class PencilMarkScreenTests : UITestFixture
    {
        /// <summary>The panel updates a click needs: the repaint's styles, the layout, and the layout a geometry change makes.</summary>
        private const int UpdatesToSettle = 3;

        /// <summary>Longer than the 500 ms a press is held for a long press.</summary>
        private const long HeldPressMs = 600;

        /// <summary>The Example's vehicles, ids 0 to 8.</summary>
        private const int ExampleVehicles = 9;

        private static readonly Vector2 PhonePanel = new Vector2(360, 800);

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void A_press_held_on_a_cover_opens_the_wheel_whose_colours_mark_the_tile_and_Done_closes_it()
        {
            ScreenHost host = ShowExample();

            HoldPress(host, 3);

            VisualElement wheel = TheShownWheel(host);
            Assert.That(ShownElements.LabelTexts(wheel), Is.EqualTo(new[] { Copy.PencilWheelHeading }), "the wheel's lines");
            Assert.That(ShownElements.ButtonTexts(wheel), Is.EqualTo(new[] { "R", "B", "Y", Copy.Done }), "the wheel's buttons");
            ClickButtonIn(wheel, "B");
            ClickButtonIn(wheel, "Y");
            ClickButtonIn(wheel, "Y");
            Assert.That(MarkedOptions(wheel), Is.EqualTo(new[] { "B" }), "the wheel's marked colours");
            ClickButtonIn(wheel, Copy.Done);

            Assert.That(ShownElements.WithClass(host, StyleNames.PencilWheel), Is.Empty, "the wheels shown after Done");
            Assert.That(ShownPencilMarks(host), Is.EqualTo(new[] { "B" }), "the pencil marks the tiles show");
            Assert.That(ShownElements.WithClass(host, StyleNames.Tile).Count, Is.EqualTo(ExampleVehicles), "the tiles shown: the press drove nothing out");
            Assert.That(ShownTexts(host, StyleNames.Status), Is.EqualTo(new[] { string.Empty }), "the status line, empty as no tap was played");
        }

        [Test]
        public void A_press_held_on_an_open_tile_opens_nothing_and_taps_its_vehicle()
        {
            ScreenHost host = ShowExample();

            HoldPress(host, 0);

            Assert.That(ShownElements.WithClass(host, StyleNames.PencilWheel), Is.Empty, "the wheels shown");
            Assert.That(ShownElements.WithClass(host, StyleNames.Tile).Count, Is.EqualTo(ExampleVehicles - 1), "the tiles shown once vehicle 0 has left");
        }

        [Test]
        public void The_ghost_of_a_cover_marked_with_its_colour_shows_the_tick_once_it_lifts()
        {
            ScreenHost host = ShowExample();
            HoldPress(host, 3);
            ClickButtonIn(TheShownWheel(host), "B");
            ClickButtonIn(TheShownWheel(host), Copy.Done);

            ClickTile(host, 0);
            Assert.That(ShownElements.WithClass(host, StyleNames.Confirmed), Is.Empty, "the ticks shown before the cover lifts");
            ClickTile(host, 3);

            List<VisualElement> ticks = ShownElements.WithClass(host, StyleNames.Confirmed);
            Assert.That(ticks.Count, Is.EqualTo(1), "the ticks shown once the blue cover has lifted");
            Assert.That(ticks[0].parent.ClassListContains(StyleNames.Ghost), Is.True, "whether the tick sits on a ghost");
            Assert.That(ShownTexts(host, StyleNames.Status), Is.EqualTo(new[] { "Cover lifted: blue." }), "the status line");
        }

        /// <summary>The screens of a release build over form A's catalogue, with its first entry, the Example, open, in the panel, laid out.</summary>
        private ScreenHost ShowExample()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(0);
            var host = new ScreenHost(navigator, BuildKind.Release);
            rootVisualElement.Add(host);
            Settle();
            return host;
        }

        /// <summary>Presses the vehicle's tile, holds the press past a long press, and lets go.</summary>
        private void HoldPress(ScreenHost host, int piece)
        {
            VisualElement tile = TileOf(host, piece);
            Assert.That(ShownElements.IsShown(tile), Is.True, "whether the tile is shown to be pressed");
            simulate.MouseDown(tile);
            simulate.FrameUpdateMs(HeldPressMs);
            simulate.MouseUp(tile);
            Settle();
        }

        private void ClickTile(ScreenHost host, int piece)
        {
            VisualElement tile = TileOf(host, piece);
            Assert.That(ShownElements.IsShown(tile), Is.True, "whether the tile is shown to be clicked");
            simulate.Click(tile);
            Settle();
        }

        private void ClickButtonIn(VisualElement root, string text)
        {
            foreach (Button button in ShownElements.OfType<Button>(root))
            {
                if (button.text == text)
                {
                    simulate.Click(button);
                    Settle();
                    return;
                }
            }

            throw new AssertionException("No shown button under " + string.Join(" ", root.GetClasses()) + " reads " + text + ".");
        }

        private void Settle()
        {
            for (int update = 0; update < UpdatesToSettle; update++)
            {
                simulate.FrameUpdate();
            }
        }

        /// <summary>The tile of the vehicle: the tile layer holds one for each of the Example's vehicles, in PieceId order.</summary>
        private static VisualElement TileOf(ScreenHost host, int piece)
        {
            List<VisualElement> tiles = host.Query(className: StyleNames.Tile).ToList();
            Assert.That(tiles.Count, Is.EqualTo(ExampleVehicles), "the tiles the tile layer holds, one for each vehicle");
            return tiles[piece];
        }

        private static VisualElement TheShownWheel(VisualElement root)
        {
            List<VisualElement> wheels = ShownElements.WithClass(root, StyleNames.PencilWheel);
            Assert.That(wheels.Count, Is.EqualTo(1), "the wheels shown");
            return wheels[0];
        }

        /// <summary>The letters of the wheel's colours that are marked.</summary>
        private static List<string> MarkedOptions(VisualElement wheel)
        {
            var letters = new List<string>();
            foreach (Button button in ShownElements.OfType<Button>(wheel))
            {
                if (button.ClassListContains(StyleNames.Marked))
                {
                    letters.Add(button.text);
                }
            }

            return letters;
        }

        /// <summary>The pencil marks the tiles show, in tile order.</summary>
        private static List<string> ShownPencilMarks(VisualElement root) => ShownTexts(root, StyleNames.PencilMarks);

        private static List<string> ShownTexts(VisualElement root, string className)
        {
            var texts = new List<string>();
            foreach (Label label in ShownElements.OfType<Label>(root))
            {
                if (label.ClassListContains(className))
                {
                    texts.Add(label.text);
                }
            }

            return texts;
        }
    }
}
