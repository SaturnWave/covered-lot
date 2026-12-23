using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// A page printed on paper (Q199, docs/design-q198/pick): the dark ground, and over it the column that holds the page
    /// inside the display's safe area. Each size of the tickets has a print of its own, so the page is printed anew when the
    /// window calls for another.
    /// </summary>
    public abstract class PaperPage : VisualElement
    {
        private readonly Backdrop _backdrop;
        private SafeInsets _insets;

        /// <param name="ink">The design's colours.</param>
        /// <param name="className">The page's own class, under which the sheet lays it out.</param>
        /// <param name="light">Where the light on the ground falls: from over a page of paper, or on a lot that is played there.</param>
        protected PaperPage(Ink ink, string className, Drawing.Light light = Drawing.Light.High)
        {
            Ink = ink;
            _backdrop = new Backdrop(light);
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.PaperPage);
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            Add(_backdrop);
            Add(Column);
            PaperSize.SetOn(this, Window.Ticket);
            PadColumn();
        }

        protected Ink Ink { get; }

        /// <summary>The page's column, as wide as the window, with <see cref="Padding"/> inside it.</summary>
        protected VisualElement Column { get; } = Classed.Element(StyleNames.Column, PickingMode.Ignore);

        /// <summary>The window the page is printed for.</summary>
        protected WindowShape Window { get; private set; } = WindowShape.PhoneUpright;

        protected ColumnPadding Padding { get; private set; } = ColumnPadding.ForTicket(default);

        /// <summary>Lays the page out for the window, and prints it anew when that calls for another print.</summary>
        public void Shape(WindowShape shape)
        {
            if (shape.Matches(Window))
            {
                return;
            }

            Window = shape;
            PaperSize.SetOn(this, shape.Ticket);
            EnableInClassList(StyleNames.FoldAcross, shape.FoldsAcrossTheMiddle);
            Pad(_insets);
            Reprint();
        }

        /// <summary>Keeps the page inside the display's safe area; its ground stays full-bleed.</summary>
        public void Pad(SafeInsets insets)
        {
            _insets = insets;
            Padding = PaddingIn(Window, insets);
            PadColumn();
            Repad(insets);
        }

        public void InkResolved() => _backdrop.Paint(Ink);

        /// <summary>
        /// Android's Back on the page (<see cref="ScreenHost.Back"/>): puts away what lies over it, as the plate that changes
        /// nothing there does, and with nothing over it goes the page's way back.
        /// </summary>
        internal abstract void Back();

        /// <summary>The column's padding in this window with these insets inside it: the tickets', the same in every window, but on a page that is no ticket.</summary>
        protected virtual ColumnPadding PaddingIn(WindowShape window, SafeInsets insets) => ColumnPadding.ForTicket(insets);

        /// <summary>Prints what the page shows anew, for <see cref="Window"/>; a page that shows nothing yet prints nothing.</summary>
        protected abstract void Reprint();

        /// <summary>Fits what lies outside the column to these insets and the column's new <see cref="Padding"/>; on most pages nothing does.</summary>
        protected virtual void Repad(SafeInsets insets)
        {
        }

        private void PadColumn()
        {
            Column.style.paddingTop = Padding.Top.Value;
            Column.style.paddingLeft = Padding.Left.Value;
            Column.style.paddingBottom = Padding.Bottom.Value;
            Column.style.paddingRight = Padding.Right.Value;
        }
    }
}
