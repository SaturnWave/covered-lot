namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// A rectangle in panel units inside an element, with its origin at the element's top-left corner, as UI Toolkit places
    /// an absolutely positioned child: its left, its top and its size. The lot's and the rail's geometry make them, and the
    /// screens make them from the bands they measure.
    /// </summary>
    public readonly struct PanelRect
    {
        public PanelRect(HorizontalPanelUnits x, VerticalPanelUnits y, PanelSize size)
        {
            X = x;
            Y = y;
            Size = size;
        }

        /// <summary>The distance of the rectangle's left edge from the element's left edge.</summary>
        public HorizontalPanelUnits X { get; }

        /// <summary>The distance of the rectangle's top edge from the element's top edge.</summary>
        public VerticalPanelUnits Y { get; }

        public PanelSize Size { get; }
    }
}
