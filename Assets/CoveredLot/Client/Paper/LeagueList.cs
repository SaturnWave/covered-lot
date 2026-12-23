using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The league's table on a sheet that runs off the window's foot and scrolls (docs/design-q198/pick/league.html). On a
    /// wide window the sheet is torn in two and lies as two columns, which scroll together until the shorter one has ended.
    /// On a phone or a tall window the player's plate waits at the window's foot, on a strip of blank sheet, while their own
    /// row lies below it.
    /// </summary>
    public sealed class LeagueList : VisualElement
    {
        /// <summary>How far to the left of the sheet its shadow is seen where the player's own ticket stands there.</summary>
        private const float ShadowReach = 48f;

        /// <summary>The room under the sheet's foot for the last band's tag, where it hangs there.</summary>
        private const float HungTagRoom = 14f;

        private readonly Ink _ink;
        private readonly Action _chooseSign;
        private readonly ScrollView _scroll = new(ScrollViewMode.Vertical);
        private readonly VisualElement _sheets = Classed.Element(StyleNames.LeagueSheets, PickingMode.Ignore);

        /// <summary>The place at the window's foot where the player's plate waits.</summary>
        private readonly VisualElement _waiting = Classed.Element(StyleNames.LeagueWaiting, PickingMode.Ignore);

        /// <summary>The one sheet of a phone or a tall window; None on the others.</summary>
        private Option<LeagueSheet> _alone;

        /// <param name="chooseSign">What a press on the player's plate does.</param>
        public LeagueList(Ink ink, Action chooseSign)
        {
            _ink = ink;
            _chooseSign = chooseSign;
            AddToClassList(StyleNames.LeagueTable);
            pickingMode = PickingMode.Ignore;
            _scroll.AddToClassList(StyleNames.LeagueScroll);
            _scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _scroll.verticalScroller.valueChanged += _ =>
            {
                HoldTheShorterColumn();
                ShowWhetherThePlateWaits();
            };
            _scroll.Add(_sheets);
            _waiting.style.visibility = Visibility.Hidden;
            Add(_scroll);
            Add(_waiting);
            RegisterCallback<GeometryChangedEvent>(_ => FitTheWaitingPlate());
        }

        /// <summary>The sheets the table lies on: one, or a wide window's two.</summary>
        public ReadOnlyArray<LeagueSheet> Sheets { get; private set; } = ReadOnlyArray.Empty<LeagueSheet>();

        /// <summary>The plate that waits at the window's foot, there on a phone or a tall window.</summary>
        public Option<LeagueYouPlate> WaitingPlate { get; private set; }

        /// <summary>Prints this table for the window. The list stays where it was scrolled to.</summary>
        public void Show(LeaguePicture league, LeagueTablePicture table, WindowShape window)
        {
            _sheets.Clear();
            _waiting.Clear();
            _alone = Option.None<LeagueSheet>();
            WaitingPlate = Option.None<LeagueYouPlate>();
            switch (window.Ticket)
            {
                case TicketForm.Square:
                    Sheets = ReadOnlyArray.Of(BesideATicket(table.Whole, window, PaperEdge.Cut, PaperEdge.Cut));
                    break;
                case TicketForm.Wide:
                    Sheets = ColumnsOf(table, window);
                    break;
                default:
                    var alone = LeagueSheet.Alone(_ink, league, table.Whole, window, _chooseSign);
                    alone.RegisterCallback<GeometryChangedEvent>(_ => FitTheWaitingPlate());
                    _alone = Option.Some(alone);
                    Sheets = ReadOnlyArray.Of(alone);
                    LetAPlateWait(table.You, window);
                    break;
            }

            foreach (LeagueSheet sheet in Sheets)
            {
                sheet.RegisterCallback<GeometryChangedEvent>(_ => HoldTheShorterColumn());
                _sheets.Add(sheet);
            }
        }

        public void ScrollToTheTop() => _scroll.scrollOffset = Vector2.zero;

        /// <summary>
        /// Lets the scrolled sheet run on to the window's foot and its shadow and its wider plate show beside it: the list
        /// reaches past its place by the column's own padding, and on a square or a wide window further to the left.
        /// </summary>
        public void Reach(ColumnPadding padding, WindowShape window)
        {
            bool standsBesideATicket = window.Ticket is TicketForm.Square or TicketForm.Wide;
            float left = standsBesideATicket ? ShadowReach : padding.Left.Value;
            float right = padding.Right.Value;
            float foot = padding.Bottom.Value;
            _scroll.style.left = -left;
            _scroll.style.right = -right;
            _scroll.style.bottom = -foot;
            _scroll.contentContainer.style.paddingLeft = left;
            _scroll.contentContainer.style.paddingRight = right;
            _scroll.contentContainer.style.paddingBottom = foot + (standsBesideATicket ? HungTagRoom : 0f);
        }

        /// <summary>The table's one or two columns on a wide window, the sheet torn between them.</summary>
        private ReadOnlyArray<LeagueSheet> ColumnsOf(LeagueTablePicture table, WindowShape window)
        {
            if (table.Columns.Count == 1)
            {
                return ReadOnlyArray.Of(BesideATicket(table.Columns[0], window, PaperEdge.Cut, PaperEdge.Cut));
            }

            LeagueSheet rest = BesideATicket(table.Columns[1], window, PaperEdge.Torn, PaperEdge.Cut);
            rest.AddToClassList(StyleNames.LeagueSheetRest);
            return ReadOnlyArray.Of(BesideATicket(table.Columns[0], window, PaperEdge.Cut, PaperEdge.Torn), rest);
        }

        private LeagueSheet BesideATicket(LeagueSheetPicture table, WindowShape window, PaperEdge head, PaperEdge foot) =>
            LeagueSheet.BesideATicket(_ink, table, window, _chooseSign, head, foot);

        /// <summary>
        /// Keeps the shorter of a wide window's two columns where it stands once its foot has come up to the window's, rather
        /// than let it leave the window while the longer one runs on: a month's second column is five times the first.
        /// </summary>
        private void HoldTheShorterColumn()
        {
            if (Sheets.Count < 2)
            {
                return;
            }

            LeagueSheet shorter = Sheets[0].layout.yMax < Sheets[1].layout.yMax ? Sheets[0] : Sheets[1];
            float window = _scroll.contentViewport.layout.height - _scroll.contentContainer.resolvedStyle.paddingBottom;
            if (shorter.layout.height > 0f && window > 0f)
            {
                float toItsFoot = Mathf.Max(0f, shorter.layout.yMax - window);
                shorter.style.translate = new Translate(0f, Mathf.Max(0f, _scroll.scrollOffset.y - toItsFoot));
            }
        }

        private void LetAPlateWait(LeagueYouPicture you, WindowShape window)
        {
            VisualElement strip = Classed.Element(StyleNames.LeagueStrip, PickingMode.Ignore);
            SprocketHoles.Punch(_ink, strip);
            LeagueYouPlate plate = LeagueYouPlate.In(window, you, _chooseSign);
            WaitingPlate = Option.Some(plate);
            _waiting.Add(strip);
            _waiting.Add(plate);
        }

        private void FitTheWaitingPlate()
        {
            if (_alone.TryGet(out LeagueSheet? sheet) && _waiting.layout.height > 0f)
            {
                sheet.EndARowOver(_waiting.layout.yMin);
            }

            ShowWhetherThePlateWaits();
        }

        /// <summary>Shows the waiting plate while the player's own row lies lower than it; once that comes up, the row's own plate takes its place.</summary>
        private void ShowWhetherThePlateWaits()
        {
            bool waits = _alone.TryGet(out LeagueSheet? sheet) && sheet.You.TryGet(out LeagueYouPlate? own)
                && own.worldBound.yMin > _waiting.worldBound.yMin;
            _waiting.style.visibility = waits ? Visibility.Visible : Visibility.Hidden;
        }
    }
}
