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
    /// A continuous sheet with a league's table on it (docs/design-q198/pick/league.html, "table"). Its pages are torn where a
    /// band ends, and the band's tag hangs on the tear. The player's own row is a plate laid across the sheet, wider than the
    /// paper: one page runs on under it and the next one comes out. On a phone or a tall window, where the player has no
    /// ticket of their own beside it, the sheet begins with the period's days and ends with the tags to win.
    /// </summary>
    public sealed class LeagueSheet : VisualElement
    {
        private const float RowSign = 18f;
        private const float RowTag = 19f;

        /// <summary>The height of a tag that hangs on a tear.</summary>
        private const float HungTag = 26f;

        /// <summary>How many figures of a place a row prints at their full size.</summary>
        private const int FiguresOfFullSize = 2;

        /// <summary>The clear paper between the last row seen and a plate that waits under it.</summary>
        private const float ClearPaper = 12f;

        private readonly Ink _ink;
        private readonly WindowShape _window;
        private readonly Action _chooseSign;
        private readonly TicketPaper _paper;
        private readonly List<VisualElement> _parts = new();
        private readonly List<VisualElement> _rows = new();

        /// <summary>The tag of the band that ended with the last page so far, which hangs on the tear at its foot.</summary>
        private Option<PlaceTagPicture> _hanging;

        /// <summary>Where everything lies while the head part is only as high as its print; None before the first layout.</summary>
        private Option<OwnLayout> _own;

        private LeagueSheet(Ink ink, WindowShape window, Action chooseSign, PaperEdge head, PaperEdge foot)
        {
            _ink = ink;
            _window = window;
            _chooseSign = chooseSign;
            AddToClassList(StyleNames.LeagueSheet);
            pickingMode = PickingMode.Ignore;
            _paper = new TicketPaper(ink, PaperCut.Sheet, StyleNames.LeaguePaper) { Head = head, Foot = foot };
            Add(_paper);
        }

        /// <summary>The part with the period's days, on the sheet that has one.</summary>
        public Option<VisualElement> Head { get; private set; }

        /// <summary>The player's plate, on the sheet that has their row.</summary>
        public Option<LeagueYouPlate> You { get; private set; }

        /// <summary>The other members' rows, from the first.</summary>
        public IReadOnlyList<VisualElement> Rows => _rows;

        /// <summary>The whole table on the one sheet of a phone or a tall window.</summary>
        public static LeagueSheet Alone(Ink ink, LeaguePicture league, LeagueSheetPicture table, WindowShape window, Action chooseSign)
        {
            var sheet = new LeagueSheet(ink, window, chooseSign, PaperEdge.Cut, PaperEdge.Cut);
            sheet.Head = Option.Some(sheet.AddPart(StyleNames.LeagueHead, LeaguePrint.HeadOfASheet(ink, league)));
            sheet.AddTable(table);
            sheet.AddPart(StyleNames.LeagueFoot, LeaguePrint.TagsToWin(league, window));
            sheet._paper.MakeOf(sheet._parts.ToArray());
            return sheet;
        }

        /// <summary>A part of the table, or all of it, on a sheet beside the player's own ticket, with its ends cut or torn.</summary>
        public static LeagueSheet BesideATicket(
            Ink ink, LeagueSheetPicture table, WindowShape window, Action chooseSign, PaperEdge head, PaperEdge foot)
        {
            var sheet = new LeagueSheet(ink, window, chooseSign, head, foot);
            sheet.AddTable(table);
            sheet._parts[0].AddToClassList(head == PaperEdge.Torn ? StyleNames.LeaguePageAfterTear : StyleNames.LeaguePageFirst);
            sheet._parts[sheet._parts.Count - 1].AddToClassList(foot == PaperEdge.Torn ? StyleNames.LeaguePageTorn : StyleNames.LeaguePageLast);
            sheet.HangTheLastTag();
            sheet._paper.MakeOf(sheet._parts.ToArray());
            return sheet;
        }

        /// <summary>
        /// Gives the head part the room that makes a row end just over this height on the sheet, where the player's plate waits
        /// in place of their own row, rather than run on under the plate cut in two. When their own row lies above it, no plate
        /// waits, and the part keeps the height of its print.
        /// </summary>
        public void EndARowOver(float waitingPlate)
        {
            if (!Head.TryGet(out VisualElement? head) || !You.TryGet(out LeagueYouPlate? you) || !(head.layout.height > 0f))
            {
                return;
            }

            if (!_own.TryGet(out OwnLayout? own))
            {
                own = new OwnLayout(head.layout.height, OnTheSheet(you).yMin, _rows.ConvertAll(row => OnTheSheet(row).yMax));
                _own = Option.Some(own);
            }

            head.style.minHeight = own.Head + (own.Plate > waitingPlate ? own.RoomOver(waitingPlate - ClearPaper) : 0f);
        }

        private void AddTable(LeagueSheetPicture table)
        {
            foreach (LeaguePagePicture page in table.Above)
            {
                AddPage(page);
            }

            if (!table.You.TryGet(out LeagueYouPicture? you))
            {
                return;
            }

            _parts[_parts.Count - 1].AddToClassList(StyleNames.LeaguePageOver);
            for (int index = 0; index < table.Below.Count; index++)
            {
                VisualElement page = AddPage(table.Below[index]);
                if (index == 0)
                {
                    LeagueYouPlate plate = LeagueYouPlate.In(_window, you, _chooseSign);
                    page.AddToClassList(StyleNames.LeaguePageUnder);
                    page.Add(plate);
                    You = Option.Some(plate);
                }
            }
        }

        /// <summary>A page of the table: its rows, every second one plain, beginning with a tinted one.</summary>
        private VisualElement AddPage(LeaguePagePicture page)
        {
            var rows = new VisualElement[page.Rows.Count];
            for (int index = 0; index < rows.Length; index++)
            {
                rows[index] = RowOf(page.Rows[index]);
                rows[index].EnableInClassList(StyleNames.LeagueRowTinted, index % 2 == 0);
                _rows.Add(rows[index]);
            }

            VisualElement part = AddPart(StyleNames.LeaguePage, rows);
            _hanging = page.Tag;
            return part;
        }

        /// <summary>A part of the sheet with this print, its edges punched unless it is blank, and on its tear the tag that hangs there.</summary>
        private VisualElement AddPart(string className, params VisualElement[] print)
        {
            VisualElement part = Classed.Element(className, PickingMode.Ignore);
            if (print.Length > 0)
            {
                SprocketHoles.Punch(_ink, part);
            }

            foreach (VisualElement element in print)
            {
                part.Add(element);
            }

            if (_hanging.TryGet(out PlaceTagPicture? tag))
            {
                part.Add(HungTagOf(tag, StyleNames.LeagueHung));
                _hanging = Option.None<PlaceTagPicture>();
            }

            _parts.Add(part);
            _paper.Add(part);
            return part;
        }

        /// <summary>The last band's tag, which hangs on the sheet's own foot, where no part comes after it.</summary>
        private void HangTheLastTag()
        {
            if (_hanging.TryGet(out PlaceTagPicture? tag))
            {
                _parts[_parts.Count - 1].Add(HungTagOf(tag, StyleNames.LeagueHungLast));
            }
        }

        /// <summary>Where an element of one of the parts lies on the sheet.</summary>
        private static Rect OnTheSheet(VisualElement element)
        {
            Rect place = element.layout;
            place.position += element.parent.layout.position;
            return place;
        }

        private static PlaceTag HungTagOf(PlaceTagPicture tag, string className)
        {
            var hung = new PlaceTag(tag, HungTag);
            hung.AddToClassList(className);
            return hung;
        }

        private static VisualElement RowOf(LeagueRowPicture row)
        {
            VisualElement element = Classed.Box(
                StyleNames.LeagueRow,
                PlaceOf(row),
                LeaguePrint.Sign(row.Sign, RowSign),
                LeaguePrint.Fitted(StyleNames.LeagueRowName, row.Name));
            if (row.Tag.TryGet(out PlaceTagPicture? tag))
            {
                element.Add(new PlaceTag(tag, RowTag));
            }

            element.Add(PaperText.Print(StyleNames.LeagueRowPoints, row.Points));
            return element;
        }

        /// <summary>The month's hundredth place has three figures, which are printed smaller to stay on the row's tint.</summary>
        private static Label PlaceOf(LeagueRowPicture row)
        {
            Label place = PaperText.Print(StyleNames.LeagueRowPlace, row.Place);
            place.EnableInClassList(StyleNames.LeagueRowPlaceLong, row.Place.Length > FiguresOfFullSize);
            return place;
        }

        /// <summary>The heights on a sheet whose head part is as high as its print: the part's own, the plate's head and each row's foot.</summary>
        private sealed class OwnLayout
        {
            private readonly List<float> _rowFeet;

            public OwnLayout(float head, float plate, List<float> rowFeet)
            {
                Head = head;
                Plate = plate;
                _rowFeet = rowFeet;
            }

            public float Head { get; }

            public float Plate { get; }

            /// <summary>What is left between this height and the last row that ends over it; nothing when none does.</summary>
            public float RoomOver(float height)
            {
                float left = 0f;
                foreach (float foot in _rowFeet)
                {
                    if (foot <= height)
                    {
                        left = height - foot;
                    }
                }

                return left;
            }
        }
    }
}
