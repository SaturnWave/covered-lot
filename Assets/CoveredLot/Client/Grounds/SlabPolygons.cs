using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>Gathers polygons of one tone while a pattern is worked out, each cut to the part of it that lies on the slab, or on a part of the slab.</summary>
    internal sealed class SlabPolygons
    {
        private readonly Rect _within;
        private readonly List<Vector2[]> _shapes = new();

        public SlabPolygons(Rect within) => _within = within;

        /// <summary>Those gathered so far, as a layer of the pattern.</summary>
        public PatternLayer.Polygons In(int tone) => new(tone, _shapes);

        public void Add(Vector2[] polygon) => Add(polygon, _within.yMax);

        /// <summary>Adds the part of the polygon that lies there and over this line.</summary>
        public void Add(Vector2[] polygon, float foot)
        {
            Vector2[] place = CornersOf(Rect.MinMaxRect(_within.xMin, _within.yMin, _within.xMax, Mathf.Min(_within.yMax, foot)));
            Vector2[] part = Shapes.ClipToConvex(polygon, place, place.Length);
            if (part.Length >= 3)
            {
                _shapes.Add(part);
            }
        }

        public void Add(Rect box) => Add(CornersOf(box));

        private static Vector2[] CornersOf(Rect box) => new[]
        {
            new Vector2(box.xMin, box.yMin), new Vector2(box.xMax, box.yMin), new Vector2(box.xMax, box.yMax), new Vector2(box.xMin, box.yMax),
        };
    }
}
