using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>What a hanging tag hangs in front of, which takes its shadow. Closed set.</summary>
    public enum TagBehind
    {
        /// <summary>The paper it hangs on: one short hard shadow.</summary>
        Paper,

        /// <summary>The dark ground, further back: a soft shadow round the hard one.</summary>
        Ground,
    }

    /// <summary>
    /// A league band's tag as the object it is (Q189, Q199; docs/design-q198/pick/league.html, "The place tag as the object
    /// it is"): hanging on a rope from a hole in the paper, turned a little, and cut from the band's own material. The 1ST is
    /// the red plate and the 2ND and 3RD dark plates, their print raised; TOP 10 is tarp canvas with its folds and its
    /// stitched hem; TOP 20 is card, a ring pasted round its hole; the last band's is the pillars' concrete with its striped
    /// side. Every measure is the design's on a tag 236 wide, from the tag's own hole on, and follows the width the tag has here.
    /// </summary>
    public sealed class HangingTag : VisualElement
    {
        private const float DesignWidth = 236f;
        private const float Half = DesignWidth / 2f;

        /// <summary>How far the tag reaches over its hole and under it, and how far the corners at its foot are cut.</summary>
        private const float Up = 40f;
        private const float Foot = 244f;
        private const float Cut = 62f;

        /// <summary>The tag's thickness, which shows under it: a plate's, and that of the lighter materials.</summary>
        private const float PlateDepth = 21f;
        private const float SheetDepth = 16f;

        private const float HoleRadius = 17f;
        private const float HoleDepth = 5f;

        /// <summary>The ring round the hole of a tag of canvas or card, and how far it lies raised.</summary>
        private const float RingRadius = 27f;
        private const float RingDepth = 2f;

        /// <summary>What a line inside the outline at some depth loses at a foot corner's cut, as a share of that depth: the root of two less one.</summary>
        private const float LostAtACut = 0.41421356f;

        private const float EdgeLight = 2.5f;
        private const float HemDepth = 11f;
        private const float StripePitch = 16f;

        /// <summary>The strips the foot's cut corners are taken in for the soft shadow, which is drawn of rectangles.</summary>
        private const int ShadowStrips = 4;
        private const float SoftShadowDrop = 14f;
        private const float SoftShadowDeviation = 14f;

        /// <summary>The print, in the letters' size: how high its capitals are, and where a line's print stands in its label.</summary>
        private const float CapitalHeight = 0.69f;
        private const float Ascent = 0.878f;

        /// <summary>The room at each side of a place's print, the gap before its ending and the ending's size as a share of the figure's.</summary>
        private const float PrintInset = 18f;
        private const float PrintGap = 7f;
        private const float EndingShare = 0.28f;

        /// <summary>How deep raised print stands, each unit of it a copy of the print.</summary>
        private const int RaisedBy = 7;

        private readonly Ink _ink;
        private readonly TagBehind _behind;
        private readonly Material _material;
        private readonly Rope _rope;
        private readonly Crescent _crescent = new();
        private readonly float _unit;
        private readonly float _cord;
        private readonly float _depth;
        private readonly Vector2[] _face = new Vector2[6];
        private readonly Vector2[] _inner = new Vector2[6];
        private readonly Vector2[] _side = new Vector2[4];
        private readonly Vector2[] _stripe = new Vector2[4];
        private TagInk _tagInk;

        /// <param name="width">The tag's width, in units.</param>
        /// <param name="cord">The rope's length from the paper's hole to the tag's, in the design's units.</param>
        /// <param name="turn">How far the tag swings about the paper's hole, in degrees clockwise.</param>
        public HangingTag(Ink ink, PlaceTagPicture picture, TagBehind behind, float width, float cord, float turn)
        {
            _ink = ink;
            _behind = behind;
            _unit = width / DesignWidth;
            _cord = cord;
            _material = MaterialOf(picture.Band);
            _depth = _material == Material.Plate ? PlateDepth : SheetDepth;
            _rope = new Rope(_unit);
            SetOutline(_face, inset: 0f);
            AddToClassList(StyleNames.HangingTag);
            AddToClassList(StyleNames.Of(picture.Band));
            pickingMode = PickingMode.Ignore;
            style.width = width;
            style.height = (_cord + Foot + _depth) * _unit;
            style.transformOrigin = new TransformOrigin(Length.Percent(50f), 0f);
            style.rotate = new Rotate(Angle.Degrees(turn));
            AddPrint(picture);
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                _tagInk = TagInk.Of(resolved.customStyle);
                MarkDirtyRepaint();
            });
        }

        /// <summary>What a tag is cut from.</summary>
        private enum Material
        {
            Plate,
            Canvas,
            Card,
            Concrete,
        }

        /// <summary>Hangs the tag from a hole at this point of its parent.</summary>
        public void HangFrom(Vector2 hole)
        {
            style.left = hole.x - (Half * _unit);
            style.top = hole.y;
        }

        private static Material MaterialOf(LeagueBand band) => band switch
        {
            LeagueBand.First or LeagueBand.Second or LeagueBand.Third => Material.Plate,
            LeagueBand.FourthToTenth => Material.Canvas,
            LeagueBand.EleventhToTwentieth => Material.Card,
            LeagueBand.TwentyFirstOn => Material.Concrete,
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, "This band has no tag."),
        };

        /// <summary>The point of this element that lies here in the design's drawing, whose origin is the tag's hole.</summary>
        private Vector2 At(float x, float y) => new Vector2(Half + x, _cord + y) * _unit;

        /// <summary>The tag's outline moved in by this much, clockwise from its upper left corner.</summary>
        private void SetOutline(Vector2[] into, float inset)
        {
            float side = Half - inset;
            float lost = LostAtACut * inset;
            into[0] = At(-side, inset - Up);
            into[1] = At(side, inset - Up);
            into[2] = At(side, Foot - Cut - lost);
            into[3] = At(Half - Cut - lost, Foot - inset);
            into[4] = At(Cut - Half + lost, Foot - inset);
            into[5] = At(-side, Foot - Cut - lost);
        }

        private void AddPrint(PlaceTagPicture picture)
        {
            if (_material == Material.Plate)
            {
                AddPlace(picture);
            }
            else
            {
                AddTop(picture);
            }
        }

        /// <summary>A place's print, raised: its figure as large as the tag has room for, and its ending beside the figure's head.</summary>
        private void AddPlace(PlaceTagPicture picture)
        {
            (Glyphs figure, Glyphs ending) = PrintOf(picture.Band);
            float big = (DesignWidth - (2f * PrintInset) - PrintGap) / (figure.Width + (EndingShare * ending.Width));
            float small = EndingShare * big;
            float left = PrintInset - Half;
            float baseline = 130f + (0.5f * CapitalHeight * big);
            for (int lower = RaisedBy; lower >= 0; lower--)
            {
                AddLine(picture.Start, left - (figure.Bearing * big), baseline + lower, big, isUnder: lower > 0);
                AddLine(picture.End, left + (figure.Width * big) + PrintGap - (ending.Bearing * small), baseline - (CapitalHeight * (big - small)) + lower, small, isUnder: lower > 0);
            }
        }

        /// <summary>TOP over its number, both in the tag's middle; a number of three figures is smaller.</summary>
        private void AddTop(PlaceTagPicture picture)
        {
            bool isLong = picture.End.Length > 2;
            float number = isLong ? 83f : 120f;
            float baseline = isLong ? 181f : 194f;
            AddMiddleLine(picture.Start, baseline - (CapitalHeight * number) - 15f, 62f);
            AddMiddleLine(picture.End, baseline, number);
        }

        private void AddLine(string text, float x, float baseline, float size, bool isUnder)
        {
            Label line = LineOf(text, baseline, size);
            line.style.left = At(x, 0f).x;
            line.EnableInClassList(StyleNames.HangingRaised, isUnder);
            Add(line);
        }

        private void AddMiddleLine(string text, float baseline, float size)
        {
            Label line = LineOf(text, baseline, size);
            line.style.left = 0f;
            line.style.right = 0f;
            line.AddToClassList(StyleNames.HangingMiddle);
            Add(line);
        }

        private Label LineOf(string text, float baseline, float size)
        {
            Label line = PaperText.Print(StyleNames.HangingPrint, text);
            line.style.fontSize = size * _unit;
            line.style.top = At(0f, baseline - (Ascent * size)).y;
            return line;
        }

        /// <summary>How wide the print's ink is and how far from its place it begins, in the letters' size, as the font file has them.</summary>
        private static (Glyphs Figure, Glyphs Ending) PrintOf(LeagueBand band) => band switch
        {
            LeagueBand.First => (new Glyphs(0.641f, 0.07f), new Glyphs(1.693f, 0.043f)),
            LeagueBand.Second => (new Glyphs(0.712f, 0.049f), new Glyphs(1.821f, 0.074f)),
            LeagueBand.Third => (new Glyphs(0.729f, 0.042f), new Glyphs(1.757f, 0.074f)),
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Only the three places' print is raised."),
        };

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || _tagInk.Face.a <= 0f || !(layout.width > 0f))
            {
                return;
            }

            Painter2D painter = context.painter2D;
            DrawPapersHole(painter);
            _rope.Draw(painter, BackStrand(), _ink.RopeLine, _ink.RopeBack, _ink.TarpSide);
            DrawShadow(context);
            DrawSide(context);
            Shapes.FillPolygon(context, _face, _face.Length, Vector2.zero, _tagInk.Face);
            if (_material == Material.Canvas)
            {
                DrawFoldsAndHem(painter);
            }

            SetOutline(_inner, EdgeLight / 2f);
            Bevel.Draw(context, _inner, _inner.Length, Vector2.zero, BevelInk.Of(_ink, GroundFade.None), EdgeLight * _unit);
            DrawHole(context);
            _rope.DrawShadow(painter, FrontStrand(new Vector2(5f, 5f)), _ink.Shadow22);
            _rope.Draw(painter, FrontStrand(Vector2.zero), _ink.RopeLine, _ink.Tarp, _ink.RopeBack);
        }

        /// <summary>The hole in the paper that the rope comes out of, with the ring round it.</summary>
        private void DrawPapersHole(Painter2D painter)
        {
            Shapes.FillCircle(painter, At(0f, 1.6f - _cord), 19f * _unit, _ink.TarpSide);
            Shapes.FillCircle(painter, At(0f, -_cord), 19f * _unit, _ink.HoleRing);
            Shapes.FillCircle(painter, At(0f, -_cord), 12f * _unit, _ink.TarpSide);
            Shapes.FillCircle(painter, At(0f, 2f - _cord), 11.4f * _unit, _ink.HoleDark);
        }

        /// <summary>The strand that runs behind the tag, over its upper edge.</summary>
        private Strand BackStrand() => new(
            At(2f, 4f - _cord),
            At(13f, -0.66f * _cord),
            At(11f, -0.5f * _cord),
            At(6f, 10f - Up));

        /// <summary>The strand that comes down in front of the tag to its hole, moved by this much of the design's units.</summary>
        private Strand FrontStrand(Vector2 moved) => new(
            At(moved.x - 2f, moved.y + 4f - _cord),
            At(moved.x - 12f, moved.y - (0.66f * _cord)),
            At(moved.x - 9f, moved.y - (0.3f * _cord)),
            At(moved.x - 3f, moved.y - 6f));

        private void DrawShadow(MeshGenerationContext context)
        {
            switch (_behind)
            {
                case TagBehind.Paper:
                    Shapes.FillPolygon(context, _face, _face.Length, new Vector2(9f, _depth + 9f) * _unit, _ink.Shadow24);
                    break;
                case TagBehind.Ground:
                    DrawSoftShadow(context);
                    Shapes.FillPolygon(context, _face, _face.Length, new Vector2(7f, _depth + 11f) * _unit, _ink.Shadow34);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_behind), _behind, "A tag throws no shadow on this.");
            }
        }

        /// <summary>The soft shadow of the tag with its side: its body's, and under it that of the cut foot, taken in strips as wide as the foot is at each one's middle.</summary>
        private void DrawSoftShadow(MeshGenerationContext context)
        {
            float cutsFrom = Foot - Cut + _depth;
            DrawSoftly(context, Half, -Up, cutsFrom);
            const float strip = Cut / ShadowStrips;
            for (int index = 0; index < ShadowStrips; index++)
            {
                DrawSoftly(context, Half - ((index + 0.5f) * strip), cutsFrom + (index * strip), cutsFrom + ((index + 1) * strip));
            }
        }

        private void DrawSoftly(MeshGenerationContext context, float half, float from, float to)
        {
            Vector2 corner = At(-half, from);
            var part = new Rect(corner, At(half, to) - corner);
            SoftShadow.Draw(context, part, new Vector2(0f, SoftShadowDrop * _unit), SoftShadowDeviation * _unit, _ink.Shadow42);
        }

        /// <summary>The tag's thickness under it: the band's darker colour, a line along the middle of card, and the hazard stripes on concrete.</summary>
        private void DrawSide(MeshGenerationContext context)
        {
            var down = new Vector2(0f, _depth * _unit);
            Shapes.FillPolygon(context, _face, _face.Length, down, _tagInk.Side);
            if (_material == Material.Card)
            {
                Painter2D painter = context.painter2D;
                painter.strokeColor = _ink.TarpSide;
                painter.lineWidth = 1.2f * _unit;
                painter.lineCap = LineCap.Butt;
                painter.lineJoin = LineJoin.Miter;
                painter.BeginPath();
                painter.MoveTo(_face[2] + (down / 2f));
                painter.LineTo(_face[3] + (down / 2f));
                painter.LineTo(_face[4] + (down / 2f));
                painter.LineTo(_face[5] + (down / 2f));
                painter.Stroke();
            }

            if (_material == Material.Concrete)
            {
                DrawStripes(context, _face[2], _face[3], new Vector2(1f, -1f));
                DrawStripes(context, _face[3], _face[4], new Vector2(1f, 1f));
                DrawStripes(context, _face[4], _face[5], new Vector2(1f, 1f));
            }
        }

        /// <summary>Stripes the side under one edge of the foot: dark bands as wide as the light ones between them, across this direction.</summary>
        private void DrawStripes(MeshGenerationContext context, Vector2 a, Vector2 b, Vector2 across)
        {
            var down = new Vector2(0f, _depth * _unit);
            _side[0] = a;
            _side[1] = b;
            _side[2] = b + down;
            _side[3] = a + down;
            Shapes.FillPolygon(context, _side, _side.Length, Vector2.zero, _ink.Hazard);

            across.Normalize();
            Vector2 hole = At(0f, 0f);
            float pitch = StripePitch * _unit;
            float from = float.PositiveInfinity;
            float to = float.NegativeInfinity;
            foreach (Vector2 corner in _side)
            {
                float at = Vector2.Dot(corner - hole, across);
                from = Mathf.Min(from, at);
                to = Mathf.Max(to, at);
            }

            // Long enough for a band to cross the whole tag.
            Vector2 along = Vector2.Perpendicular(across) * (2f * DesignWidth * _unit);
            for (float at = Mathf.Floor(from / pitch) * pitch; at < to; at += pitch)
            {
                Vector2 start = hole + (across * at);
                Vector2 end = start + (across * (pitch / 2f));
                _stripe[0] = start - along;
                _stripe[1] = start + along;
                _stripe[2] = end + along;
                _stripe[3] = end - along;
                Vector2[] seen = Shapes.ClipToConvex(_stripe, _side, _side.Length);
                if (seen.Length > 2)
                {
                    Shapes.FillPolygon(context, seen, seen.Length, Vector2.zero, _ink.Mark);
                }
            }
        }

        /// <summary>The tarp's two folds across the tag, and the stitched hem along its edge.</summary>
        private void DrawFoldsAndHem(Painter2D painter)
        {
            const float side = Half - HemDepth;
            painter.strokeColor = _ink.TarpFold;
            painter.lineWidth = 3.4f * _unit;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.MoveTo(At(-side, 60f));
            painter.QuadraticCurveTo(At(-0.2f * Half, 34f), At(side, 48f));
            painter.MoveTo(At(-side, 176f));
            painter.QuadraticCurveTo(At(-0.1f * Half, 214f), At(side, 196f));
            painter.Stroke();

            SetOutline(_inner, HemDepth);
            painter.strokeColor = _ink.TarpStitch;
            painter.lineWidth = 2.4f * _unit;
            painter.lineCap = LineCap.Butt;
            Shapes.StrokeDashedPolygon(painter, _inner, _inner.Length, Vector2.zero, 7f * _unit, 5.4f * _unit);
        }

        /// <summary>The tag's hole with the tag's own thickness along its top; canvas has an eyelet round it, and card a pasted ring.</summary>
        private void DrawHole(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            if (_material is Material.Canvas or Material.Card)
            {
                bool isCard = _material == Material.Card;
                Shapes.FillCircle(painter, At(0f, RingDepth), RingRadius * _unit, isCard ? _ink.TarpSide : _ink.RopeLine);
                Shapes.FillCircle(painter, At(0f, 0f), RingRadius * _unit, isCard ? _ink.HoleRing : _ink.RopeBack);
            }

            Shapes.FillCircle(painter, At(0f, 0f), HoleRadius * _unit, _ink.HoleDark);
            _crescent.Fill(context, At(0f, 0f), HoleRadius * _unit, HoleDepth * _unit, _material == Material.Card ? _ink.TarpSide : _tagInk.Side);
        }

        /// <summary>A run of print: its ink's width and how far from the run's place the ink begins, in the letters' size.</summary>
        private readonly struct Glyphs
        {
            public Glyphs(float width, float bearing)
            {
                Width = width;
                Bearing = bearing;
            }

            public float Width { get; }

            public float Bearing { get; }
        }
    }
}
