using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A piece of the rating board's list on a continuous sheet (docs/design-q198/pick/board.html): cut at its head, or torn
    /// there off what stood over it, and torn at its foot where the list goes on. The player's own row is a red plate laid
    /// across the sheet, wider than the paper, which runs on under it.
    /// </summary>
    public sealed class RatingSheet : VisualElement
    {
        private readonly Ink _ink;
        private readonly TicketPaper _paper;
        private readonly List<VisualElement> _rows = new();

        /// <summary>Where the rows and the plate lie while the rows have the height the sheet of styles gives them; None before the first layout.</summary>
        private Option<PrintedRows> _printed;

        private RatingSheet(Ink ink, PaperEdge head, PaperEdge foot)
        {
            _ink = ink;
            AddToClassList(StyleNames.BoardSheet);
            pickingMode = PickingMode.Ignore;
            _paper = new TicketPaper(ink, PaperCut.Sheet, StyleNames.BoardPaper) { Head = head, Foot = foot };
            Add(_paper);
        }

        /// <summary>The player's plate, on the sheet that has their row.</summary>
        public Option<RatingYouPlate> You { get; private set; }

        /// <summary>The other players' rows, from the first.</summary>
        public IReadOnlyList<VisualElement> Rows => _rows;

        /// <summary>The piece the list begins with, under its heading.</summary>
        public static RatingSheet FromTheHead(Ink ink, RatingListPicture list, string heading, WindowShape window) =>
            WithAList(ink, list, window, PaperEdge.Cut, RatingPrint.Heading(heading));

        /// <summary>A piece from further down the list, torn off what stands over it there.</summary>
        public static RatingSheet TornOff(Ink ink, RatingListPicture list, WindowShape window) => WithAList(ink, list, window, PaperEdge.Torn);

        /// <summary>The strip around the player, torn out of the list far under the board's top.</summary>
        public static RatingSheet Around(Ink ink, RatingBoardBodyPicture.UnderTheTop board, WindowShape window) => WithAList(
            ink,
            board.Around,
            window,
            PaperEdge.Torn,
            RatingPrint.Heading(board.AroundHeading),
            PaperText.Print(StyleNames.BoardNoPlace, board.NoPlace));

        /// <summary>The piece the list begins with as a wide window has it: its columns side by side on the one sheet.</summary>
        public static RatingSheet InColumns(Ink ink, ReadOnlyArray<RatingListPicture> columns, string heading)
        {
            bool goesOn = columns[columns.Count - 1].GoesOn;
            var sheet = new RatingSheet(ink, PaperEdge.Cut, FootOf(goesOn));
            VisualElement page = Classed.Element(StyleNames.BoardColumns, PickingMode.Ignore);
            for (int index = 0; index < columns.Count; index++)
            {
                // The other columns' rows begin as low as the first one's, under no heading of their own.
                VisualElement column = sheet.PartOf(columns[index].Above, RatingPrint.Heading(index == 0 ? heading : string.Empty));
                column.AddToClassList(StyleNames.BoardPartFirst);
                column.AddToClassList(StyleNames.BoardPartLast);
                column.EnableInClassList(StyleNames.BoardPartTorn, goesOn);
                page.Add(column);
            }

            sheet.MakeOf(page);
            return sheet;
        }

        /// <summary>The sheet while the board is asked for: its heading alone, on paper that runs off the window's foot.</summary>
        public static RatingSheet Blank(Ink ink, string heading)
        {
            var sheet = new RatingSheet(ink, PaperEdge.Cut, PaperEdge.Square);
            sheet.AddToClassList(StyleNames.BoardSheetFilling);
            sheet.AddToClassList(StyleNames.BoardSheetBlank);
            VisualElement part = sheet.PartOf(ReadOnlyArray.Empty<RatingRowPicture>(), RatingPrint.Heading(heading));
            part.AddToClassList(StyleNames.BoardPartFirst);
            part.AddToClassList(StyleNames.BoardPartLast);
            sheet.MakeOf(part);
            return sheet;
        }

        /// <summary>Prints a large line under what the sheet's one part holds.</summary>
        public void AddWord(string line) => _paper[0].Add(PaperText.Fitted(StyleNames.BoardWord, line));

        /// <summary>
        /// Makes the rows a little higher, so that one ends at this height on the sheet, where the strip begins on which the
        /// player's plate waits, rather than run on under it cut in two. When their own row lies over it, no plate waits, and
        /// the rows keep their height.
        /// </summary>
        public void EndARowAt(float strip)
        {
            if (_rows.Count == 0 || !You.TryGet(out RatingYouPlate? you) || !(_rows[0].layout.height > 0f))
            {
                return;
            }

            if (!_printed.TryGet(out PrintedRows? printed))
            {
                printed = new PrintedRows(OnTheSheet(_rows[0]), OnTheSheet(you).yMin);
                _printed = Option.Some(printed);
            }

            float height = printed.HeightToEndAt(strip);
            foreach (VisualElement row in _rows)
            {
                row.style.height = height;
            }
        }

        private static RatingSheet WithAList(Ink ink, RatingListPicture list, WindowShape window, PaperEdge head, params VisualElement[] print)
        {
            var sheet = new RatingSheet(ink, head, FootOf(list.GoesOn));
            VisualElement part = sheet.PartOf(list.Above, print);
            part.AddToClassList(head == PaperEdge.Torn ? StyleNames.BoardPartAfterTear : StyleNames.BoardPartFirst);
            VisualElement last = part;
            if (list.You.TryGet(out RatingYouPicture? you))
            {
                last = sheet.PartOf(list.Below);
                part.AddToClassList(StyleNames.BoardPartOver);
                last.AddToClassList(StyleNames.BoardPartUnder);
                RatingYouPlate plate = RatingYouPlate.In(window, you);
                last.Add(plate);
                sheet.You = Option.Some(plate);
            }

            last.AddToClassList(StyleNames.BoardPartLast);
            last.EnableInClassList(StyleNames.BoardPartTorn, list.GoesOn);
            if (last == part)
            {
                sheet.MakeOf(part);
            }
            else
            {
                sheet.MakeOf(part, last);
            }

            return sheet;
        }

        private static PaperEdge FootOf(bool goesOn) => goesOn ? PaperEdge.Torn : PaperEdge.Cut;

        /// <summary>A part of the sheet, its edges punched: this print, and the rows under it.</summary>
        private VisualElement PartOf(ReadOnlyArray<RatingRowPicture> rows, params VisualElement[] print)
        {
            VisualElement part = Classed.Element(StyleNames.BoardPart, PickingMode.Ignore);
            SprocketHoles.Punch(_ink, part);
            foreach (VisualElement element in print)
            {
                part.Add(element);
            }

            foreach (VisualElement row in RatingPrint.RowsOf(rows))
            {
                part.Add(row);
                _rows.Add(row);
            }

            return part;
        }

        private void MakeOf(params VisualElement[] parts)
        {
            foreach (VisualElement part in parts)
            {
                _paper.Add(part);
            }

            _paper.MakeOf(parts);
        }

        /// <summary>Where an element of one of the parts lies on the sheet.</summary>
        private static Rect OnTheSheet(VisualElement element)
        {
            Rect place = element.layout;
            place.position += element.parent.layout.position;
            return place;
        }

        /// <summary>The rows as the sheet of styles prints them: where the first one lies, and the head of the player's plate.</summary>
        private sealed class PrintedRows
        {
            private readonly Rect _first;
            private readonly float _plate;

            public PrintedRows(Rect first, float plate)
            {
                _first = first;
                _plate = plate;
            }

            /// <summary>The height at which the rows from the first one on, as many as there is room for, end at this line; their own when the plate lies over it.</summary>
            public float HeightToEndAt(float line)
            {
                float room = line - _first.yMin;
                int rows = Whole.Floor(room / _first.height);
                return rows > 0 && _plate > line ? room / rows : _first.height;
            }
        }
    }
}
