using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Stage
{
    /// <summary>
    /// The mark for a tag that speaks of the first piece in a covered one's way (the prototype's drawLinks): a line from the covered
    /// piece's front cell to that piece, with a sign on a white disc that says the same colour, struck through for another one.
    /// </summary>
    internal static class AheadLink
    {
        /// <param name="from">The middle of the covered piece's front cell, where the disc lies.</param>
        /// <param name="to">The middle of the cell the line ends at.</param>
        /// <param name="radius">The disc's.</param>
        /// <param name="unit">The size of a unit of the play stage's mark, in the panel's units.</param>
        public static void Draw(Painter2D painter, Ink ink, Vector2 from, Vector2 to, float radius, float unit, bool isSame)
        {
            Line(painter, from, to, ink.White, 6f * unit);
            Line(painter, from, to, ink.Ink900, 2f * unit);
            float side = 9f * unit;
            Shapes.FillRect(painter, to.x - (side / 2f), to.y - (side / 2f), side, side, ink.Ink900);
            Shapes.StrokeRect(painter, to.x - (side / 2f), to.y - (side / 2f), side, side, ink.White, 1.5f * unit);
            Shapes.FillCircle(painter, from, radius, ink.White);
            painter.strokeColor = ink.Ink900;
            painter.lineWidth = 2f * unit;
            painter.BeginPath();
            Shapes.Circle(painter, from, radius);
            painter.Stroke();
            float bar = radius * 0.5f;
            float gap = radius * 0.2f;
            float weight = Mathf.Max(1.6f * unit, radius * 0.16f);
            Line(painter, from + new Vector2(-bar, -gap), from + new Vector2(bar, -gap), ink.Ink900, weight);
            Line(painter, from + new Vector2(-bar, gap), from + new Vector2(bar, gap), ink.Ink900, weight);
            if (!isSame)
            {
                Line(painter, from + new Vector2(bar * 0.45f, -bar * 0.95f), from + new Vector2(-bar * 0.45f, bar * 0.95f), ink.Ink900, weight);
            }
        }

        private static void Line(Painter2D painter, Vector2 a, Vector2 b, Color colour, float width)
        {
            painter.strokeColor = colour;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Butt;
            painter.BeginPath();
            painter.MoveTo(a);
            painter.LineTo(b);
            painter.Stroke();
        }
    }
}
