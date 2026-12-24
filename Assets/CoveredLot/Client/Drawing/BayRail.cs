using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The rail the bays are sunk in, as the prototype draws it: as large as the play screen has it, or as the stats do. Every
    /// measure that grows with the bays is the caller's.
    /// </summary>
    internal static class BayRail
    {
        /// <summary>The rail's shadow, its front face and its top.</summary>
        /// <param name="top">Where its top lies.</param>
        /// <param name="face">How high the face under it is.</param>
        public static void DrawRail(Painter2D painter, Rect top, float face, Ink ink)
        {
            Shapes.FillRect(painter, top.x + 3f, top.y + face + 8f, top.width - 6f, top.height, ink.Shadow35);
            Shapes.FillRect(painter, top.x, top.y + 4f, top.width, top.height + face - 4f, ink.RailFace);
            Shapes.FillRect(painter, top.x, top.y, top.width, top.height, ink.RailTop);
            Shapes.FillRect(painter, top.x, top.y, top.width, 2f, ink.RailRim);
        }

        /// <summary>A well in the rail, with the shade its upper edge throws into it.</summary>
        public static void DrawWell(Painter2D painter, Rect well, float shade, Ink ink)
        {
            Shapes.FillRect(painter, well.x, well.y, well.width, well.height, ink.Well);
            Shapes.FillRect(painter, well.x, well.y, well.width, shade, ink.WellShade);
            Shapes.FillRect(painter, well.x, well.yMax - 1.5f, well.width, 1.5f, ink.WellLip);
        }
    }
}
