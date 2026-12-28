using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// Drives the user's design (Covered Lot v2) in a test panel as a player does: a piece is slid out toward its nose or
    /// tapped, a plate is clicked, and the screens settle: the panel updates and every motion of the screen host's clocks
    /// plays out, so a test reads the screen as it stands once the lot has stopped moving. A piece is driven through the
    /// stage's scripted presses (a pointer no device has), or, with the Pointer helpers, through the panel's own pointer
    /// events, which pick the piece, and which it holds until they let go.
    /// </summary>
    internal static class DesignDriver
    {
        /// <summary>Lets every motion play out: ten seconds of the clocks, a quarter of a second at a time, with panel updates between.</summary>
        public static void Settle(PanelSimulator simulate, ScreenHost host)
        {
            for (int step = 0; step < 40; step++)
            {
                host.Advance(250f);
                simulate.FrameUpdate();
            }
        }

        /// <summary>
        /// Lets the slip of a test ad come to its place: its sentence breaks into its lines only once it is laid out, which moves
        /// its plate. The seconds to the ad's reward are longer.
        /// </summary>
        public static void LayTheAdOut(PanelSimulator simulate)
        {
            for (int frame = 0; frame < 3; frame++)
            {
                simulate.FrameUpdate();
            }
        }

        /// <summary>Slides the piece out toward its nose, as far as a slide arms, and lets it go.</summary>
        public static void Slide(PanelSimulator simulate, ScreenHost host, int piece)
        {
            host.Play.Scene.ScriptSlide(new PieceId((byte)piece));
            Settle(simulate, host);
        }

        /// <summary>Slides each piece out in turn.</summary>
        public static void SlideAll(PanelSimulator simulate, ScreenHost host, params int[] pieces)
        {
            foreach (int piece in pieces)
            {
                Slide(simulate, host, piece);
            }
        }

        /// <summary>Taps the piece: a press and a release where it stands, as a quick touch is.</summary>
        public static void Tap(PanelSimulator simulate, ScreenHost host, int piece)
        {
            host.Play.Scene.ScriptDown(new PieceId((byte)piece));
            host.Play.Scene.ScriptUp();
            Settle(simulate, host);
        }

        /// <summary>Presses the piece and holds it past the long press, then lets it go.</summary>
        public static void Hold(PanelSimulator simulate, ScreenHost host, int piece)
        {
            host.Play.Scene.ScriptDown(new PieceId((byte)piece));
            for (int step = 0; step < 12; step++)
            {
                simulate.FrameUpdate(0.05);
            }

            host.Play.Scene.ScriptUp();
            Settle(simulate, host);
        }

        /// <summary>
        /// Taps the piece through the panel's own pointer events, as a finger does: a pointer pressed at the piece's centre,
        /// which must pick the piece, and let go there, the piece holding the pointer between.
        /// </summary>
        public static void PointerTap(PanelSimulator simulate, ScreenHost host, int piece)
        {
            Vector2 centre = PickedCentre(simulate, host, piece);
            simulate.MouseDown(centre);
            simulate.MouseUp(centre);
            Settle(simulate, host);
        }

        /// <summary>Presses the piece through the panel's pointer events and holds it past the long press, frames of 50 ms, then lets it go.</summary>
        public static void PointerHold(PanelSimulator simulate, ScreenHost host, int piece)
        {
            Vector2 centre = PickedCentre(simulate, host, piece);
            simulate.MouseDown(centre);
            for (int step = 0; step < 12; step++)
            {
                simulate.FrameUpdate(0.05);
            }

            simulate.MouseUp(centre);
            Settle(simulate, host);
        }

        /// <summary>Slides the piece out through the panel's pointer events: pressed at its centre, dragged 40 units toward its nose, let go.</summary>
        public static void PointerSlide(PanelSimulator simulate, ScreenHost host, int piece)
        {
            Vector2 centre = PickedCentre(simulate, host, piece);
            Vector2 to = centre + (NoseOf(host, piece) * 40f);
            simulate.MouseDown(centre);
            simulate.MouseMove(centre, to);
            simulate.MouseUp(to);
            Settle(simulate, host);
        }

        /// <summary>The way the piece's nose points, in the panel's units, whose y grows down the screen.</summary>
        public static Vector2 NoseOf(ScreenHost host, int piece) => FacingOf(host, piece) switch
        {
            Facing.North => new Vector2(0f, -1f),
            Facing.South => new Vector2(0f, 1f),
            Facing.East => new Vector2(1f, 0f),
            _ => new Vector2(-1f, 0f),
        };

        /// <summary>The centre of the piece, which a pointer there must pick: the piece itself or what it holds, nothing over it.</summary>
        public static Vector2 PickedCentre(PanelSimulator simulate, ScreenHost host, int piece)
        {
            PieceFigure figure = TileOf(host, piece);
            Vector2 centre = figure.worldBound.center;
            VisualElement? picked = figure.panel.Pick(centre);
            Assert.That(picked is not null && (picked == figure || figure.Contains(picked)), Is.True,
                "whether a pointer at piece " + piece.ToString(System.Globalization.CultureInfo.InvariantCulture) + "'s centre picks it: it picks "
                + (picked is null ? "nothing" : picked.GetType().Name + " " + string.Join(" ", picked.GetClasses())));
            return centre;
        }

        /// <summary>The way the level in play has the piece face.</summary>
        private static Facing FacingOf(ScreenHost host, int piece) =>
            host.Navigator.Screen is AppScreen.Playing playing
                ? playing.Session.Entry.Level.VehicleOf(new PieceId((byte)piece)).Facing
                : throw new AssertionException("No level is in play.");

        /// <summary>Clicks the shown plate of the class at this place, as a player does.</summary>
        public static void Click(PanelSimulator simulate, ScreenHost host, VisualElement within, string className, int place = 0)
        {
            List<PlateButton> plates = Plates(within, className);
            Assert.That(plates.Count, Is.GreaterThan(place), "the shown plates of " + className + " to click");
            simulate.Click(plates[place]);
            Settle(simulate, host);
        }

        /// <summary>The shown plates of the class, in the order of the tree.</summary>
        public static List<PlateButton> Plates(VisualElement within, string className) =>
            within.Query<PlateButton>(className: className).ToList().Where(ShownElements.IsShown).ToList();

        /// <summary>The one shown plate whose own label reads the text: a plate's label is its ButtonLabel, "NEXT LEVEL".</summary>
        public static PlateButton PlateReading(VisualElement within, string label)
        {
            var plates = new List<PlateButton>();
            foreach (Label shown in within.Query<Label>(className: StyleNames.ButtonLabel).ToList())
            {
                if (ShownElements.IsShown(shown) && shown.text == label && shown.GetFirstAncestorOfType<PlateButton>() is { } plate)
                {
                    plates.Add(plate);
                }
            }

            Assert.That(plates.Count, Is.EqualTo(1), "the shown plates that read " + label);
            return plates[0];
        }

        /// <summary>The leave card that shows (P12 item 6): Home shows it over a level the player can still give up.</summary>
        public static PlateButton LeaveCard(ScreenHost host)
        {
            List<PlateButton> cards = Plates(host.Play, StyleNames.LeaveCard);
            Assert.That(cards.Count, Is.EqualTo(1), "the leave cards shown");
            return cards[0];
        }

        /// <summary>Clicks the one shown plate that reads the text, as a player does.</summary>
        public static void ClickReading(PanelSimulator simulate, ScreenHost host, VisualElement within, string label)
        {
            simulate.Click(PlateReading(within, label));
            Settle(simulate, host);
        }

        /// <summary>The settings' shown row under this heading, as several rows say OFF and ON.</summary>
        public static VisualElement SettingRow(ScreenHost host, string heading)
        {
            List<string> headings = Texts(host.SettingsView, StyleNames.SettingHead);
            Assert.That(headings, Has.Member(heading), "the settings' headings");

            return host.SettingsView.Query(className: StyleNames.SettingRow).ToList().Where(ShownElements.IsShown).ElementAt(headings.IndexOf(heading));
        }

        /// <summary>
        /// The shown texts of the labels and paragraphs of the class, in the order of the tree: a paragraph's text whole,
        /// however its lines break (<see cref="Lines"/> reads them).
        /// </summary>
        public static List<string> Texts(VisualElement within, string className) =>
            within.Query(className: className).ToList().Where(ShownElements.IsShown)
                .SelectMany(element => element switch
                {
                    Label label => new[] { label.text },
                    Paragraph paragraph => new[] { paragraph.Text },
                    _ => System.Array.Empty<string>(),
                })
                .ToList();

        /// <summary>The lines of the shown paragraph of the class, as it is set now.</summary>
        public static List<string> Lines(VisualElement within, string className, int place = 0) =>
            within.Query<Paragraph>(className: className).ToList().Where(ShownElements.IsShown).ElementAt(place)
                .Query<Label>(className: StyleNames.Line).ToList().Select(line => line.text).ToList();

        /// <summary>
        /// What each shown row of the tags says after its badge, as a player reads it: its runs' words in order, a run that
        /// ends in a space (its cl-tag-space margin) followed by one, "not R".
        /// </summary>
        public static List<string> TagLines(VisualElement within) =>
            within.Query(className: StyleNames.TagRow).ToList().Where(ShownElements.IsShown)
                .Select(row => string.Concat(row.Query(className: StyleNames.TagRun).ToList()
                    .Select(run => run.Q<Label>().text + (run.ClassListContains(StyleNames.TagSpace) ? " " : string.Empty))))
                .ToList();

        /// <summary>The pieces in the lot that a player can touch, by their ids.</summary>
        public static List<int> Tiles(ScreenHost host) =>
            host.Play.Scene.Query<PieceFigure>(className: StyleNames.Tile).ToList()
                .Where(figure => figure.Id.HasValue)
                .Select(figure => figure.Id.TryGet(out PieceId id) ? (int)id.Value : -1)
                .OrderBy(id => id)
                .ToList();

        /// <summary>The figure of a piece in the lot.</summary>
        public static PieceFigure TileOf(ScreenHost host, int piece)
        {
            foreach (PieceFigure figure in host.Play.Scene.Query<PieceFigure>(className: StyleNames.Tile).ToList())
            {
                if (figure.Id.TryGet(out PieceId id) && id.Value == piece)
                {
                    return figure;
                }
            }

            throw new AssertionException("No piece " + piece.ToString(System.Globalization.CultureInfo.InvariantCulture) + " stands in the lot.");
        }

        /// <summary>The toast shown now, or nothing.</summary>
        public static string Toast(ScreenHost host)
        {
            Toast toast = host.Play.Q<Toast>();
            return toast is not null && toast.IsShown ? toast.Text : string.Empty;
        }

        /// <summary>Whether an element of the class shows.</summary>
        public static bool Shows(VisualElement within, string className) =>
            within.Query(className: className).ToList().Any(ShownElements.IsShown);

        /// <summary>
        /// The shown labels whose box is narrower than their words need, each with both widths: a plate that shrinks to fit
        /// its row squeezes its words past its edges, while its box still lies inside the row. A label drawn smaller to fit
        /// its place needs that much less, and a box may lack what the display's pixels round off it. STILL COVERED hangs out of
        /// its box by design, as its own test has it.
        /// </summary>
        public static List<string> SqueezedLabels(VisualElement within) =>
            within.Query<Label>().ToList().Where(label => ShownElements.IsShown(label) && !HangsOutOfItsBox(label))
                .Select(label => (Label: label, Needs: WidthAsDrawn(label)))
                .Where(each => each.Label.contentRect.width < each.Needs - Mathf.Max(0.5f, 1.01f / each.Label.scaledPixelsPerPoint))
                .Select(each => each.Label.text + " has " + Units(each.Label.contentRect.width) + " units of the " + Units(each.Needs) + " it needs")
                .ToList();

        /// <summary>How wide the label's words are on one line, in its font, size and spacing.</summary>
        public static float WidthOfWords(Label label) =>
            label.MeasureTextSize(label.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;

        /// <summary>How wide the label's words are drawn: on one line, at the label's own scale.</summary>
        public static float WidthAsDrawn(Label label) => WidthOfWords(label) * label.resolvedStyle.scale.value.x;

        private static bool HangsOutOfItsBox(Label label) =>
            label.GetFirstAncestorOfType<Paragraph>() is { } paragraph && paragraph.ClassListContains(StyleNames.LedgerCaption);

        private static string Units(float width) => width.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
