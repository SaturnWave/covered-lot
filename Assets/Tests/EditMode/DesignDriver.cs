using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// Drives the user's design (Covered Lot v2) in a test panel as a player does: a piece is slid out toward its nose or
    /// tapped, a plate is clicked, and the screens settle: the panel updates and every motion of the screen host's clocks
    /// plays out, so a test reads the screen as it stands once the lot has stopped moving.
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

        /// <summary>Clicks the one shown plate that reads the text, as a player does.</summary>
        public static void ClickReading(PanelSimulator simulate, ScreenHost host, VisualElement within, string label)
        {
            simulate.Click(PlateReading(within, label));
            Settle(simulate, host);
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
    }
}
