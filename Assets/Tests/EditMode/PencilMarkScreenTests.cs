using System.Collections.Generic;
using System.Globalization;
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
    /// tile opens the wheel with the level's colours, none marked yet, and Done, a colour clicked marks the tile, Done
    /// closes the wheel and the press taps nothing; a press held on an open tile opens nothing and taps its vehicle as a
    /// click does; a click on the blocked red 7 bumps it and opens no wheel later; a press that slips off the tile and
    /// back opens nothing and taps nothing; Restart closes the wheel; the ghost of a cover marked with its colour shows
    /// the tick once the cover lifts, beside the ghost, undimmed, in its own light green; a colour clicked on the wheel
    /// keeps the outline of its swatch, under the pointer and once the pointer has left, so neither the theme's hover nor
    /// its focus replaces it (the phone check of item 4 saw a blue ring on the pink option); the marks sit beside the
    /// label on a cover lying across, as the red 7 does, and along the foot of an upright one, as the blue 3; and on form
    /// A's Level 40, the 8x8 lot with three tags of the phone check, whose covered pink 6 lies across with tag 3, marked
    /// with all five colours, more than the row has room for, the badge, the label and the marks share the tile's row in
    /// that order, the label keeps the width of its text, and the marks, on one line, give up the room they lack, end in
    /// an ellipsis and stay within the tile.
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

        /// <summary>Form A's Level 40 (slot 39), an 8x8 lot with three tags, and its place in the level list after the Example.</summary>
        private const int LevelForty = 40;

        /// <summary>Level 40's vehicles, ids 0 to 20; its pink 6 starts covered, lies across and carries tag 3, "not Y".</summary>
        private const int LevelFortyVehicles = 21;

        /// <summary>Level 40's pink 6, the tagged cover lying across.</summary>
        private const int TaggedCoverAcross = 6;

        /// <summary>How far apart two edges of the layout may stand and still meet, in panel units.</summary>
        private const float EdgesMeet = 0.5f;

        private static readonly Vector2 PhonePanel = new Vector2(360, 800);

        /// <summary>The tick's colour, CoveredLot.uss's --cl-tick, #8CE99A.</summary>
        private static readonly Color32 TickColour = new Color32(0x8C, 0xE9, 0x9A, 0xFF);

        /// <summary>The red swatch, CoveredLot.uss's --cl-red, #D55E00.</summary>
        private static readonly Color32 RedSwatch = new Color32(0xD5, 0x5E, 0x00, 0xFF);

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
            Assert.That(MarkedOptions(wheel), Is.Empty, "the wheel's marked colours before any mark");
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
            Assert.That(ticks[0].parent.Q(className: StyleNames.Ghost), Is.Not.Null, "the ghost beside the tick, in the same slot");
            for (VisualElement? each = ticks[0]; each is not null; each = each.parent)
            {
                Assert.That(each.resolvedStyle.opacity, Is.EqualTo(1f), "the opacity of the tick and of each element above it, so nothing dims it");
            }

            Assert.That((Color32)ticks[0].resolvedStyle.borderBottomColor, Is.EqualTo(TickColour), "the tick's colour, CoveredLot.uss's --cl-tick");
            Assert.That(ShownTexts(host, StyleNames.Status), Is.EqualTo(new[] { "Cover lifted: blue." }), "the status line");
        }

        [Test]
        public void A_click_on_a_blocked_cover_bumps_it_and_opens_no_wheel_later()
        {
            ScreenHost host = ShowExample();

            ClickTile(host, 7);
            Settle();

            Assert.That(ShownElements.WithClass(host, StyleNames.PencilWheel), Is.Empty, "the wheels shown after a click on the blocked red 7");
            Assert.That(ShownTexts(host, StyleNames.Status), Is.EqualTo(new[] { "Something is in its way." }), "the status line");
        }

        [Test]
        public void A_press_that_slips_off_the_tile_and_back_opens_no_wheel_and_taps_nothing()
        {
            ScreenHost host = ShowExample();
            VisualElement tile = TileOf(host, 3);

            simulate.MouseDown(tile);
            simulate.MouseMove(TileOf(host, 0));
            simulate.FrameUpdateMs(HeldPressMs);
            simulate.MouseMove(tile);
            simulate.MouseUp(tile);
            Settle();

            Assert.That(ShownElements.WithClass(host, StyleNames.PencilWheel), Is.Empty, "the wheels shown");
            Assert.That(ShownElements.WithClass(host, StyleNames.Tile).Count, Is.EqualTo(ExampleVehicles), "the tiles shown: the press drove nothing out");
            Assert.That(ShownTexts(host, StyleNames.Status), Is.EqualTo(new[] { string.Empty }), "the status line");
        }

        [Test]
        public void Restart_closes_the_wheel()
        {
            ScreenHost host = ShowExample();
            HoldPress(host, 3);
            TheShownWheel(host);

            ClickButtonIn(host, Copy.Restart);

            Assert.That(ShownElements.WithClass(host, StyleNames.PencilWheel), Is.Empty, "the wheels shown after Restart");
        }

        [Test]
        public void A_colour_clicked_on_the_wheel_keeps_the_outline_of_its_swatch()
        {
            ScreenHost host = ShowExample();
            HoldPress(host, 3);
            VisualElement wheel = TheShownWheel(host);

            ClickButtonIn(wheel, "R");
            Color32 underThePointer = ButtonIn(wheel, "R").resolvedStyle.borderTopColor;
            simulate.MouseMove(wheel.Q<Label>());
            Settle();

            Assert.That(MarkedOptions(wheel), Is.EqualTo(new[] { "R" }), "the wheel's marked colours");
            Assert.That(underThePointer, Is.EqualTo(RedSwatch), "the outline of the red option under the pointer once clicked, CoveredLot.uss's --cl-red");
            Assert.That((Color32)ButtonIn(wheel, "R").resolvedStyle.borderTopColor, Is.EqualTo(RedSwatch), "the outline of the red option once the pointer has left it for the heading");
        }

        [Test]
        public void The_marks_sit_beside_the_label_on_a_cover_lying_across_and_along_the_foot_of_an_upright_one()
        {
            ScreenHost host = ShowExample();
            HoldPress(host, 7);
            ClickButtonIn(TheShownWheel(host), "R");
            ClickButtonIn(TheShownWheel(host), "B");
            ClickButtonIn(TheShownWheel(host), Copy.Done);
            HoldPress(host, 3);
            ClickButtonIn(TheShownWheel(host), "B");
            ClickButtonIn(TheShownWheel(host), Copy.Done);

            Rect across = TileOf(host, 7).worldBound;
            Rect acrossLabel = TileOf(host, 7).Q<Label>(className: StyleNames.TileLabel).worldBound;
            Rect acrossMarks = TileOf(host, 7).Q<Label>(className: StyleNames.PencilMarks).worldBound;
            Rect upright = TileOf(host, 3).worldBound;
            Rect uprightMarks = TileOf(host, 3).Q<Label>(className: StyleNames.PencilMarks).worldBound;
            Assert.That(ShownPencilMarks(host), Is.EqualTo(new[] { "B", "R B" }), "the pencil marks the tiles show, in tile order");
            Assert.That(across.width, Is.GreaterThan(across.height), "whether the red 7 lies across");
            Assert.That(acrossMarks.xMin, Is.GreaterThanOrEqualTo(acrossLabel.xMax - EdgesMeet), "the left edge of the red 7's marks, against the right edge of its label");
            Assert.That(acrossMarks.xMax, Is.LessThanOrEqualTo(across.xMax + EdgesMeet), "the right edge of the red 7's marks, against its tile's");
            Assert.That(acrossMarks.width, Is.GreaterThan(0f), "the width of the red 7's marks");
            Assert.That(upright.height, Is.GreaterThan(upright.width), "whether the blue 3 stands upright");
            Assert.That(uprightMarks.width, Is.EqualTo(upright.width).Within(EdgesMeet), "the width of the blue 3's marks, against its tile's");
            Assert.That(uprightMarks.yMax, Is.EqualTo(upright.yMax).Within(2f), "the foot of the blue 3's marks, against its tile's");
        }

        [Test]
        public void On_a_tagged_cover_lying_across_with_more_marks_than_fit_the_label_keeps_its_width_beside_the_badge()
        {
            ScreenHost host = ShowEntry(LevelForty);
            HoldPress(host, TaggedCoverAcross, LevelFortyVehicles);
            foreach (string letter in new[] { "R", "B", "Y", "G", "P" })
            {
                ClickButtonIn(TheShownWheel(host), letter);
            }

            ClickButtonIn(TheShownWheel(host), Copy.Done);

            VisualElement tile = TileOf(host, TaggedCoverAcross, LevelFortyVehicles);
            VisualElement badge = tile.Q(className: StyleNames.Badge);
            Label label = tile.Q<Label>(className: StyleNames.TileLabel);
            Label marks = tile.Q<Label>(className: StyleNames.PencilMarks);
            float labelText = NaturalSize(label).x;
            float marksText = NaturalSize(marks).x;
            float rowNeeds = badge.resolvedStyle.marginLeft + badge.worldBound.width + labelText + marks.resolvedStyle.paddingRight + marksText;
            Assert.That(tile.ClassListContains(StyleNames.Covered), Is.True, "whether the pink 6 is shown covered");
            Assert.That(tile.worldBound.width, Is.GreaterThan(tile.worldBound.height), "whether the pink 6 lies across");
            Assert.That(ShownElements.IsShown(badge), Is.True, "whether the pink 6 shows its tag's badge");
            Assert.That(marks.text, Is.EqualTo("R B Y G P"), "the pink 6's marks");
            Assert.That(rowNeeds, Is.GreaterThan(tile.contentRect.width), "what the badge, the label and the marks need at their texts' widths, against the pink 6's tile: the row is too short for all five marks");

            // Every check of the row runs, so a failure names each part that broke, not only the first.
            var broken = new List<string>();
            Expect(broken, label.worldBound.xMin >= badge.worldBound.xMax - EdgesMeet, "the label starts at " + Units(label.worldBound.xMin) + ", left of the badge's end at " + Units(badge.worldBound.xMax));
            Expect(broken, label.contentRect.width >= labelText - EdgesMeet, "the label is " + Units(label.contentRect.width) + " wide, narrower than its text's " + Units(labelText));
            Expect(broken, marks.worldBound.xMin >= label.worldBound.xMax - EdgesMeet, "the marks start at " + Units(marks.worldBound.xMin) + ", left of the label's end at " + Units(label.worldBound.xMax));
            Expect(broken, marks.worldBound.xMax <= tile.worldBound.xMax + EdgesMeet, "the marks end at " + Units(marks.worldBound.xMax) + ", past the tile's end at " + Units(tile.worldBound.xMax));
            Expect(broken, marks.contentRect.width < marksText - EdgesMeet, "the marks kept " + Units(marks.contentRect.width) + " of their text's " + Units(marksText) + ": they did not give way");
            Expect(broken, marks.resolvedStyle.whiteSpace == WhiteSpace.NoWrap, "the marks may wrap: " + marks.resolvedStyle.whiteSpace);
            Expect(broken, marks.resolvedStyle.textOverflow == TextOverflow.Ellipsis, "the marks end cut short with " + marks.resolvedStyle.textOverflow + ", not an ellipsis");
            Assert.That(broken, Is.Empty, "what broke in the pink 6's row");
        }

        /// <summary>Adds what broke to the list when the check does not hold.</summary>
        private static void Expect(List<string> broken, bool holds, string whatBroke)
        {
            if (!holds)
            {
                broken.Add(whatBroke);
            }
        }

        /// <summary>A layout measure, in panel units with at most one decimal, the same in every culture.</summary>
        private static string Units(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        /// <summary>The size a label's text takes on one line with no width given, as the layout measures it.</summary>
        private static Vector2 NaturalSize(Label label) =>
            label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);

        /// <summary>The screens of a release build over form A's catalogue, with its first entry, the Example, open, in the panel, laid out.</summary>
        private ScreenHost ShowExample() => ShowEntry(0);

        /// <summary>The screens of a release build over form A's catalogue, with the entry at this place of the level list open, in the panel, laid out.</summary>
        private ScreenHost ShowEntry(int index)
        {
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(index);
            var host = new ScreenHost(navigator, BuildKind.Release);
            rootVisualElement.Add(host);
            Settle();
            return host;
        }

        /// <summary>Presses the vehicle's tile on the Example, holds the press past a long press, and lets go.</summary>
        private void HoldPress(ScreenHost host, int piece) => HoldPress(host, piece, ExampleVehicles);

        /// <summary>Presses the vehicle's tile on a level with this many vehicles, holds the press past a long press, and lets go.</summary>
        private void HoldPress(ScreenHost host, int piece, int vehicles)
        {
            VisualElement tile = TileOf(host, piece, vehicles);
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
            simulate.Click(ButtonIn(root, text));
            Settle();
        }

        /// <summary>The shown button under the root that reads the text.</summary>
        private static Button ButtonIn(VisualElement root, string text)
        {
            foreach (Button button in ShownElements.OfType<Button>(root))
            {
                if (button.text == text)
                {
                    return button;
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

        /// <summary>The tile of the vehicle on the Example: the tile layer holds one for each of its vehicles, in PieceId order.</summary>
        private static VisualElement TileOf(ScreenHost host, int piece) => TileOf(host, piece, ExampleVehicles);

        /// <summary>The tile of the vehicle on a level with this many vehicles: the tile layer holds one for each, in PieceId order.</summary>
        private static VisualElement TileOf(ScreenHost host, int piece, int vehicles)
        {
            List<VisualElement> tiles = host.Query(className: StyleNames.Tile).ToList();
            Assert.That(tiles.Count, Is.EqualTo(vehicles), "the tiles the tile layer holds, one for each vehicle");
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
