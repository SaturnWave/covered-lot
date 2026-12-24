using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>Draws the tarp over one piece, and the piece under it, from shapes given in cells (<see cref="CellPlace"/>).</summary>
    internal static class CellCloth
    {
        /// <summary>The width of a hem's thread, how far apart its stitches are, and the part of that a stitch fills.</summary>
        private const float Thread = 0.019f;
        private const float StitchPitch = 0.11f;
        private const float StitchShare = 0.06f / StitchPitch;

        /// <param name="moved">How far from its place, in cells.</param>
        public static void Fill(MeshGenerationContext context, CellPlace place, Vector2[] shape, Vector2 moved, Color colour)
        {
            Vector2[] points = place.Of(shape);
            Shapes.FillPolygon(context, points, points.Length, moved * place.Cell, colour);
        }

        /// <summary>
        /// Sews a hem along these points so that a stitch turns each of its corners ("hemline" in the drawing): every run between
        /// two of them has a whole number of stitches, with half a one at each of its ends.
        /// </summary>
        public static void StitchHem(Painter2D painter, Ink ink, CellPlace place, Vector2[] hem)
        {
            painter.strokeColor = ink.TarpStitch;
            painter.lineWidth = Thread * place.Cell;
            painter.lineCap = LineCap.Butt;
            painter.lineJoin = LineJoin.Miter;
            painter.BeginPath();
            painter.MoveTo(place.At(hem[0]));
            for (int corner = 1; corner < hem.Length; corner++)
            {
                Vector2 from = place.At(hem[corner - 1]);
                Vector2 to = place.At(hem[corner]);
                int stitches = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(hem[corner - 1], hem[corner]) / StitchPitch));
                float half = StitchShare / 2f / stitches;
                painter.LineTo(Vector2.Lerp(from, to, half));
                for (int stitch = 1; stitch < stitches; stitch++)
                {
                    float middle = (float)stitch / stitches;
                    painter.MoveTo(Vector2.Lerp(from, to, middle - half));
                    painter.LineTo(Vector2.Lerp(from, to, middle + half));
                }

                painter.MoveTo(Vector2.Lerp(from, to, 1f - half));
                painter.LineTo(to);
            }

            painter.Stroke();
        }

        public static Vector2[] Moved(Vector2[] shape, Vector2 by)
        {
            var moved = new Vector2[shape.Length];
            for (int point = 0; point < shape.Length; point++)
            {
                moved[point] = shape[point] + by;
            }

            return moved;
        }
    }
}
