using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// What every big tarp has, whatever its shape (docs/design-q198/pick/b.js): the stitches of its hem, its eyelets, and the
    /// light along the line it is turned or lifted at. Their measures are given in the tarp's unit.
    /// </summary>
    internal static class ClothDetails
    {
        /// <summary>How much farther than the cloth's corners its hem's are cut, as a share of how far in the hem lies.</summary>
        public const float HemCut = 0.42f;

        /// <summary>Stitches a hem along these points, from the first to the last.</summary>
        public static void Stitch(Painter2D painter, Ink ink, Vector2[] hem, float unit)
        {
            painter.strokeColor = ink.TarpStitch;
            painter.lineWidth = 1.5f * unit;
            painter.lineCap = LineCap.Butt;
            Shapes.StrokeDashedRun(painter, hem, hem.Length, 5f * unit, 4f * unit);
        }

        public static void DrawEyelet(Painter2D painter, Ink ink, Vector2 middle, float unit)
        {
            Shapes.FillCircle(painter, middle + new Vector2(0f, unit), 5.2f * unit, ink.TarpSide);
            Shapes.FillCircle(painter, middle, 5f * unit, ink.EyeletRim);
            Shapes.FillCircle(painter, middle, 2.5f * unit, ink.EyeletHole);
        }

        /// <summary>Lights the line these points make, from the first to the last.</summary>
        public static void LightEdge(Painter2D painter, Ink ink, Vector2[] edge, float width)
        {
            painter.strokeColor = ink.TarpTurn;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Butt;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            painter.MoveTo(edge[0]);
            for (int index = 1; index < edge.Length; index++)
            {
                painter.LineTo(edge[index]);
            }

            painter.Stroke();
        }

        /// <summary>
        /// Sets the outline of what shows of a cloth's side under its near edge, this far down: the edge's points, and the same
        /// ones lower, back to the first. It takes twice as many points as the edge has.
        /// </summary>
        public static void SideUnder(Vector2[] into, Vector2[] edge, float depth)
        {
            for (int index = 0; index < edge.Length; index++)
            {
                into[index] = edge[index];
                into[into.Length - 1 - index] = edge[index] + new Vector2(0f, depth);
            }
        }
    }
}
