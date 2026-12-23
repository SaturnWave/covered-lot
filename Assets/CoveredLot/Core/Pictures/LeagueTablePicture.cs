using System.Collections.Generic;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>A member's row in a league table, any but the player's own.</summary>
    public sealed class LeagueRowPicture
    {
        internal LeagueRowPicture(LeagueRow row, LeagueKind kind)
        {
            Place = Copy.LeagueNumber(row.Place.Value);
            Sign = SignOf(row);
            Name = Copy.NameOf(row.Badge.Name);
            Tag = PlaceTagPicture.Of(row.Tag, kind);
            Points = Copy.LeagueNumber(row.Points.Value);
        }

        /// <summary>"5"</summary>
        public string Place { get; }

        /// <summary>The sign beside the name; None when the member stands none there.</summary>
        public Option<Icon> Sign { get; }

        /// <summary>"Copper Finch"</summary>
        public string Name { get; }

        /// <summary>The tag they won in the period before; None when they had no place there.</summary>
        public Option<PlaceTagPicture> Tag { get; }

        /// <summary>"11"</summary>
        public string Points { get; }

        internal static Option<Icon> SignOf(LeagueRow row) =>
            row.Badge.Sign.TryGet(out PlayerSign sign) ? Option.Some(Icons.Of(sign)) : Option.None<Icon>();
    }

    /// <summary>The player's own row, on the red plate that lies across the sheet.</summary>
    public sealed class LeagueYouPicture
    {
        internal LeagueYouPicture(LeagueRow row, int size, LeagueKind kind)
        {
            Sign = LeagueRowPicture.SignOf(row);
            Tag = PlaceTagPicture.Of(row.Tag, kind);
            Place = new PlacePicture(row.Place, size);
            Points = Copy.LeagueNumber(row.Points.Value);
            PointsWord = Copy.PointsWord(row.Points);
        }

        public string You { get; } = Copy.DailyYou;

        public Option<Icon> Sign { get; }

        public Option<PlaceTagPicture> Tag { get; }

        public PlacePicture Place { get; }

        /// <summary>"11"</summary>
        public string Points { get; }

        /// <summary>"POINTS"</summary>
        public string PointsWord { get; }
    }

    /// <summary>
    /// A page of the table's sheet: the rows between two tears, which may be none beside the player's plate. The tag of the
    /// band that ends with it hangs on the tear at its foot; None where the plate lies across the sheet, or where a wide
    /// window's sheet is torn into two columns.
    /// </summary>
    public sealed class LeaguePagePicture
    {
        internal LeaguePagePicture(ReadOnlyArray<LeagueRowPicture> rows, Option<PlaceTagPicture> tag)
        {
            Rows = rows;
            Tag = tag;
        }

        public ReadOnlyArray<LeagueRowPicture> Rows { get; }

        public Option<PlaceTagPicture> Tag { get; }
    }

    /// <summary>
    /// A sheet of the table: its pages over the player's plate, the plate, and its pages under it. A sheet without the
    /// player's row has all its pages over a plate that is not there.
    /// </summary>
    public sealed class LeagueSheetPicture
    {
        internal LeagueSheetPicture(ReadOnlyArray<LeaguePagePicture> above, Option<LeagueYouPicture> you, ReadOnlyArray<LeaguePagePicture> below)
        {
            Above = above;
            You = you;
            Below = below;
        }

        /// <summary>The pages over the plate; the last one runs on under it.</summary>
        public ReadOnlyArray<LeaguePagePicture> Above { get; }

        /// <summary>The player's plate; None on a wide window's column that does not hold their row.</summary>
        public Option<LeagueYouPicture> You { get; }

        /// <summary>The pages under the plate; the first one comes out from under it.</summary>
        public ReadOnlyArray<LeaguePagePicture> Below { get; }
    }

    /// <summary>
    /// A league table as its page draws it: the members' rows on a sheet that is torn where a band ends, with the band's tag
    /// on the tear, and the player's own row on a plate across it. A wide window tears the sheet once more and lays it out as
    /// two columns.
    /// </summary>
    public sealed class LeagueTablePicture
    {
        /// <summary>A row's height on a wide window, and what a tear adds to a column: the padding on its two sides.</summary>
        private const int WideRow = 37;

        private const int WideTear = 26;

        /// <summary>The height a wide window's first column has for rows and tears: the design's fifteen rows with two tears between them.</summary>
        private const int WideColumn = (15 * WideRow) + (2 * WideTear);

        internal LeagueTablePicture(LeagueTable.Standings table, LeagueKind kind)
        {
            ReadOnlyArray<LeagueRow> rows = table.Rows;
            int split = RowsOfTheFirstColumn(rows);
            You = new LeagueYouPicture(OwnOf(rows), rows.Count, kind);
            Whole = SheetOf(rows, kind, 0, rows.Count);
            Columns = split == rows.Count
                ? ReadOnlyArray.Of(Whole)
                : ReadOnlyArray.Of(SheetOf(rows, kind, 0, split), SheetOf(rows, kind, split, rows.Count));
        }

        public LeagueYouPicture You { get; }

        /// <summary>The table on one sheet.</summary>
        public LeagueSheetPicture Whole { get; }

        /// <summary>The table on a wide window: two sheets side by side, or one when its rows are few.</summary>
        public ReadOnlyArray<LeagueSheetPicture> Columns { get; }

        private static LeagueRow OwnOf(ReadOnlyArray<LeagueRow> rows)
        {
            foreach (LeagueRow row in rows)
            {
                if (row.IsYou)
                {
                    return row;
                }
            }

            throw new System.InvalidOperationException("A table has a row of the player's own: its reader makes sure.");
        }

        /// <summary>The rows from one index up to another, on a sheet of their own.</summary>
        private static LeagueSheetPicture SheetOf(ReadOnlyArray<LeagueRow> rows, LeagueKind kind, int from, int to)
        {
            var above = new List<LeaguePagePicture>();
            var below = new List<LeaguePagePicture>();
            var page = new List<LeagueRowPicture>();
            Option<LeagueYouPicture> you = Option.None<LeagueYouPicture>();
            List<LeaguePagePicture> pages = above;
            bool isOpen = false;
            for (int index = from; index < to; index++)
            {
                LeagueRow row = rows[index];
                isOpen = true;
                if (row.IsYou)
                {
                    pages.Add(PageOf(page, Option.None<PlaceTagPicture>()));
                    you = Option.Some(new LeagueYouPicture(row, rows.Count, kind));
                    pages = below;
                }
                else
                {
                    page.Add(new LeagueRowPicture(row, kind));
                }

                if (EndsABand(rows, index))
                {
                    pages.Add(PageOf(page, Option.Some(PlaceTagPicture.Of(LeagueRules.BandOf(row.Place), kind))));
                    isOpen = false;
                }
            }

            if (isOpen)
            {
                pages.Add(PageOf(page, Option.None<PlaceTagPicture>()));
            }

            return new LeagueSheetPicture(ReadOnlyArray.CopyOf(above), you, ReadOnlyArray.CopyOf(below));
        }

        /// <summary>A page of the rows gathered so far, which are taken from the list.</summary>
        private static LeaguePagePicture PageOf(List<LeagueRowPicture> gathered, Option<PlaceTagPicture> tag)
        {
            var page = new LeaguePagePicture(ReadOnlyArray.CopyOf(gathered), tag);
            gathered.Clear();
            return page;
        }

        /// <summary>Whether the next row's place is in a later band, or there is no next row.</summary>
        private static bool EndsABand(ReadOnlyArray<LeagueRow> rows, int index) =>
            index == rows.Count - 1 || LeagueRules.BandOf(rows[index + 1].Place) != LeagueRules.BandOf(rows[index].Place);

        /// <summary>How many rows a wide window's first column has the height for, all of them when the table is short.</summary>
        private static int RowsOfTheFirstColumn(ReadOnlyArray<LeagueRow> rows)
        {
            int height = 0;
            for (int index = 0; index < rows.Count; index++)
            {
                height += WideRow;
                if (height > WideColumn)
                {
                    return index;
                }

                height += EndsABand(rows, index) ? WideTear : 0;
            }

            return rows.Count;
        }
    }
}
