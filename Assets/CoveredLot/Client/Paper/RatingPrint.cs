using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>What the rating board's papers print alike: the red line over a part of the list, and the list's rows.</summary>
    internal static class RatingPrint
    {
        private const float RowSign = 18f;

        /// <summary>How many figures of a place a row prints at their full size.</summary>
        private const int FiguresOfFullSize = 2;

        public static Label Heading(string text) => PaperText.Print(StyleNames.BoardHeading, text);

        /// <summary>The rows from the first, every second one plain, beginning with a tinted one.</summary>
        public static VisualElement[] RowsOf(ReadOnlyArray<RatingRowPicture> rows)
        {
            var printed = new VisualElement[rows.Count];
            for (int index = 0; index < printed.Length; index++)
            {
                printed[index] = RowOf(rows[index]);
                printed[index].EnableInClassList(StyleNames.BoardRowTinted, index % 2 == 0);
            }

            return printed;
        }

        private static VisualElement RowOf(RatingRowPicture row) => Classed.Box(
            StyleNames.BoardRow,
            PlaceOf(row.Place.Or(string.Empty)),
            LeaguePrint.Sign(row.Sign, RowSign),
            PaperText.Fitted(StyleNames.BoardName, row.Name),
            PaperText.Print(StyleNames.BoardRating, row.Rating));

        /// <summary>The place in its column, which stays empty under the board's top; the hundredth has three figures, which are printed smaller.</summary>
        private static Label PlaceOf(string place)
        {
            Label printed = PaperText.Print(StyleNames.BoardPlace, place);
            printed.EnableInClassList(StyleNames.BoardPlaceLong, place.Length > FiguresOfFullSize);
            return printed;
        }
    }
}
