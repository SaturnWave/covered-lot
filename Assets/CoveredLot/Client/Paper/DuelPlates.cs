using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>The red plate that starts a duel, laid over the foot of the rating's ticket: its word over what a duel is.</summary>
    public sealed class DuelStartPlate : PlateButton
    {
        private readonly Label _word = Classed.Label(StyleNames.DuelStartWord, PickingMode.Ignore);

        private DuelStartPlate(int chamfer, int depth, string under, Action pressed)
            : base(chamfer, depth, pressed)
        {
            AddToClassList(StyleNames.DuelStart);
            AddToClassList(StyleNames.Press6);
            SetTone(PlateTone.Accent);
            Face.Add(_word);
            Face.Add(PaperText.Print(StyleNames.DuelStartUnder, under));
        }

        /// <summary>"START A DUEL", or what it says instead while the server is asked.</summary>
        public string Word
        {
            get => _word.text;
            set => _word.text = value;
        }

        /// <summary>The plate as large as the window has it.</summary>
        public static DuelStartPlate In(WindowShape window, string under, Action pressed) =>
            window.Ticket is TicketForm.Square or TicketForm.Wide
                ? new DuelStartPlate(chamfer: 12, depth: 8, under, pressed)
                : new DuelStartPlate(chamfer: 10, depth: 7, under, pressed);
    }

    /// <summary>
    /// The three small plates under it: to a friend's duel, to a friend's code and to the rating board. One that has to wait
    /// for the try that is open is dull.
    /// </summary>
    internal static class DuelWayPlates
    {
        /// <summary>An icon's stroke on its 24-unit square, as the design's SVG gives it.</summary>
        private const float IconStrokeWidth = 2.3f;

        /// <param name="go">Goes where the pressed plate leads.</param>
        public static VisualElement In(WindowShape window, DuelsPicture duels, Action<DuelWay> go)
        {
            VisualElement ways = Classed.Element(StyleNames.DuelWays, PickingMode.Ignore);
            foreach (DuelWayPicture way in duels.Ways)
            {
                PlateButton plate = PlateIn(window, () => go(way.Way));
                plate.AddToClassList(StyleNames.DuelWay);
                plate.SetTone(PlateTone.Dark);
                plate.Face.Add(new IconFigure(way.Icon, IconSizeIn(window), IconStrokeWidth, IconStroke.Round));
                plate.Face.Add(PaperText.Lines(StyleNames.DuelWayWords, new[] { way.Top, way.Bottom }));
                plate.IsDull = !way.IsOpen;
                ways.Add(plate);
            }

            return ways;
        }

        /// <summary>The plate as large as the window has it; an inner screen held sideways has the square windows' at .86 of its size.</summary>
        private static PlateButton PlateIn(WindowShape window, Action pressed)
        {
            bool isLarge = window.Ticket is TicketForm.Square or TicketForm.Wide;
            PlateButton plate = window.FoldsAcrossTheMiddle ? new PlateButton(chamfer: 8, depth: 5, pressed)
                : isLarge ? new PlateButton(chamfer: 9, depth: 6, pressed)
                : new PlateButton(chamfer: 7, depth: 5, pressed);
            plate.AddToClassList(StyleNames.Press4);
            return plate;
        }

        private static float IconSizeIn(WindowShape window) =>
            window.FoldsAcrossTheMiddle ? 27.5f
            : window.Ticket is TicketForm.Square or TicketForm.Wide ? 32f
            : 23f;
    }
}
