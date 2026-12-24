using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>How a cloth's hem is sewn, in cells: the width of its thread, how long a stitch is, and how far it is from one to the next.</summary>
    internal readonly struct HemStitch
    {
        /// <remarks>Every measure is named where it is given, as three sizes side by side would swap unseen.</remarks>
        private HemStitch(float thread, float length, float pitch)
        {
            Thread = thread;
            Share = length / pitch;
            Pitch = pitch;
        }

        /// <summary>The hem of a tarp over one piece.</summary>
        public static HemStitch OverAPiece => new(thread: 0.019f, length: 0.06f, pitch: 0.11f);

        /// <summary>The hem of one over a whole lot.</summary>
        public static HemStitch OverALot => new(thread: 0.03f, length: 0.1f, pitch: 0.18f);

        public float Thread { get; }

        /// <summary>The part of the way from one stitch to the next that a stitch fills.</summary>
        public float Share { get; }

        public float Pitch { get; }
    }

    /// <summary>Draws a tarp, and a piece under it, from shapes given in cells (<see cref="CellPlace"/>).</summary>
    internal static class CellCloth
    {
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
        public static void StitchHem(Painter2D painter, Ink ink, CellPlace place, Vector2[] hem, HemStitch stitched)
        {
            painter.strokeColor = ink.TarpStitch;
            painter.lineWidth = stitched.Thread * place.Cell;
            painter.lineCap = LineCap.Butt;
            painter.lineJoin = LineJoin.Miter;
            painter.BeginPath();
            painter.MoveTo(place.At(hem[0]));
            for (int corner = 1; corner < hem.Length; corner++)
            {
                Vector2 from = place.At(hem[corner - 1]);
                Vector2 to = place.At(hem[corner]);
                int stitches = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(hem[corner - 1], hem[corner]) / stitched.Pitch));
                float half = stitched.Share / 2f / stitches;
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
