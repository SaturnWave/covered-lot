using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Stage
{
    /// <summary>
    /// One piece as the design draws it (Covered Lot v2: covered-lot-game-v2.js, gfx, paint and shape): an extruded block
    /// whose top has a cut nose, a darker side face under it, a shadow on the slab, a bevel of light and shade along the
    /// top's edge, and its colour's mark toward its back; or, under a cover, a canvas tarp with two folds and a stitched
    /// hem, and a luggage tag for its clue number. The same figure, shrunk, is the token that waits in a bay. Its state is
    /// the prototype's: its centre, size, nose, scale, rotation, lift and nudge, opacity and side depth. The element's box is
    /// where the piece was made, so it can be pressed there; a move, a rotation, a scale or a fade sets only its transform,
    /// and only a change of shape (a lift, a squash, a morph) draws its mesh again.
    /// </summary>
    public sealed class PieceFigure : VisualElement
    {
        /// <summary>How much of a tarp the ledger's pill does not light shows over the lot's floor (the prototype's 0.35).</summary>
        private const float UnlitStrength = 0.35f;

        private readonly Ink _ink;
        private readonly Vector2[] _points = new Vector2[6];
        private readonly Vector2[] _stitch = new Vector2[6];
        private readonly Gradient _bevel = new();
        private readonly Vector2 _made;
        private readonly Label _tagNumber = new();
        private readonly TagFigure _tag;
        private readonly TapeFigure _tape;
        private GroundFade _fade = GroundFade.None;
        private float _layerShows = 1f;

        public PieceFigure(Ink ink, float x, float y, float w, float h, Facing facing, float k, Option<Swatch> colour, float mx, float my, float ms)
        {
            _ink = ink;
            _made = new Vector2(x, y);
            X = x;
            Y = y;
            W = w;
            H = h;
            Facing = facing;
            K = k;
            Colour = colour;
            MarkX = mx;
            MarkY = my;
            MarkScale = ms;
            AddToClassList(StyleNames.Piece);
            usageHints = UsageHints.DynamicTransform;
            style.position = Position.Absolute;
            style.left = x - (w / 2f);
            style.top = y - (h / 2f);
            style.width = w;
            style.height = h;
            pickingMode = PickingMode.Ignore;
            _tag = new TagFigure(ink, _tagNumber, castsShadow: true);
            _tape = new TapeFigure(ink);
            Add(_tag);
            Add(_tape);
            _tag.style.display = DisplayStyle.None;
            _tape.style.display = DisplayStyle.None;
            generateVisualContent += Draw;
            Shape();
        }

        private Option<PieceId> _id;

        /// <summary>
        /// The lot's piece the figure draws, which names the element as well (<see cref="StyleNames.PieceElement"/>); none for
        /// a bay's token or a flight's copy.
        /// </summary>
        public Option<PieceId> Id
        {
            get => _id;
            internal set
            {
                _id = value;
                name = value.TryGet(out PieceId id) ? StyleNames.PieceElement(id.Value) : string.Empty;
            }
        }

        public float X { get; set; }

        public float Y { get; set; }

        public float W { get; set; }

        public float H { get; set; }

        public Facing Facing { get; }

        public float K { get; set; }

        /// <summary>The piece's colour, or None under its tarp.</summary>
        public Option<Swatch> Colour { get; private set; }

        /// <summary>Whether Insight shows the colour through the tarp: the stitched hem is drawn in white.</summary>
        public bool Peeked { get; private set; }

        public float MarkX { get; set; }

        public float MarkY { get; set; }

        public float MarkScale { get; set; }

        public float Scale { get; set; } = 1f;

        public float ScaleX { get; set; } = 1f;

        public float ScaleY { get; set; } = 1f;

        public float Rotation { get; set; }

        public float Lift { get; set; }

        public float NudgeX { get; set; }

        public float NudgeY { get; set; }

        public float Opacity { get; set; } = 1f;

        /// <summary>
        /// Whether the piece, with its tag and tape, is faded as one layer over the lot's floor, as the prototype fades a
        /// tarp the ledger's pill does not light: every colour it draws is mixed toward the floor's (<see cref="GroundFade"/>),
        /// so that its shadow, side, stitches, tag and marks keep their contrast, where Unity's fade of each shape would let
        /// every shape show through the one above it. The class marks the state; the colours do the fade.
        /// </summary>
        public bool Faded
        {
            get => ClassListContains(StyleNames.Faded);
            set
            {
                if (value == Faded)
                {
                    return;
                }

                EnableInClassList(StyleNames.Faded, value);
                Refade();
            }
        }

        /// <summary>
        /// How much of the piece shows as the pieces' layer fades over the lot's floor, 1 for all of it: a lost level fades
        /// the layer to 30% (the prototype's fail), and the piece fades as one layer with it, by its colours, as
        /// <see cref="Faded"/> does; a tarp the ledger does not light fades the more.
        /// </summary>
        public float LayerShows
        {
            get => _layerShows;
            set
            {
                if (Mathf.Approximately(value, _layerShows))
                {
                    return;
                }

                _layerShows = value;
                Refade();
            }
        }

        /// <summary>The depth of the side face at rest (the prototype's baseD).</summary>
        public float Depth { get; set; } = 6f;

        /// <summary>Whether the side face and the shadow are drawn: a yanked tarp has neither.</summary>
        public bool HasSide { get; set; } = true;

        /// <summary>The top's colour overriding the paint while a cleared token flashes white; None otherwise.</summary>
        public Option<Color> FlashTop { get; set; }

        /// <summary>The side's colour while a cleared token flashes; None otherwise.</summary>
        public Option<Color> FlashSide { get; set; }

        /// <summary>Whether the win's replay marks this piece as one that wore a tarp: a small tarp corner on its top.</summary>
        public bool WoreTarp { get; set; }

        /// <summary>The cell side, for the extras' sizes (the prototype's cs is the inner side).</summary>
        public float Inner { get; set; }

        /// <summary>Paints the piece in its colour, or as a tarp; peeked draws the hem in white over the colour.</summary>
        public void Paint(Option<Swatch> colour, bool peeked)
        {
            Colour = colour;
            Peeked = peeked;
            MarkDirtyRepaint();
        }

        /// <summary>Shows the clue tag, its number in the label, or hides it.</summary>
        public void ShowTag(Option<string> number, float left, float top)
        {
            if (number.TryGet(out string? text))
            {
                _tagNumber.text = text;
                _tag.style.display = DisplayStyle.Flex;
                _tag.style.left = (W / 2f) + left;
                _tag.style.top = (H / 2f) + top;
            }
            else
            {
                _tag.style.display = DisplayStyle.None;
            }
        }

        /// <summary>Shows the masking tape with the pencil marks' colours, or hides it when there are none.</summary>
        public void ShowTape(IReadOnlyList<Swatch> marks, float left, float bottom, float inner)
        {
            if (marks.Count == 0)
            {
                _tape.style.display = DisplayStyle.None;
                return;
            }

            _tape.Show(marks, inner);
            _tape.style.display = DisplayStyle.Flex;
            _tape.style.left = (W / 2f) + left - 3f;
            _tape.style.top = (H / 2f) + bottom - _tape.Height + 3f;
        }

        /// <summary>The colours the tape shows, in its order; none while no tape shows.</summary>
        public IReadOnlyList<Swatch> TapeMarks => _tape.style.display == DisplayStyle.Flex ? _tape.Marks : System.Array.Empty<Swatch>();

        /// <summary>Hides the tag and the tape, as a piece with no extras has none.</summary>
        public void ClearExtras()
        {
            _tag.style.display = DisplayStyle.None;
            _tape.style.display = DisplayStyle.None;
        }

        /// <summary>Hands this figure's tag and tape over to another figure (a yanked tarp takes them as it flies).</summary>
        public void GiveExtrasTo(PieceFigure other)
        {
            other._tagNumber.text = _tagNumber.text;
            other._tag.style.display = _tag.style.display;
            other._tag.style.left = _tag.style.left;
            other._tag.style.top = _tag.style.top;
            other._tape.CopyFrom(_tape);
            other._tape.style.display = _tape.style.display;
            other._tape.style.left = _tape.style.left;
            other._tape.style.top = _tape.style.top;
            ClearExtras();
        }

        /// <summary>Applies the state: the transform and the opacity at once, and the mesh again (the prototype's shape).</summary>
        public void Shape()
        {
            style.translate = new Translate(X + NudgeX - _made.x, Y + NudgeY - Lift - _made.y);
            style.rotate = new Rotate(Angle.Degrees(Rotation));
            style.scale = new Scale(new Vector2(Scale * ScaleX, Scale * ScaleY));
            style.opacity = Opacity;
            MarkDirtyRepaint();
        }

        /// <summary>Applies only the transform and the opacity, when the shape is as it was.</summary>
        public void Move()
        {
            style.translate = new Translate(X + NudgeX - _made.x, Y + NudgeY - Lift - _made.y);
            style.rotate = new Rotate(Angle.Degrees(Rotation));
            style.scale = new Scale(new Vector2(Scale * ScaleX, Scale * ScaleY));
            style.opacity = Opacity;
        }

        /// <summary>Whether a point of the element's own space lies on the piece's top as it rests.</summary>
        public override bool ContainsPoint(Vector2 localPoint) =>
            localPoint.x >= 0f && localPoint.y >= 0f && localPoint.x <= resolvedStyle.width && localPoint.y <= resolvedStyle.height;

        /// <summary>Fades the piece, its tag and tape too, by how much of it shows: the layer's share, less for an unlit tarp.</summary>
        private void Refade()
        {
            float shows = (Faded ? UnlitStrength : 1f) * _layerShows;
            _fade = shows < 1f ? new GroundFade(_ink.SlabTop, shows) : GroundFade.None;
            _tag.Fade(_fade);
            _tape.Fade(_fade);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || W <= 0f || H <= 0f)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            var centre = new Vector2(resolvedStyle.width / 2f, resolvedStyle.height / 2f);
            bool tarp = !Colour.HasValue;
            Swatch swatch = Colour.TryGet(out Swatch painted) ? painted : Swatch.Red;
            Color top = _fade.Of(FlashTop.TryGet(out Color flashTop) ? flashTop : tarp ? _ink.Tarp : _ink.TopOf(swatch));
            Color side = _fade.Of(FlashSide.TryGet(out Color flashSide) ? flashSide : tarp ? _ink.TarpSide : _ink.SideOf(swatch));
            float lift = Mathf.Max(0f, Lift);
            Shapes.Nose(_points, W, H, Facing, K);
            if (HasSide)
            {
                Color shadow = _fade.Of(_ink.Shadow40);
                shadow.a = Mathf.Max(0.1f, 0.4f - (lift * 0.014f));
                Shapes.FillPolygon(painter, _points, 6, centre + new Vector2(2f + (lift * 0.45f), Depth + 3f + Lift + (lift * 0.5f)), shadow);
                Shapes.FillPolygon(painter, _points, 6, centre + new Vector2(0f, Depth + Lift), side);
            }

            Shapes.FillPolygon(painter, _points, 6, centre, top);
            if (tarp)
            {
                DrawFolds(painter, centre);
            }

            if (tarp || Peeked)
            {
                Shapes.Nose(_stitch, Mathf.Max(2f, W - 8f), Mathf.Max(2f, H - 8f), Facing, Mathf.Max(0f, K - 2.5f));
                painter.strokeColor = _fade.Of(Peeked ? _ink.White : _ink.TarpStitch);
                painter.lineWidth = 1f;
                Shapes.StrokeDashedPolygon(painter, _stitch, 6, centre, 3f, 2.5f);
            }

            if (!tarp)
            {
                Shapes.FillMark(painter, Palette.MarkOf(swatch), MarkScale, centre + new Vector2(MarkX, MarkY), _fade.Of(_ink.Mark));
            }

            DrawBevel(painter, centre);
            if (WoreTarp)
            {
                DrawTarpCorner(painter, centre);
            }

            if (Peeked)
            {
                DrawEye(painter, centre);
            }
        }

        /// <summary>The tarp's two folds, across its longer side (the prototype's quadratic curves).</summary>
        private void DrawFolds(Painter2D painter, Vector2 c)
        {
            float w = W;
            float h = H;
            painter.strokeColor = _fade.Of(_ink.TarpFold);
            painter.lineWidth = 1.6f;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            if (h >= w)
            {
                painter.MoveTo(c + new Vector2((-w / 2f) + 4f, -h * 0.18f));
                painter.QuadraticCurveTo(c + new Vector2(w * 0.05f, -h * 0.3f), c + new Vector2((w / 2f) - 4f, -h * 0.1f));
                painter.MoveTo(c + new Vector2((-w / 2f) + 4f, h * 0.16f));
                painter.QuadraticCurveTo(c + new Vector2(-w * 0.05f, h * 0.26f), c + new Vector2((w / 2f) - 4f, h * 0.1f));
            }
            else
            {
                painter.MoveTo(c + new Vector2(-w * 0.18f, (-h / 2f) + 4f));
                painter.QuadraticCurveTo(c + new Vector2(-w * 0.3f, h * 0.05f), c + new Vector2(-w * 0.1f, (h / 2f) - 4f));
                painter.MoveTo(c + new Vector2(w * 0.16f, (-h / 2f) + 4f));
                painter.QuadraticCurveTo(c + new Vector2(w * 0.26f, -h * 0.05f), c + new Vector2(w * 0.1f, (h / 2f) - 4f));
            }

            painter.Stroke();
            painter.lineCap = LineCap.Butt;
        }

        /// <summary>The bevel: the top's edge in a gradient from light at the top, clear a third down, to shade at the bottom.</summary>
        private void DrawBevel(Painter2D painter, Vector2 centre)
        {
            _bevel.SetKeys(
                new[] { new GradientColorKey(_fade.Of(_ink.BevelTop), 0f), new GradientColorKey(_fade.Of(_ink.BevelClear), 0.34f), new GradientColorKey(_fade.Of(_ink.BevelBottom), 1f) },
                new[] { new GradientAlphaKey(_ink.BevelTop.a, 0f), new GradientAlphaKey(_ink.BevelClear.a, 0.34f), new GradientAlphaKey(_ink.BevelBottom.a, 1f) });
            painter.strokeFillGradient = FillGradient.MakeLinearGradient(_bevel, centre + new Vector2(0f, -H / 2f), centre + new Vector2(0f, H / 2f), AddressMode.Clamp);
            painter.lineWidth = 1.6f;
            painter.lineJoin = LineJoin.Miter;
            painter.BeginPath();
            Shapes.Polygon(painter, _points, 6, centre);
            painter.Stroke();
            painter.strokeFillGradient = default;
        }

        /// <summary>The win's replay: a small square of tarp in the top's far corner, with a fold across it.</summary>
        private void DrawTarpCorner(Painter2D painter, Vector2 centre)
        {
            float z = Mathf.Round(Inner * 0.32f);
            float bx = centre.x + MarkX + (Inner / 2f) - 3f - z;
            float by = centre.y + MarkY - (Inner / 2f) + 3f;
            Shapes.FillRect(painter, bx, by, z, z, _fade.Of(_ink.Tarp));
            painter.strokeColor = _fade.Of(_ink.TarpFold);
            painter.lineWidth = 1.3f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(bx, by + (z * 0.55f)));
            painter.QuadraticCurveTo(new Vector2(bx + (z * 0.5f), by + (z * 0.3f)), new Vector2(bx + z, by + (z * 0.6f)));
            painter.Stroke();
        }

        /// <summary>
        /// Insight's eye badge in the top's corner: a dark plate with an eye in cream. The eye's outline ends where it starts
        /// and is left open there, its round caps closing the corner: closed with ClosePath, the painter strokes a closing
        /// segment of no length, whose join it cannot point, and draws a hairline from the eye to the figure's corner.
        /// </summary>
        private void DrawEye(Painter2D painter, Vector2 centre)
        {
            var at = new Vector2(centre.x + MarkX + (Inner / 2f) - 11f, centre.y + MarkY - (Inner / 2f) + 10f);
            Shapes.FillRect(painter, at.x - 8f, at.y - 6f, 16f, 12f, _fade.Of(_ink.Mark));
            painter.strokeColor = _fade.Of(_ink.Cream);
            painter.lineWidth = 1.3f;
            painter.lineJoin = LineJoin.Miter;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.MoveTo(at + new Vector2(-5.5f, 0f));
            painter.QuadraticCurveTo(at + new Vector2(0f, -5f), at + new Vector2(5.5f, 0f));
            painter.QuadraticCurveTo(at + new Vector2(0f, 5f), at + new Vector2(-5.5f, 0f));
            painter.Stroke();
            painter.lineCap = LineCap.Butt;
            Shapes.FillCircle(painter, at, 1.6f, _fade.Of(_ink.Cream));
        }
    }

    /// <summary>
    /// The luggage tag a covered piece and its ghost wear for their clue number (the prototype's tag): a white tag with a cut
    /// corner and a hole, its shadow on the lot (the rules' picture draws it without), and the number in the mark colour,
    /// turned 7 degrees.
    /// </summary>
    public sealed class TagFigure : VisualElement
    {
        private readonly Ink _ink;
        private readonly Label _number;
        private readonly Vector2[] _points = new Vector2[6];
        private readonly bool _castsShadow;
        private GroundFade _fade = GroundFade.None;

        /// <param name="ink">The shared ink.</param>
        /// <param name="number">The label of the clue's number.</param>
        /// <param name="castsShadow">Whether the tag casts its small shadow on the tarp, as the lot's tags do; the rules' picture draws its tag without one.</param>
        public TagFigure(Ink ink, Label number, bool castsShadow)
        {
            _ink = ink;
            _number = number;
            _castsShadow = castsShadow;
            AddToClassList(StyleNames.Badge);
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.width = 19f;
            style.height = 16f;
            style.rotate = new Rotate(Angle.Degrees(-7f));
            style.transformOrigin = new TransformOrigin(0, 0);
            number.AddToClassList(StyleNames.BadgeNumber);
            number.pickingMode = PickingMode.Ignore;
            Add(number);
            generateVisualContent += Draw;
        }

        /// <summary>Fades the tag with the piece that wears it, its number too; <see cref="GroundFade.None"/> shows it as it is.</summary>
        public void Fade(GroundFade fade)
        {
            _fade = fade;
            if (fade.IsFaded)
            {
                Color number = fade.Of(_ink.Mark);
                _number.style.color = number;
                _number.style.unityTextOutlineColor = number;
            }
            else
            {
                _number.style.color = StyleKeyword.Null;
                _number.style.unityTextOutlineColor = StyleKeyword.Null;
            }

            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            if (_castsShadow)
            {
                Set(1f, 4.5f, 4.5f, 1f, 19f, 1f, 19f, 16f, 4.5f, 16f, 1f, 12.5f);
                Shapes.FillPolygon(painter, _points, 6, new Vector2(0.8f, 1.6f), _fade.Of(_ink.Shadow28));
            }

            Set(0f, 3.5f, 3.5f, 0f, 18f, 0f, 18f, 15f, 3.5f, 15f, 0f, 11.5f);
            Shapes.FillPolygon(painter, _points, 6, Vector2.zero, _fade.Of(_ink.White));
            Shapes.FillCircle(painter, new Vector2(3.6f, 7.5f), 1.4f, _fade.Of(_ink.TarpSide));
        }

        private void Set(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, float x5, float y5)
        {
            _points[0] = new Vector2(x0, y0);
            _points[1] = new Vector2(x1, y1);
            _points[2] = new Vector2(x2, y2);
            _points[3] = new Vector2(x3, y3);
            _points[4] = new Vector2(x4, y4);
            _points[5] = new Vector2(x5, y5);
        }
    }

    /// <summary>
    /// The strip of masking tape that carries a tarp's pencil marks (the prototype's coverExtras): pale tape turned 2
    /// degrees, with each marked colour's swatch mark in a row, outlined in the mark colour.
    /// </summary>
    public sealed class TapeFigure : VisualElement
    {
        private readonly Ink _ink;
        private readonly List<Swatch> _marks = new();
        private float _size;
        private GroundFade _fade = GroundFade.None;

        public TapeFigure(Ink ink)
        {
            _ink = ink;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            generateVisualContent += Draw;
        }

        /// <summary>The tape's height, its marks' size and 6 units.</summary>
        public float Height => _size + 6f;

        /// <summary>The colours of the marks the tape carries, in their order.</summary>
        public IReadOnlyList<Swatch> Marks => _marks;

        /// <summary>Shows the colours, each a mark sized so the row fits the piece's inner side, at most 11 units.</summary>
        public void Show(IReadOnlyList<Swatch> marks, float inner)
        {
            _marks.Clear();
            _marks.AddRange(marks);
            int count = _marks.Count;
            _size = Mathf.Min(11f, (inner - 10f - ((count - 1) * 3f)) / count);
            float width = (count * _size) + ((count - 1) * 3f) + 8f;
            style.width = width;
            style.height = _size + 6f;
            style.rotate = new Rotate(Angle.Degrees(-2f));
            MarkDirtyRepaint();
        }

        /// <summary>Fades the tape with the piece that wears it; <see cref="GroundFade.None"/> shows it as it is.</summary>
        public void Fade(GroundFade fade)
        {
            _fade = fade;
            MarkDirtyRepaint();
        }

        public void CopyFrom(TapeFigure other)
        {
            _marks.Clear();
            _marks.AddRange(other._marks);
            _size = other._size;
            style.width = other.style.width;
            style.height = other.style.height;
            style.rotate = other.style.rotate;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || _marks.Count == 0)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            Shapes.FillRect(painter, 0f, 0f, resolvedStyle.width, resolvedStyle.height, _fade.Of(_ink.Tape));
            for (int index = 0; index < _marks.Count; index++)
            {
                var centre = new Vector2(4f + (index * (_size + 3f)) + (_size / 2f), 3f + (_size / 2f));
                MarkShape shape = Palette.MarkOf(_marks[index]);
                Shapes.FillMark(painter, shape, _size / 2.1f, centre, _fade.Of(_ink.TopOf(_marks[index])));
                Shapes.StrokeMark(painter, shape, _size / 2.1f, centre, _fade.Of(_ink.Mark), 1f);
            }
        }
    }
}
