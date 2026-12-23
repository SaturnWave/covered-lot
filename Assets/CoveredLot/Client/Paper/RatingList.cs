using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// What scrolls of the rating board (docs/design-q198/pick/board.html): sheets under one another, which run off the
    /// window's foot. On a phone or a tall window whose list has the player's own row, their plate waits at the window's foot
    /// on a strip of blank sheet while that row lies below it.
    /// </summary>
    public sealed class RatingList : VisualElement
    {
        /// <summary>How far past the list its shadow is seen where the player's part of the board stands at its right.</summary>
        private const float ShadowReach = 48f;

        /// <summary>The least of the blank strip that shows over the plate on it.</summary>
        private const float StripOverThePlate = 15f;

        /// <summary>
        /// How far the strip reaches over the last row above it. Both are rounded to the display's pixels, each by itself, and a
        /// line of the row under the strip would show between them.
        /// </summary>
        private const float StripOverTheRow = 0.5f;

        private readonly Ink _ink;
        private readonly PageScroll _scroll;
        private readonly VisualElement _strip = Classed.Element(StyleNames.BoardStrip, PickingMode.Ignore);

        /// <summary>The place at the window's foot where the player's plate waits.</summary>
        private readonly VisualElement _waiting = Classed.Element(StyleNames.BoardWaiting, PickingMode.Ignore);

        /// <summary>The sheet with the player's own row, while their plate may have to wait for it.</summary>
        private Option<RatingSheet> _whole;

        public RatingList(Ink ink)
        {
            _ink = ink;
            _scroll = new PageScroll(ShowWhetherThePlateWaits);
            AddToClassList(StyleNames.BoardList);
            pickingMode = PickingMode.Ignore;
            Add(_scroll);
            Add(_waiting);
            RegisterCallback<GeometryChangedEvent>(_ => FitTheWaitingPlate());
        }

        /// <summary>The sheets, from the page's head.</summary>
        public ReadOnlyArray<RatingSheet> Sheets { get; private set; } = ReadOnlyArray.Empty<RatingSheet>();

        /// <summary>The plate that waits at the window's foot, there while the whole list lies on the page.</summary>
        public Option<RatingYouPlate> WaitingPlate { get; private set; }

        /// <summary>Shows these sheets under one another. The page stays where it was scrolled to.</summary>
        public void Show(params RatingSheet[] sheets)
        {
            _whole = Option.None<RatingSheet>();
            WaitingPlate = Option.None<RatingYouPlate>();
            _waiting.Clear();
            _scroll.Page.Clear();
            Sheets = ReadOnlyArray.CopyOf(sheets);
            foreach (RatingSheet sheet in sheets)
            {
                _scroll.Page.Add(sheet);
            }

            ShowWhetherThePlateWaits();
        }

        /// <summary>Shows the whole list, with the player's row in it, on one sheet that runs down to the page's foot.</summary>
        public void ShowWhole(RatingListPicture list, string heading, WindowShape window)
        {
            RatingSheet whole = RatingSheet.FromTheHead(_ink, list, heading, window);
            whole.AddToClassList(StyleNames.BoardSheetFilling);
            whole.RegisterCallback<GeometryChangedEvent>(_ => FitTheWaitingPlate());
            Show(whole);
            if (list.You.TryGet(out RatingYouPicture? you))
            {
                _whole = Option.Some(whole);
                LetAPlateWait(RatingYouPlate.In(window, you));
            }
        }

        public void ScrollToTheTop() => _scroll.ScrollToTheTop();

        /// <summary>
        /// Lets the sheets run on to the window's foot and their shadows and the player's wider plate show beside them: the
        /// page reaches past its place by the column's own padding, and on a square window further to the right, where it runs
        /// on behind the player's part of the board.
        /// </summary>
        public void Reach(ColumnPadding padding, WindowShape window) =>
            _scroll.Reach(
                padding.Left.Value,
                right: window.Ticket == TicketForm.Square ? ShadowReach : padding.Right.Value,
                foot: padding.Bottom.Value);

        private void LetAPlateWait(RatingYouPlate plate)
        {
            VisualElement holes = Classed.Element(StyleNames.BoardStripHoles, PickingMode.Ignore);
            SprocketHoles.Punch(_ink, holes);
            WaitingPlate = Option.Some(plate);
            _waiting.Add(_strip);
            _waiting.Add(holes);
            _waiting.Add(plate);
        }

        /// <summary>
        /// Has the strip begin, while the page stands at its top, where a row of the list ends and between two of its holes, so
        /// that it cuts neither.
        /// </summary>
        private void FitTheWaitingPlate()
        {
            if (_whole.TryGet(out RatingSheet? whole) && _waiting.layout.height > 0f)
            {
                float plate = _waiting.layout.yMin;
                float strip = SprocketHoles.LastLineClearOfHoles(plate - StripOverThePlate);
                _strip.style.top = strip - StripOverTheRow - plate;
                whole.EndARowAt(strip);
            }

            ShowWhetherThePlateWaits();
        }

        /// <summary>Shows the waiting plate while the player's own row lies lower than it; once that comes up, the row's own plate takes its place.</summary>
        private void ShowWhetherThePlateWaits()
        {
            bool waits = _whole.TryGet(out RatingSheet? whole) && whole.You.TryGet(out RatingYouPlate? own)
                && own.worldBound.yMin > _waiting.worldBound.yMin;
            _waiting.style.visibility = waits ? Visibility.Visible : Visibility.Hidden;
        }
    }
}
