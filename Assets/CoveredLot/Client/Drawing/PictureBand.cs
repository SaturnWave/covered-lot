using System;
using UnityEngine;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// A band of the rows of a picture that is made pixel by pixel: where its pixels lie among what they show, and where a
    /// texture holds their bytes, four a pixel, from the bottom row up.
    /// </summary>
    internal readonly struct PictureBand
    {
        /// <param name="topLeft">The top-left corner of the picture's first pixel.</param>
        /// <param name="unitsPerPixel">The units across and down one pixel.</param>
        /// <param name="pixels">How many pixels the whole picture has across and down.</param>
        /// <param name="start">The band's first row, counted from the picture's top.</param>
        /// <param name="end">The row after its last one.</param>
        public PictureBand(Vector2 topLeft, Vector2 unitsPerPixel, Vector2Int pixels, int start, int end)
        {
            TopLeft = topLeft;
            UnitsPerPixel = unitsPerPixel;
            Pixels = pixels;
            Start = start;
            End = end;
        }

        public Vector2 TopLeft { get; }

        public Vector2 UnitsPerPixel { get; }

        public Vector2Int Pixels { get; }

        public int Start { get; }

        public int End { get; }

        /// <summary>The byte of the picture where a pixel's four begin.</summary>
        public int ByteOf(int row, int column) => (((Pixels.y - 1 - row) * Pixels.x) + column) * 4;

        /// <summary>Lays a colour over the pixel at this byte by the share of the pixel it covers, as the screen blends a shape's edge.</summary>
        public static void Lay(Span<byte> picture, int at, Color32 colour, float share)
        {
            if (share <= 0f)
            {
                return;
            }

            if (share >= 1f)
            {
                picture[at] = colour.r;
                picture[at + 1] = colour.g;
                picture[at + 2] = colour.b;
                return;
            }

            picture[at] = Mix(picture[at], colour.r, share);
            picture[at + 1] = Mix(picture[at + 1], colour.g, share);
            picture[at + 2] = Mix(picture[at + 2], colour.b, share);
        }

        private static byte Mix(byte under, byte over, float share) => (byte)Mathf.RoundToInt(under + ((over - under) * share));
    }
}
