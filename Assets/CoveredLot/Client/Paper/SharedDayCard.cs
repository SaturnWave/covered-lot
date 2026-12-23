using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The picture SHARE sends of a day the first try solved (docs/design-q198/pick/share.html): the game's name over the
    /// day's ticket on the game's ground, with no window around it. It stands on no screen: the printer draws it into a
    /// picture (<see cref="CardPrinter"/>).
    /// </summary>
    public sealed class SharedDayCard : VisualElement
    {
        /// <summary>The picture's size in units, which the sheet gives the card.</summary>
        public const int Width = 360;
        public const int Height = 450;

        /// <param name="ink">The screens' colours, read from the sheet by now.</param>
        /// <param name="picture">What the card says.</param>
        public SharedDayCard(Ink ink, SharedDayPicture picture)
        {
            AddToClassList(StyleNames.Screen);
            AddToClassList(StyleNames.SharedDay);
            pickingMode = PickingMode.Ignore;
            var ground = new Backdrop(Light.High);
            ground.Paint(ink);
            Add(ground);
            Add(TitleOf(ink));
            Add(TicketOf(ink, picture));
        }

        /// <summary>COVERED beside the red LOT plate, as over the home screen.</summary>
        private static VisualElement TitleOf(Ink ink)
        {
            VisualElement title = Classed.Box(StyleNames.TitleRow, PaperText.Print(StyleNames.TitleCovered, Copy.TitleCovered), new LotPlate(ink));
            title.AddToClassList(StyleNames.SharedTitle);
            return title;
        }

        /// <summary>The day over what the win came to, two stubs of one paper, and the stamp across the day.</summary>
        private static VisualElement TicketOf(Ink ink, SharedDayPicture picture)
        {
            var number = new FittedLabel(StyleNames.SharedNumber);
            number.Show(picture.DayOfMonth);
            VisualElement date = Classed.Box(
                StyleNames.SharedDate,
                PaperText.Print(StyleNames.SharedName, picture.Name),
                number,
                PaperText.Print(StyleNames.SharedMonth, picture.Month));
            VisualElement result = Classed.Box(
                StyleNames.SharedResult,
                Classed.Box(StyleNames.SharedPair, PaperText.Figure(picture.Bays), PaperText.Caption(picture.BaysWord)),
                Classed.Box(StyleNames.SharedPair, PaperText.Caption(picture.ParWord), PaperText.Figure(picture.Par)));
            var paper = new TicketPaper(ink, PaperCut.Shared, StyleNames.SharedPaper);
            paper.Add(date);
            paper.Add(result);
            paper.MakeOf(date, result);
            VisualElement mark = Classed.Box(StyleNames.SharedMark, StampFigure.WithStars(picture.Stamp, picture.Stars));

            return Classed.Box(StyleNames.SharedTicket, paper, mark);
        }
    }
}
