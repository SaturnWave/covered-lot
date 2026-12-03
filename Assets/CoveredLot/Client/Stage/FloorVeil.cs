using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Stage
{
    /// <summary>
    /// The lot's floor laid again over the layers a lost level dims (the ghosts, the pillars and the pieces), so that they
    /// fade as the prototype's board fades under the fail card: as one layer over the floor, whose lines and dashes show
    /// through them by the share the fade takes away. Unity fades each shape of a faded element on its own, which lets a
    /// piece's top show through its dot, and mixing their colours toward the floor's keeps them opaque over its lines. The
    /// veil is a picture of the slab's top made pixel for pixel as <see cref="SlabFigure"/> draws it (the top, then the lines
    /// between the cells, then the dashes round the lot, each laid over a pixel by the share of the pixel it covers), shown
    /// at the share the fade takes away: over a shape of the layers under it, it mixes in the floor as the layer's opacity
    /// would; over the bare floor, it lays the floor on itself and changes nothing. It covers the slab's top under its rim
    /// and a unit in from its sides and its foot, where only the top, its lines and its dashes lie under what it fades, and
    /// there the screen's pixels it covers whole, so that each pixel of the picture is one of the screen's. The picture is
    /// made when a fade first draws it, and again when the lot or its pixels on the screen change.
    /// </summary>
    public sealed class FloorVeil : StageLayer
    {
        /// <summary>Half the width of the slab's painted lines and of its dashes.</summary>
        private const float HalfLine = 0.75f;

        /// <summary>How far, in pixels, an edge may stray past a pixel's edge and still be taken to lie on it.</summary>
        private const float Snap = 0.01f;

        private Option<LotGeometry> _geometry;
        private LotSize _size;
        private float _cover;
        private Texture2D? _picture;
        private RectInt _painted;
        private bool _stale = true;

        public FloorVeil(Ink ink)
            : base(ink)
        {
            RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
            RegisterCallback<DetachFromPanelEvent>(_ => Release());
        }

        /// <summary>The share of the floor laid over the layers under the veil: 0 shows them as they are, and a lost level lays 70%.</summary>
        public float Covers => _cover;

        /// <summary>Takes the lot the slab shows (<see cref="SlabFigure.Show"/>); the picture is made again when a fade next draws it.</summary>
        public void Show(LotGeometry geometry, LotSize size)
        {
            _geometry = Option.Some(geometry);
            _size = size;
            _stale = true;
            MarkDirtyRepaint();
        }

        /// <summary>Lays the floor over the layers under the veil at this share, from 0 to 1.</summary>
        public void Cover(float share)
        {
            float clamped = Mathf.Clamp01(share);
            if (Mathf.Approximately(clamped, _cover))
            {
                return;
            }

            _cover = clamped;
            MarkDirtyRepaint();
        }

        /// <summary>
        /// The floor's top over these pixels, as RGBA bytes from the bottom row up, as a texture holds them: each pixel the
        /// top's colour, then each line between the cells and each dash round the lot laid over it by the share of the pixel
        /// it covers, in the order the slab draws them.
        /// </summary>
        /// <param name="topLeft">The top-left corner of the first pixel, in the stage's units.</param>
        /// <param name="unitsPerPixel">The stage's units across and down one pixel.</param>
        /// <param name="pixels">How many pixels across and down.</param>
        internal byte[] Paint(Vector2 topLeft, Vector2 unitsPerPixel, Vector2Int pixels)
        {
            LotGeometry geometry = _geometry.TryGet(out LotGeometry? shown) ? shown : throw new InvalidOperationException("The veil has no lot to paint.");
            Rect lot = LotOf(geometry);
            float cell = geometry.Cell;
            Color32 top = Ink.SlabTop;
            Color32 line = Ink.SlabLine;
            int stride = pixels.x * 4;
            var picture = new byte[stride * pixels.y];

            // A pixel's share of an upright line is its column's share of the line's width by its row's share of the lot's
            // height, and the other way round for a level line: each column's shares are worked out once.
            var uprightAcross = new float[pixels.x];
            var levelAcross = new float[pixels.x];
            for (int column = 0; column < pixels.x; column++)
            {
                float x = topLeft.x + (column * unitsPerPixel.x);
                levelAcross[column] = Share(x, unitsPerPixel.x, lot.xMin, lot.xMax);
                for (int index = 1; index < _size.Width; index++)
                {
                    float at = lot.xMin + (index * cell);
                    uprightAcross[column] += Share(x, unitsPerPixel.x, at - HalfLine, at + HalfLine);
                }
            }

            for (int row = 0; row < pixels.y; row++)
            {
                float y = topLeft.y + (row * unitsPerPixel.y);
                float uprightDown = Share(y, unitsPerPixel.y, lot.yMin, lot.yMax);
                float levelDown = 0f;
                for (int index = 1; index < _size.Height; index++)
                {
                    float at = lot.yMin + (index * cell);
                    levelDown += Share(y, unitsPerPixel.y, at - HalfLine, at + HalfLine);
                }

                int start = (pixels.y - 1 - row) * stride;
                for (int column = 0; column < pixels.x; column++)
                {
                    int at = start + (column * 4);
                    picture[at] = top.r;
                    picture[at + 1] = top.g;
                    picture[at + 2] = top.b;
                    picture[at + 3] = byte.MaxValue;
                    Lay(picture, at, line, uprightAcross[column] * uprightDown);
                    Lay(picture, at, line, levelDown * levelAcross[column]);
                }
            }

            LayDashes(picture, lot, topLeft, unitsPerPixel, pixels);
            return picture;
        }

        protected override void Draw(Painter2D painter, MeshGenerationContext context)
        {
            if (_cover <= 0f || !_geometry.TryGet(out LotGeometry? geometry))
            {
                return;
            }

            // The area's pixels on the screen, those it covers whole.
            Rect area = AreaOf(geometry);
            float perUnit = scaledPixelsPerPoint;
            Vector2 from = this.LocalToWorld(area.min) * perUnit;
            Vector2 to = this.LocalToWorld(area.max) * perUnit;
            int left = Mathf.CeilToInt(from.x - Snap);
            int top = Mathf.CeilToInt(from.y - Snap);
            var pixels = new RectInt(left, top, Mathf.FloorToInt(to.x + Snap) - left, Mathf.FloorToInt(to.y + Snap) - top);
            if (pixels.width <= 0 || pixels.height <= 0)
            {
                return;
            }

            Vector2 topLeft = this.WorldToLocal(new Vector2(pixels.xMin, pixels.yMin) / perUnit);
            Vector2 bottomRight = this.WorldToLocal(new Vector2(pixels.xMax, pixels.yMax) / perUnit);
            Texture2D picture = _picture is { } made && !_stale && pixels.Equals(_painted) ? made : PaintPicture(pixels, topLeft, bottomRight);
            Color tint = Color.white;
            tint.a = _cover;
            MeshWriteData mesh = context.Allocate(4, 6, picture);
            Corner(mesh, topLeft, new Vector2(0f, 1f), tint);
            Corner(mesh, new Vector2(bottomRight.x, topLeft.y), new Vector2(1f, 1f), tint);
            Corner(mesh, bottomRight, new Vector2(1f, 0f), tint);
            Corner(mesh, new Vector2(topLeft.x, bottomRight.y), new Vector2(0f, 0f), tint);
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(1);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(3);
        }

        /// <summary>
        /// The slab's top under its 2-unit rim and a unit in from its sides and its foot (<see cref="SlabFigure"/>): where only
        /// the top, its lines and its dashes lie under the layers the veil fades.
        /// </summary>
        private static Rect AreaOf(LotGeometry geometry)
        {
            PanelRect slab = geometry.Slab;
            float x = slab.X.Value;
            float y = slab.Y.Value;
            return Rect.MinMaxRect(x + 1f, y + 2f, x + slab.Size.Width.Value - 1f, y + slab.Size.Height.Value - 1f);
        }

        /// <summary>The lot's cells, without the slab around them.</summary>
        private static Rect LotOf(LotGeometry geometry)
        {
            PanelRect lot = geometry.Lot;
            return new Rect(lot.X.Value, lot.Y.Value, lot.Size.Width.Value, lot.Size.Height.Value);
        }

        /// <summary>Paints the picture for these pixels of the screen, whose corners lie at these points of the stage, into the veil's one texture.</summary>
        private Texture2D PaintPicture(RectInt pixels, Vector2 topLeft, Vector2 bottomRight)
        {
            var size = new Vector2Int(pixels.width, pixels.height);
            var unitsPerPixel = new Vector2((bottomRight.x - topLeft.x) / size.x, (bottomRight.y - topLeft.y) / size.y);
            byte[] bytes = Paint(topLeft, unitsPerPixel, size);
            Texture2D picture = _picture ??= new Texture2D(size.x, size.y, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            if (picture.width != size.x || picture.height != size.y)
            {
                picture.Reinitialize(size.x, size.y);
            }

            picture.SetPixelData(bytes, 0);
            picture.Apply(false, false);
            _painted = pixels;
            _stale = false;
            return picture;
        }

        /// <summary>Frees the picture's texture when the veil leaves its panel; a fade draws it again when the veil is back.</summary>
        private void Release()
        {
            if (_picture == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(_picture);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(_picture);
            }

            _picture = null;
        }

        /// <summary>
        /// Lays the dashes round the lot over the picture as the slab strokes them (<see cref="Shapes.StrokeDashedPolygon"/>):
        /// each side's part of a dash a line 1.5 units wide cut square at its ends, the parts of a dash that turns a corner
        /// laid as one, so that where they overlap at the corner a pixel takes them once.
        /// </summary>
        private void LayDashes(byte[] picture, Rect lot, Vector2 topLeft, Vector2 unitsPerPixel, Vector2Int pixels)
        {
            Color32 dash = Ink.SlabDash;
            var corners = new[] { new Vector2(lot.xMin, lot.yMin), new Vector2(lot.xMax, lot.yMin), new Vector2(lot.xMax, lot.yMax), new Vector2(lot.xMin, lot.yMax) };
            var parts = new List<Rect>();
            foreach (Vector2[] run in Shapes.DashedSides(corners, 4, Vector2.zero, 6f, 5f))
            {
                parts.Clear();
                for (int index = 1; index < run.Length; index++)
                {
                    parts.Add(PartOf(run[index - 1], run[index]));
                }

                Rect bounds = parts[0];
                foreach (Rect part in parts)
                {
                    bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, part.xMin), Mathf.Min(bounds.yMin, part.yMin), Mathf.Max(bounds.xMax, part.xMax), Mathf.Max(bounds.yMax, part.yMax));
                }

                int firstColumn = Mathf.Max(0, Mathf.FloorToInt((bounds.xMin - topLeft.x) / unitsPerPixel.x));
                int lastColumn = Mathf.Min(pixels.x - 1, Mathf.CeilToInt((bounds.xMax - topLeft.x) / unitsPerPixel.x) - 1);
                int firstRow = Mathf.Max(0, Mathf.FloorToInt((bounds.yMin - topLeft.y) / unitsPerPixel.y));
                int lastRow = Mathf.Min(pixels.y - 1, Mathf.CeilToInt((bounds.yMax - topLeft.y) / unitsPerPixel.y) - 1);
                for (int row = firstRow; row <= lastRow; row++)
                {
                    var pixel = new Rect(0f, topLeft.y + (row * unitsPerPixel.y), unitsPerPixel.x, unitsPerPixel.y);
                    for (int column = firstColumn; column <= lastColumn; column++)
                    {
                        pixel.x = topLeft.x + (column * unitsPerPixel.x);
                        float covered = 0f;
                        for (int index = 0; index < parts.Count; index++)
                        {
                            covered += ShareOf(pixel, parts[index]);
                            if (index > 0)
                            {
                                covered -= ShareOf(pixel, Overlap(parts[index - 1], parts[index]));
                            }
                        }

                        Lay(picture, (((pixels.y - 1 - row) * pixels.x) + column) * 4, dash, covered);
                    }
                }
            }
        }

        /// <summary>A side's part of a dash, a line from one point to the next 1.5 units wide cut square at its ends: the rectangle it covers, the lot's sides being level or upright.</summary>
        private static Rect PartOf(Vector2 from, Vector2 to)
        {
            Vector2 low = Vector2.Min(from, to);
            Vector2 high = Vector2.Max(from, to);
            return Mathf.Abs(to.x - from.x) >= Mathf.Abs(to.y - from.y)
                ? Rect.MinMaxRect(low.x, low.y - HalfLine, high.x, high.y + HalfLine)
                : Rect.MinMaxRect(low.x - HalfLine, low.y, high.x + HalfLine, high.y);
        }

        /// <summary>Where two rectangles overlap; an overlap of nothing has a negative side, which covers no share of a pixel.</summary>
        private static Rect Overlap(Rect a, Rect b) =>
            Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin), Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));

        /// <summary>The share of a pixel a rectangle covers.</summary>
        private static float ShareOf(Rect pixel, Rect shape) =>
            Share(pixel.x, pixel.width, shape.xMin, shape.xMax) * Share(pixel.y, pixel.height, shape.yMin, shape.yMax);

        /// <summary>The share of a pixel's span, from start for size, that the span from low to high covers.</summary>
        private static float Share(float start, float size, float low, float high) =>
            Mathf.Clamp01((Mathf.Min(start + size, high) - Mathf.Max(start, low)) / size);

        /// <summary>Lays a colour over the picture's pixel at this byte by the share of the pixel it covers, as the screen blends a shape's edge.</summary>
        private static void Lay(byte[] picture, int at, Color32 colour, float share)
        {
            if (share <= 0f)
            {
                return;
            }

            float over = Mathf.Min(1f, share);
            picture[at] = Mix(picture[at], colour.r, over);
            picture[at + 1] = Mix(picture[at + 1], colour.g, over);
            picture[at + 2] = Mix(picture[at + 2], colour.b, over);
        }

        private static byte Mix(byte under, byte over, float share) => (byte)Mathf.RoundToInt(under + ((over - under) * share));

        private static void Corner(MeshWriteData mesh, Vector2 at, Vector2 uv, Color tint) =>
            mesh.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = tint, uv = uv });
    }
}
