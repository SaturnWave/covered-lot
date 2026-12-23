using CoveredLot.Client.Chrome;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The player's own row of the rating board: a red plate laid across the sheet, with their rating in large print
    /// (docs/design-q198/pick/board.html, "meplate"). It is there to be read, and takes no press.
    /// </summary>
    public sealed class RatingYouPlate : PlateButton
    {
        private RatingYouPlate(int chamfer, int depth, VisualElement print)
            : base(chamfer, depth, clicked: null)
        {
            AddToClassList(StyleNames.BoardYou);
            SetTone(PlateTone.Accent);
            Face.Add(print);
        }

        /// <summary>The player's plate as this window has it: low on a phone or a tall window, and twice as high on the larger ones.</summary>
        public static RatingYouPlate In(WindowShape window, RatingYouPicture you) => window.Ticket switch
        {
            TicketForm.Wide when you.Place.HasValue => new RatingYouPlate(chamfer: 14, depth: 9, PrintOf(you, sign: 42f, isInTheColumns: false)),
            TicketForm.Square or TicketForm.Wide => new RatingYouPlate(chamfer: 14, depth: 9, PrintOf(you, sign: 30f, isInTheColumns: false)),
            _ => new RatingYouPlate(chamfer: 10, depth: 7, PrintOf(you, sign: 22f, isInTheColumns: you.Place.HasValue)),
        };

        /// <param name="isInTheColumns">Whether the print stands in the list's own columns, where a sign's stays empty for a player without one.</param>
        private static VisualElement PrintOf(RatingYouPicture you, float sign, bool isInTheColumns)
        {
            VisualElement who = Classed.Element(StyleNames.BoardYouLine, PickingMode.Ignore);
            if (you.Place.TryGet(out string? place))
            {
                who.Add(PaperText.Print(StyleNames.BoardYouPlace, place));
            }

            if (you.Sign.HasValue || isInTheColumns)
            {
                who.Add(LeaguePrint.Sign(you.Sign, sign));
            }

            who.Add(PaperText.Print(StyleNames.BoardYouWord, you.You));
            VisualElement print = Classed.Box(StyleNames.BoardYouPrint, who, PaperText.Fitted(StyleNames.BoardYouRating, you.Rating));
            print.EnableInClassList(StyleNames.BoardYouPlaced, you.Place.HasValue);
            return print;
        }
    }
}
