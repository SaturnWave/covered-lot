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
        private readonly Backdrop _backdrop = new(Drawing.Light.High);

        /// <param name="ink">The design's colours.</param>
        /// <param name="className">The page's own class, under which the sheet lays it out.</param>
        protected PaperPage(Ink ink, string className)
        {
            Ink = ink;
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
            Reprint();
        }

        /// <summary>Keeps the page inside the display's safe area; its ground stays full-bleed.</summary>
        public void Pad(SafeInsets insets)
        {
            Padding = ColumnPadding.ForTicket(insets);
            PadColumn();
            Repad(insets);
        }

        public void InkResolved() => _backdrop.Paint(Ink);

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
