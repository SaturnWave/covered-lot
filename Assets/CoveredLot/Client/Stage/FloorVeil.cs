using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Grounds;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Shop;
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
    /// veil is a picture of the slab's top made pixel for pixel as <see cref="SlabFigure"/> draws it (the top, then the ground's
    /// pattern, the lines between the cells and the dashes round the lot, each laid over a pixel by the share of the pixel it covers), shown
    /// at the share the fade takes away: over a shape of the layers under it, it mixes in the floor as the layer's opacity
    /// would; over the bare floor, it lays the floor on itself and changes nothing. It covers the slab's top under its rim
    /// and a unit in from its sides and its foot, where only the top, its lines and its dashes lie under what it fades, and
    /// there the screen's pixels it covers whole, so that each pixel of the picture is one of the screen's. The picture is
    /// painted for those pixels and for where their corners lie on the stage, to the last bit, so that one painted while
    /// a screen grows in never stands for the screen at rest. It is painted ahead of the fade, a band of its rows a frame
    /// (<see cref="PixelsAFrame"/>), once the lot's pixels have held still from one frame to the next, and kept while the
    /// lot and its pixels stay, as a retry keeps them. A fade that comes before the picture is whole finishes it as it
    /// first draws, and while the veil shows, only its drawing paints the picture.
    /// </summary>
    public sealed class FloorVeil : StageLayer
    {
        /// <summary>
        /// About how many of the picture's pixels a frame paints ahead of the fade, in whole rows, one row at least: some
        /// thirty frames for the phone's picture of about 950 by 950 pixels, which, painted whole in the fade's first frame,
        /// dropped one or two frames there (P12's phone check).
        /// </summary>
        internal const int PixelsAFrame = 32_768;

        /// <summary>The same on a ground with a pattern, whose every tone goes over all the pixels.</summary>
        internal const int PatternedPixelsAFrame = 8_192;

        /// <summary>Half the width of the slab's painted lines and of its dashes.</summary>
        private const float HalfLine = 0.75f;

        /// <summary>How far, in pixels, an edge may stray past a pixel's edge and still be taken to lie on it.</summary>
        private const float Snap = 0.01f;

        /// <summary>The painting ahead of the fade, a step each frame (<see cref="PaintAhead"/>); paused while it has nothing to paint.</summary>
        private readonly IVisualElementScheduledItem _ahead;

        private readonly bool _paintsAhead;
        private readonly PatternPicture _pattern = new();
        private Option<LotGeometry> _geometry;
        private LotSize _size;
        private float _cover;
        private Texture2D? _picture;

        /// <summary>The pixels the texture's picture is painted for, with where their corners lie, from its first row down.</summary>
        private Framing _painted;

        /// <summary>The skin whose ground the texture's picture shows.</summary>
        private LotSkin _paintedGround;

        /// <summary>How many rows of the texture's picture are painted: it is whole, and uploaded, once all of them are.</summary>
        private int _rowsPainted;

        /// <summary>Whether the lot changed since the texture's picture was started.</summary>
        private bool _stale = true;

        /// <summary>The pixels the last step ahead of the fade found, which the next step paints for only if it finds them again; None after a step that rested.</summary>
        private Option<Framing> _framedBefore;

        /// <param name="ink">The colours of the drawn shapes.</param>
        /// <param name="paintsAhead">
        /// Whether the picture is painted ahead of the fade: the play screen's lot can be lost, and the home screen's attract
        /// lot, which only wins, never fades.
        /// </param>
        public FloorVeil(Ink ink, bool paintsAhead)
            : base(ink)
        {
            _paintsAhead = paintsAhead;
            _ahead = schedule.Execute(PaintAhead).Every(0);
            _ahead.Pause();
            RegisterCallback<GeometryChangedEvent>(_ =>
            {
                MarkDirtyRepaint();
                PaintAheadSoon();
            });
            RegisterCallback<AttachToPanelEvent>(_ => PaintAheadSoon());
            RegisterCallback<DetachFromPanelEvent>(_ => Release());
        }

        /// <summary>The share of the floor laid over the layers under the veil: 0 shows them as they are, and a lost level lays 70%.</summary>
        public float Covers => _cover;

        /// <summary>How many whole pictures the veil has painted, ahead of a fade or as one first drew.</summary>
        internal int PicturesPainted { get; private set; }

        /// <summary>How many rows of the picture in hand are painted.</summary>
        internal int RowsPainted => _rowsPainted;

        /// <summary>The screen's pixels now, when the veil holds their whole picture; None while it is still being painted or nothing shows.</summary>
        internal Option<Framing> Whole => Framed().TryGet(out Framing framing) && IsWhole(framing) ? Option.Some(framing) : Option.None<Framing>();

        /// <summary>
        /// Takes the lot the slab shows (<see cref="SlabFigure.Show"/>): a new lot's picture is painted ahead of the fade, and
        /// the same lot shown again, as a retry shows it, keeps its picture. Either way the painting ahead goes on, so that a
        /// picture the fade drew for pixels that have since moved, as a screen growing back in moves them, is painted again
        /// for the pixels at rest before the next fade.
        /// </summary>
        public void Show(LotGeometry geometry, LotSize size)
        {
            bool sameLot = _geometry.TryGet(out LotGeometry? shown) && SameTop(shown, geometry) && size.Equals(_size);
            if (!sameLot)
            {
                _geometry = Option.Some(geometry);
                _size = size;
                _stale = true;
                MarkDirtyRepaint();
            }

            PaintAheadSoon();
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
        /// top's colour, then the ground's pattern, each line between the cells and each dash round the lot laid over it by the
        /// share of the pixel it covers, in the order the slab draws them.
        /// </summary>
        /// <param name="topLeft">The top-left corner of the first pixel, in the stage's units.</param>
        /// <param name="unitsPerPixel">The stage's units across and down one pixel.</param>
        /// <param name="pixels">How many pixels across and down.</param>
        internal byte[] Paint(Vector2 topLeft, Vector2 unitsPerPixel, Vector2Int pixels)
        {
            var picture = new byte[pixels.x * 4 * pixels.y];
            PaintRows(picture, new PictureBand(topLeft, unitsPerPixel, pixels, 0, pixels.y));
            return picture;
        }

        /// <summary>The bytes of the picture the veil's texture holds, as <see cref="Paint"/> gives a picture's.</summary>
        internal byte[] HeldBytes() =>
            _picture is { } picture ? picture.GetPixelData<byte>(0).ToArray() : throw new InvalidOperationException("The veil holds no picture.");

        protected override void Draw(Painter2D painter, MeshGenerationContext context)
        {
            if (_cover <= 0f || !Framed().TryGet(out Framing framing))
            {
                return;
            }

            Texture2D picture = PaintTexture(framing, int.MaxValue);
            Color tint = Color.white;
            tint.a = _cover;
            MeshWriteData mesh = context.Allocate(4, 6, picture);
            Corner(mesh, framing.TopLeft, new Vector2(0f, 1f), tint);
            Corner(mesh, new Vector2(framing.BottomRight.x, framing.TopLeft.y), new Vector2(1f, 1f), tint);
            Corner(mesh, framing.BottomRight, new Vector2(1f, 0f), tint);
            Corner(mesh, new Vector2(framing.TopLeft.x, framing.BottomRight.y), new Vector2(0f, 0f), tint);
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

        /// <summary>Whether two lots' tops make the same picture: the same cells and lines in the same place, under the same area.</summary>
        private static bool SameTop(LotGeometry one, LotGeometry other) =>
            one.Cell == other.Cell && LotOf(one) == LotOf(other) && AreaOf(one) == AreaOf(other);

        /// <summary>The screen's pixels the veil covers whole now, with where their corners lie on the stage; None while no lot or no whole pixel shows.</summary>
        private Option<Framing> Framed()
        {
            if (!_geometry.TryGet(out LotGeometry? geometry))
            {
                return Option.None<Framing>();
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
                return Option.None<Framing>();
            }

            Vector2 topLeft = this.WorldToLocal(new Vector2(pixels.xMin, pixels.yMin) / perUnit);
            Vector2 bottomRight = this.WorldToLocal(new Vector2(pixels.xMax, pixels.yMax) / perUnit);
            return Option.Some(new Framing(pixels, topLeft, bottomRight));
        }

        /// <summary>Whether the veil's texture holds the whole picture for these pixels, their corners where they lie now, uploaded.</summary>
        private bool IsWhole(Framing framing) =>
            _picture is not null && IsStarted(framing) && _rowsPainted == framing.Pixels.height;

        /// <summary>Whether the picture in hand is one of this lot, on the ground it lies on now, for these pixels.</summary>
        private bool IsStarted(Framing framing) => !_stale && _paintedGround == Ink.Laid && framing.Equals(_painted);

        /// <summary>Paints ahead of the fade from the next frame on, when the veil paints ahead.</summary>
        private void PaintAheadSoon()
        {
            if (_paintsAhead)
            {
                _ahead.Resume();
            }
        }

        /// <summary>
        /// A frame's step ahead of the fade: the next rows of the picture for the screen's pixels now, about
        /// <see cref="PixelsAFrame"/> of them, when the last frame's step found the same pixels, so that none is painted
        /// while they move, as while a screen grows in. It waits a frame at a time for the sheet's colours, and rests once
        /// the picture is whole, while the veil shows, whose drawing paints the picture, while it has no size, as on a
        /// hidden screen, and while no lot or no whole pixel shows, until a lot, a layout or the panel comes.
        /// </summary>
        private void PaintAhead()
        {
            if (!Ink.IsResolved)
            {
                return;
            }

            if (_cover > 0f || !HasSize || !Framed().TryGet(out Framing framing) || IsWhole(framing))
            {
                _framedBefore = Option.None<Framing>();
                _ahead.Pause();
                return;
            }

            bool heldStill = _framedBefore.TryGet(out Framing before) && before.Equals(framing);
            _framedBefore = Option.Some(framing);
            if (heldStill)
            {
                PaintTexture(framing, Ink.Ground.HasPattern ? PatternedPixelsAFrame : PixelsAFrame);
            }
        }

        /// <summary>Whether the veil has a size on the screen: one on a hidden screen has none.</summary>
        private bool HasSize => layout.width > 0f && layout.height > 0f;

        /// <summary>
        /// Paints the picture for these pixels into the veil's one texture in whole rows, about this many pixels of them at
        /// most, on from where its painting stopped, and uploads it once whole; a picture for other pixels, for the same
        /// pixels with their corners elsewhere on the stage, for another lot or on another ground starts afresh. The texture
        /// is returned as it stands.
        /// </summary>
        private Texture2D PaintTexture(Framing framing, int budget)
        {
            RectInt pixels = framing.Pixels;
            Texture2D picture = _picture is { } held && IsStarted(framing) ? held : Start(framing);
            int rows = Math.Min(pixels.height - _rowsPainted, Math.Max(1, budget / pixels.width));
            if (rows == 0)
            {
                return picture;
            }

            PaintRows(picture.GetPixelData<byte>(0).AsSpan(), new PictureBand(_painted.TopLeft, _painted.UnitsPerPixel, _painted.Size, _rowsPainted, _rowsPainted + rows));
            _rowsPainted += rows;
            if (_rowsPainted == pixels.height)
            {
                picture.Apply(false, false);
                PicturesPainted++;
            }

            return picture;
        }

        /// <summary>Starts the picture for these pixels afresh, in the veil's one texture, made or sized for them.</summary>
        private Texture2D Start(Framing framing)
        {
            RectInt pixels = framing.Pixels;
            Texture2D picture = _picture ??= new Texture2D(pixels.width, pixels.height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            if (picture.width != pixels.width || picture.height != pixels.height)
            {
                picture.Reinitialize(pixels.width, pixels.height);
            }

            _painted = framing;
            _paintedGround = Ink.Laid;
            _rowsPainted = 0;
            _stale = false;
            return picture;
        }

        /// <summary>
        /// Paints a band of the picture's rows into its bytes (<see cref="Paint"/>): each pixel of them the top's colour, then the
        /// pattern, the lines and the dashes over it in the order the whole picture lays them, so that a picture painted a band
        /// of rows at a time is the picture painted at once.
        /// </summary>
        private void PaintRows(Span<byte> picture, PictureBand band)
        {
            LotGeometry geometry = _geometry.TryGet(out LotGeometry? shown) ? shown : throw new InvalidOperationException("The veil has no lot to paint.");
            Rect lot = LotOf(geometry);
            LayTheTop(picture, band);
            GroundInk ground = Ink.Ground;
            _pattern.Lay(picture, band, GroundPatterns.Of(ground.Skin, SlabFigure.PatternUnder(geometry, _size)), ground.ToneOf, lot.min);
            LayLines(picture, lot, geometry.Cell, band);
            LayDashes(picture, lot, band);
        }

        private void LayTheTop(Span<byte> picture, PictureBand band)
        {
            Color32 top = Ink.Ground.Top;
            for (int row = band.Start; row < band.End; row++)
            {
                for (int column = 0; column < band.Pixels.x; column++)
                {
                    int at = band.ByteOf(row, column);
                    picture[at] = top.r;
                    picture[at + 1] = top.g;
                    picture[at + 2] = top.b;
                    picture[at + 3] = byte.MaxValue;
                }
            }
        }

        /// <summary>Lays the lines between the cells over a band of the picture's rows, each line painted 1.5 units wide.</summary>
        private void LayLines(Span<byte> picture, Rect lot, float cell, PictureBand band)
        {
            Color32 line = Ink.Ground.Line;
            Vector2 unitsPerPixel = band.UnitsPerPixel;
            int across = band.Pixels.x;

            // A pixel's share of an upright line is its column's share of the line's width by its row's share of the lot's
            // height, and the other way round for a level line: each column's shares are worked out once.
            var uprightAcross = new float[across];
            var levelAcross = new float[across];
            for (int column = 0; column < across; column++)
            {
                float x = band.TopLeft.x + (column * unitsPerPixel.x);
                levelAcross[column] = Share(x, unitsPerPixel.x, lot.xMin, lot.xMax);
                for (int index = 1; index < _size.Width; index++)
                {
                    float at = lot.xMin + (index * cell);
                    uprightAcross[column] += Share(x, unitsPerPixel.x, at - HalfLine, at + HalfLine);
                }
            }

            for (int row = band.Start; row < band.End; row++)
            {
                float y = band.TopLeft.y + (row * unitsPerPixel.y);
                float uprightDown = Share(y, unitsPerPixel.y, lot.yMin, lot.yMax);
                float levelDown = 0f;
                for (int index = 1; index < _size.Height; index++)
                {
                    float at = lot.yMin + (index * cell);
                    levelDown += Share(y, unitsPerPixel.y, at - HalfLine, at + HalfLine);
                }

                for (int column = 0; column < across; column++)
                {
                    int at = band.ByteOf(row, column);
                    PictureBand.Lay(picture, at, line, uprightAcross[column] * uprightDown);
                    PictureBand.Lay(picture, at, line, levelDown * levelAcross[column]);
                }
            }
        }

        /// <summary>Frees the picture's texture when the veil leaves its panel; it is painted ahead again when the veil is back.</summary>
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
        /// Lays the dashes round the lot over a band of the picture's rows, as the slab strokes them
        /// (<see cref="Shapes.StrokeDashedPolygon"/>): each side's part of a dash a line 1.5 units wide cut square at its ends, the
        /// parts of a dash that turns a corner laid as one, so that where they overlap at the corner a pixel takes them once.
        /// </summary>
        private void LayDashes(Span<byte> picture, Rect lot, PictureBand band)
        {
            Color32 dash = Ink.Ground.Dash;
            Vector2 topLeft = band.TopLeft;
            Vector2 unitsPerPixel = band.UnitsPerPixel;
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
                int lastColumn = Mathf.Min(band.Pixels.x - 1, Mathf.CeilToInt((bounds.xMax - topLeft.x) / unitsPerPixel.x) - 1);
                int firstRow = Mathf.Max(band.Start, Mathf.FloorToInt((bounds.yMin - topLeft.y) / unitsPerPixel.y));
                int lastRow = Mathf.Min(band.End - 1, Mathf.CeilToInt((bounds.yMax - topLeft.y) / unitsPerPixel.y) - 1);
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

                        PictureBand.Lay(picture, band.ByteOf(row, column), dash, covered);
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

        private static void Corner(MeshWriteData mesh, Vector2 at, Vector2 uv, Color tint) =>
            mesh.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = tint, uv = uv });

        /// <summary>The screen's pixels the veil covers whole, with where their corners lie on the stage.</summary>
        internal readonly struct Framing : IEquatable<Framing>
        {
            public Framing(RectInt pixels, Vector2 topLeft, Vector2 bottomRight)
            {
                Pixels = pixels;
                TopLeft = topLeft;
                BottomRight = bottomRight;
            }

            /// <summary>The pixels on the screen.</summary>
            public RectInt Pixels { get; }

            /// <summary>The top-left corner of the first pixel, in the stage's units.</summary>
            public Vector2 TopLeft { get; }

            /// <summary>The bottom-right corner of the last pixel, in the stage's units.</summary>
            public Vector2 BottomRight { get; }

            /// <summary>How many pixels across and down.</summary>
            public Vector2Int Size => new Vector2Int(Pixels.width, Pixels.height);

            /// <summary>The stage's units across and down one pixel.</summary>
            public Vector2 UnitsPerPixel => new Vector2((BottomRight.x - TopLeft.x) / Pixels.width, (BottomRight.y - TopLeft.y) / Pixels.height);

            /// <summary>
            /// Whether the pixels are the same and their corners lie in the same place to the last bit, so that the picture
            /// painted for one is the other's: Vector2's == takes points a hair apart for the same.
            /// </summary>
            public bool Equals(Framing other) => Pixels.Equals(other.Pixels) && TopLeft.Equals(other.TopLeft) && BottomRight.Equals(other.BottomRight);

            public override bool Equals(object? obj) => obj is Framing other && Equals(other);

            public override int GetHashCode() => unchecked((((Pixels.GetHashCode() * 397) ^ TopLeft.GetHashCode()) * 397) ^ BottomRight.GetHashCode());
        }
    }
}
