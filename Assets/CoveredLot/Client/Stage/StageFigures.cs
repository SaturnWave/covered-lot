using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Stage
{
    /// <summary>A figure of the stage that draws itself over the whole stage, in the stage's own coordinates.</summary>
    public abstract class StageLayer : VisualElement
    {
        protected StageLayer(Ink ink)
        {
            Ink = ink;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            style.right = 0;
            style.bottom = 0;
            generateVisualContent += context =>
            {
                if (Ink.IsResolved)
                {
                    Draw(context.painter2D, context);
                }
            };
        }

        protected Ink Ink { get; }

        protected abstract void Draw(Painter2D painter, MeshGenerationContext context);
    }

    /// <summary>
    /// The concrete slab the lot sits on (the prototype's drawFloor): its two hard shadows, its front face 9 units deep with a
    /// lip, its top with a rim of light, the painted lines between the cells and the dashed line round the lot.
    /// </summary>
    public sealed class SlabFigure : StageLayer
    {
        private Option<LotGeometry> _geometry;
        private LotSize _size;

        public SlabFigure(Ink ink)
            : base(ink)
        {
        }

        public void Show(LotGeometry geometry, LotSize size)
        {
            _geometry = Option.Some(geometry);
            _size = size;
            MarkDirtyRepaint();
        }

        protected override void Draw(Painter2D painter, MeshGenerationContext context)
        {
            if (!_geometry.TryGet(out LotGeometry? geometry))
            {
                return;
            }

            PanelRect lot = geometry.Lot;
            float ox = lot.X.Value;
            float oy = lot.Y.Value;
            float ow = lot.Size.Width.Value;
            float oh = lot.Size.Height.Value;
            float c = geometry.Cell;
            float pad = geometry.Pad;
            const float face = 9f;
            float x = ox - pad;
            float y = oy - pad;
            float w = ow + (2f * pad);
            float h = oh + (2f * pad);
            Shapes.FillRect(painter, x + 6f, y + face + 14f, w - 12f, h, Ink.Shadow22);
            Shapes.FillRect(painter, x + 2f, y + face + 6f, w - 4f, h, Ink.Shadow32);
            Shapes.FillRect(painter, x, y + 4f, w, h + face - 4f, Ink.SlabFace);
            Shapes.FillRect(painter, x, y + h, w, 1.5f, Ink.SlabLip);
            Shapes.FillRect(painter, x, y, w, h, Ink.SlabTop);
            Shapes.FillRect(painter, x, y, w, 2f, Ink.SlabRim);
            for (int column = 1; column < _size.Width; column++)
            {
                Shapes.FillRect(painter, ox + (column * c) - 0.75f, oy, 1.5f, oh, Ink.SlabLine);
            }

            for (int row = 1; row < _size.Height; row++)
            {
                Shapes.FillRect(painter, ox, oy + (row * c) - 0.75f, ow, 1.5f, Ink.SlabLine);
            }

            painter.strokeColor = Ink.SlabDash;
            painter.lineWidth = 1.5f;
            var corners = new[] { new Vector2(ox, oy), new Vector2(ox + ow, oy), new Vector2(ox + ow, oy + oh), new Vector2(ox, oy + oh) };
            Shapes.StrokeDashedPolygon(painter, corners, 4, Vector2.zero, 6f, 5f);
        }
    }

    /// <summary>
    /// The concrete pillars (the prototype's drawPillar): each a square column, 60% of its cell, with a hard shadow, a dark
    /// side whose foot is painted with hazard stripes, a bevelled top and a ring inset on it.
    /// </summary>
    public sealed class PillarsFigure : StageLayer
    {
        private readonly List<Vector2> _centres = new();
        private readonly Vector2[] _stripe = new Vector2[4];
        private readonly Gradient _bevel = new();
        private float _side;
        private float _depth;
        private GroundFade _fade = GroundFade.None;
        private float _shows = 1f;

        public PillarsFigure(Ink ink)
            : base(ink)
        {
        }

        /// <summary>The centres of the pillars drawn now, each its cell's centre.</summary>
        public IReadOnlyList<Vector2> Centres => _centres;

        /// <summary>The side of each pillar's square column, in units.</summary>
        public float Side => _side;

        /// <summary>
        /// How much of the pillars shows as their layer fades over the lot's floor, 1 for all of it (a lost level fades it to
        /// 30%, the prototype's fail): their colours are mixed toward the floor's, so that the layer fades as one, its hazard
        /// stripes and ring kept as clear as the pillar they are painted on.
        /// </summary>
        public float Shows
        {
            get => _shows;
            set
            {
                if (Mathf.Approximately(value, _shows))
                {
                    return;
                }

                _shows = value;
                _fade = value < 1f ? new GroundFade(Ink.SlabTop, value) : GroundFade.None;
                MarkDirtyRepaint();
            }
        }

        public void Show(LotGeometry geometry, IEnumerable<GridCell> cells)
        {
            _centres.Clear();
            foreach (GridCell cell in cells)
            {
                PanelRect rect = geometry.CellRect(cell);
                _centres.Add(new Vector2(rect.X.Value + (geometry.Cell / 2f), rect.Y.Value + (geometry.Cell / 2f)));
            }

            _side = geometry.PillarSide;
            _depth = geometry.Depth + 3f;
            MarkDirtyRepaint();
        }

        protected override void Draw(Painter2D painter, MeshGenerationContext context)
        {
            float s = _side;
            float d = _depth;
            foreach (Vector2 c in _centres)
            {
                Shapes.FillRect(painter, c.x - (s / 2f) + 2f, c.y - (s / 2f) + d + 3f, s, s, _fade.Of(Ink.Shadow35));
                Shapes.FillRect(painter, c.x - (s / 2f), c.y - (s / 2f) + d - 1f, s, s, _fade.Of(Ink.PillarSide));
                DrawHazard(painter, c.x - (s / 2f), c.y + (s / 2f) - 1f, s, d, c);
                Shapes.FillRect(painter, c.x - (s / 2f), c.y - (s / 2f), s, s, _fade.Of(Ink.PillarTop));
                Color bevelTop = _fade.Of(Ink.BevelTop);
                Color bevelClear = _fade.Of(Ink.BevelClear);
                Color bevelBottom = _fade.Of(Ink.BevelBottom);
                _bevel.SetKeys(
                    new[] { new GradientColorKey(bevelTop, 0f), new GradientColorKey(bevelClear, 0.34f), new GradientColorKey(bevelBottom, 1f) },
                    new[] { new GradientAlphaKey(bevelTop.a, 0f), new GradientAlphaKey(bevelClear.a, 0.34f), new GradientAlphaKey(bevelBottom.a, 1f) });
                painter.strokeFillGradient = FillGradient.MakeLinearGradient(_bevel, new Vector2(c.x, c.y - (s / 2f)), new Vector2(c.x, c.y + (s / 2f)), AddressMode.Clamp);
                painter.lineWidth = 1.6f;
                painter.BeginPath();
                painter.MoveTo(new Vector2(c.x - (s / 2f), c.y - (s / 2f)));
                painter.LineTo(new Vector2(c.x + (s / 2f), c.y - (s / 2f)));
                painter.LineTo(new Vector2(c.x + (s / 2f), c.y + (s / 2f)));
                painter.LineTo(new Vector2(c.x - (s / 2f), c.y + (s / 2f)));
                painter.ClosePath();
                painter.Stroke();
                painter.strokeFillGradient = default;
                Shapes.StrokeRect(painter, c.x - (s / 2f) + (s * 0.22f), c.y - (s / 2f) + (s * 0.22f), s * 0.56f, s * 0.56f, _fade.Of(Ink.PillarRing), 1.5f);
            }
        }

        /// <summary>The foot's hazard stripes: the prototype's 8-unit pattern turned 45 degrees about the pillar's centre, 4 dark, 4 light.</summary>
        private void DrawHazard(Painter2D painter, float x, float y, float w, float h, Vector2 origin)
        {
            Shapes.FillRect(painter, x, y, w, h, _fade.Of(Ink.Hazard));
            painter.BeginPath();
            painter.MoveTo(new Vector2(x, y));
            painter.LineTo(new Vector2(x + w, y));
            painter.LineTo(new Vector2(x + w, y + h));
            painter.LineTo(new Vector2(x, y + h));
            painter.ClosePath();
            painter.PushClip();
            const float root2 = 1.41421356f;
            float lowest = ((x - origin.x) + (y - origin.y)) / root2;
            float highest = ((x + w - origin.x) + (y + h - origin.y)) / root2;
            for (float band = Mathf.Floor(lowest / 8f) * 8f; band < highest; band += 8f)
            {
                float a = band * root2;
                float b = (band + 4f) * root2;
                float top = y - origin.y;
                float bottom = y + h - origin.y;
                _stripe[0] = new Vector2(a - top, top) + origin;
                _stripe[1] = new Vector2(b - top, top) + origin;
                _stripe[2] = new Vector2(b - bottom, bottom) + origin;
                _stripe[3] = new Vector2(a - bottom, bottom) + origin;
                Shapes.FillPolygon(painter, _stripe, 4, Vector2.zero, _fade.Of(Ink.Mark));
            }

            painter.PopClip();
        }
    }

    /// <summary>
    /// The exit dock (the prototype's drawBays): a heavy rail with its shadow and front face, a square well for each bay with
    /// a shaded rim, the red PAR flag after the par's last well, the next well outlined while a slide is armed, and every
    /// full well flashing red as a level is lost.
    /// </summary>
    public sealed class RailFigure : StageLayer
    {
        private readonly Label _par = new();
        private Option<BayRailGeometry> _rail;
        private Option<float> _pole;
        private int _armedWell = -1;
        private int _flashing;
        private float _flash;

        public RailFigure(Ink ink)
            : base(ink)
        {
            _par.AddToClassList(StyleNames.ParFlag);
            _par.pickingMode = PickingMode.Ignore;
            Add(_par);
        }

        public void Show(BayRailGeometry rail, Option<HorizontalPanelUnits> pole, string parWord)
        {
            _rail = Option.Some(rail);
            _pole = pole.TryGet(out HorizontalPanelUnits x) ? Option.Some((float)x.Value) : Option.None<float>();
            _par.text = parWord;
            _par.style.display = _pole.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (_pole.TryGet(out float at))
            {
                _par.style.left = at + 5f;
                _par.style.top = rail.Rail.Y.Value - 13f;
            }

            _armedWell = -1;
            _flashing = 0;
            MarkDirtyRepaint();
        }

        /// <summary>Outlines the well at this place, or none (-1).</summary>
        public void Arm(int well)
        {
            if (_armedWell != well)
            {
                _armedWell = well;
                MarkDirtyRepaint();
            }
        }

        /// <summary>Flashes the first count wells at this strength, 0 to 1.</summary>
        public void Flash(int count, float strength)
        {
            _flashing = count;
            _flash = strength;
            MarkDirtyRepaint();
        }

        protected override void Draw(Painter2D painter, MeshGenerationContext context)
        {
            if (!_rail.TryGet(out BayRailGeometry? rail))
            {
                return;
            }

            const float face = 7f;
            float x = rail.Rail.X.Value;
            float y = rail.Rail.Y.Value;
            float w = rail.Rail.Size.Width.Value;
            float h = rail.Rail.Size.Height.Value;
            float s = rail.Well;
            Shapes.FillRect(painter, x + 3f, y + face + 8f, w - 6f, h, Ink.Shadow35);
            Shapes.FillRect(painter, x, y + 4f, w, h + face - 4f, Ink.RailFace);
            Shapes.FillRect(painter, x, y, w, h, Ink.RailTop);
            Shapes.FillRect(painter, x, y, w, 2f, Ink.RailRim);
            for (int place = 0; place < rail.Bays; place++)
            {
                PanelRect well = rail.WellAt(place);
                float wx = well.X.Value;
                float wy = well.Y.Value;
                Shapes.FillRect(painter, wx, wy, s, s, Ink.Well);
                Shapes.FillRect(painter, wx, wy, s, 5f, Ink.WellShade);
                Shapes.FillRect(painter, wx, wy + s - 1.5f, s, 1.5f, Ink.WellLip);
            }

            if (_pole.TryGet(out float pole))
            {
                Shapes.FillRect(painter, pole - 1.5f, y - 13f, 3f, h + 13f, Ink.Accent);
                var flag = new[]
                {
                    new Vector2(pole + 1.5f, y - 13f), new Vector2(pole + 34f, y - 13f), new Vector2(pole + 29f, y - 5.5f),
                    new Vector2(pole + 34f, y + 2f), new Vector2(pole + 1.5f, y + 2f),
                };
                Shapes.FillPolygon(painter, flag, 5, Vector2.zero, Ink.Accent);
            }

            if (_armedWell >= 0 && _armedWell < rail.Bays)
            {
                PanelRect well = rail.WellAt(_armedWell);
                float inset = s - 2f;
                float cx = well.X.Value + (s / 2f);
                float cy = well.Y.Value + (s / 2f);
                Shapes.StrokeRect(painter, cx - (inset / 2f), cy - (inset / 2f), inset, inset, Ink.Accent, 3f);
            }

            if (_flashing > 0 && _flash > 0f)
            {
                Color red = Ink.Accent;
                red.a *= _flash;
                for (int place = 0; place < _flashing && place < rail.Bays; place++)
                {
                    PanelRect well = rail.WellAt(place);
                    float z = s + 2f;
                    float cx = well.X.Value + (s / 2f);
                    float cy = well.Y.Value + (s / 2f);
                    Shapes.StrokeRect(painter, cx - (z / 2f), cy - (z / 2f), z, z, red, 3f);
                }
            }
        }
    }

    /// <summary>
    /// The ahead links of a level's tags (the prototype's drawLinks): from the tagged piece's front cell to the cell of the
    /// piece ahead of it, a white line under an ink one, a small square at the far end, and at the near end a white disc
    /// with an equals sign, struck through when the tag says the colours differ.
    /// </summary>
    public sealed class LinksFigure : StageLayer
    {
        private readonly List<(Vector2 From, Vector2 To, bool Same)> _links = new();
        private float _radius;

        public LinksFigure(Ink ink)
            : base(ink)
        {
        }

        /// <summary>The links drawn now: each from the centre of the tagged piece's front cell to the centre of the cell ahead, and whether its sign says the same colour.</summary>
        public IReadOnlyList<(Vector2 From, Vector2 To, bool Same)> Shown => _links;

        public void Show(LotGeometry geometry, ReadOnlyArray<AheadLinkPicture> links)
        {
            _links.Clear();
            foreach (AheadLinkPicture link in links)
            {
                _links.Add((Centre(geometry, link.From), Centre(geometry, link.To), link.Same));
            }

            _radius = Mathf.Max(10f, geometry.Cell * 0.21f);
            MarkDirtyRepaint();
        }

        protected override void Draw(Painter2D painter, MeshGenerationContext context)
        {
            foreach ((Vector2 from, Vector2 to, bool same) in _links)
            {
                Line(painter, from, to, Ink.White, 6f);
                Line(painter, from, to, Ink.Ink900, 2f);
                Shapes.FillRect(painter, to.x - 4.5f, to.y - 4.5f, 9f, 9f, Ink.Ink900);
                Shapes.StrokeRect(painter, to.x - 4.5f, to.y - 4.5f, 9f, 9f, Ink.White, 1.5f);
                Shapes.FillCircle(painter, from, _radius, Ink.White);
                painter.strokeColor = Ink.Ink900;
                painter.lineWidth = 2f;
                painter.BeginPath();
                Shapes.Circle(painter, from, _radius);
                painter.Stroke();
                float bar = _radius * 0.5f;
                float gap = _radius * 0.2f;
                float weight = Mathf.Max(1.6f, _radius * 0.16f);
                Line(painter, from + new Vector2(-bar, -gap), from + new Vector2(bar, -gap), Ink.Ink900, weight);
                Line(painter, from + new Vector2(-bar, gap), from + new Vector2(bar, gap), Ink.Ink900, weight);
                if (!same)
                {
                    Line(painter, from + new Vector2(bar * 0.45f, -bar * 0.95f), from + new Vector2(-bar * 0.45f, bar * 0.95f), Ink.Ink900, weight);
                }
            }
        }

        private static Vector2 Centre(LotGeometry geometry, GridCell cell)
        {
            PanelRect rect = geometry.CellRect(cell);
            return new Vector2(rect.X.Value + (geometry.Cell / 2f), rect.Y.Value + (geometry.Cell / 2f));
        }

        private static void Line(Painter2D painter, Vector2 a, Vector2 b, Color colour, float width)
        {
            painter.strokeColor = colour;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Butt;
            painter.BeginPath();
            painter.MoveTo(a);
            painter.LineTo(b);
            painter.Stroke();
        }
    }

    /// <summary>
    /// The lane a slide shows (the prototype's showLane): from the piece's front to the lot's edge, a dotted cream line on a
    /// dark case, solid once the slide is armed, and two chevrons at the edge, red when armed.
    /// </summary>
    public sealed class LaneFigure : StageLayer
    {
        /// <summary>The dark case's width under the cream line.</summary>
        private const float CaseWidth = 5f;

        /// <summary>A lane shorter than this is drawn as its round caps alone: a dot.</summary>
        private const float ShortestStroke = 0.01f;

        private Vector2 _from;
        private Vector2 _to;
        private Vector2 _direction;
        private bool _armed;
        private bool _shown;

        public LaneFigure(Ink ink)
            : base(ink)
        {
        }

        public void Show(Vector2 from, Vector2 to, Vector2 direction, bool armed)
        {
            _from = from;
            _to = to;
            _direction = direction;
            _armed = armed;
            _shown = true;
            MarkDirtyRepaint();
        }

        public void Hide()
        {
            if (_shown)
            {
                _shown = false;
                MarkDirtyRepaint();
            }
        }

        protected override void Draw(Painter2D painter, MeshGenerationContext context)
        {
            if (!_shown)
            {
                return;
            }

            float line = _armed ? 3f : 2.5f;
            if (Vector2.Distance(_from, _to) < ShortestStroke)
            {
                // A piece on the lot's edge has a lane of no length, which the painter strokes as nothing: the prototype's
                // round caps leave a cream dot on its dark case there, the lane's start.
                Shapes.FillCircle(painter, _from, CaseWidth / 2f, Ink.Shadow35);
                Shapes.FillCircle(painter, _from, line / 2f, Ink.Cream);
            }
            else
            {
                DrawLine(painter, line);
            }

            DrawGate(painter);
        }

        private void DrawLine(Painter2D painter, float line)
        {
            painter.lineCap = LineCap.Round;
            painter.strokeColor = Ink.Shadow35;
            painter.lineWidth = CaseWidth;
            painter.BeginPath();
            painter.MoveTo(_from);
            painter.LineTo(_to);
            painter.Stroke();
            painter.strokeColor = Ink.Cream;
            painter.lineWidth = line;
            if (_armed)
            {
                painter.BeginPath();
                painter.MoveTo(_from);
                painter.LineTo(_to);
                painter.Stroke();
            }
            else
            {
                Shapes.StrokeDashedLine(painter, _from, _to, 1f, 7f);
            }

            painter.lineCap = LineCap.Butt;
        }

        /// <summary>The two chevrons past the lot's edge, cream at half strength, red once the slide is armed.</summary>
        private void DrawGate(Painter2D painter)
        {
            const float arm = 6f;
            Vector2 tip = _to + (_direction * 6f);
            var across = new Vector2(-_direction.y, _direction.x);
            Color gate = _armed ? Ink.Accent : Ink.Cream;
            if (!_armed)
            {
                gate.a *= 0.5f;
            }

            painter.strokeColor = gate;
            painter.lineWidth = 3f;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            for (int chevron = 0; chevron < 2; chevron++)
            {
                Vector2 point = tip + (_direction * (chevron * 8f));
                painter.MoveTo(point - (_direction * arm) + (across * arm));
                painter.LineTo(point);
                painter.LineTo(point - (_direction * arm) - (across * arm));
            }

            painter.Stroke();
            painter.lineCap = LineCap.Butt;
            painter.lineJoin = LineJoin.Miter;
        }
    }

    /// <summary>A rectangle's outline drawn round a box: the blocker's ring, two outlines, a dark case and a red line.</summary>
    public sealed class RingFigure : VisualElement
    {
        private readonly Ink _ink;

        public RingFigure(Ink ink, float x, float y, float w, float h)
        {
            _ink = ink;
            pickingMode = PickingMode.Ignore;
            usageHints = UsageHints.DynamicTransform;
            style.position = Position.Absolute;
            style.left = x;
            style.top = y;
            style.width = w;
            style.height = h;
            generateVisualContent += context =>
            {
                if (!_ink.IsResolved)
                {
                    return;
                }

                Shapes.StrokeRect(context.painter2D, 0f, 0f, w, h, _ink.Shadow40, 5f);
                Shapes.StrokeRect(context.painter2D, 0f, 0f, w, h, _ink.Accent, 2.5f);
            };
        }
    }

    /// <summary>Corner brackets round boxes (the prototype's brackets): the ledger highlight's in cream, the marked tarp's in red.</summary>
    public sealed class BracketsFigure : VisualElement
    {
        private readonly Ink _ink;
        private readonly List<Rect> _boxes = new();
        private readonly bool _accent;
        private readonly float _arm;

        public BracketsFigure(Ink ink, bool accent, float arm)
        {
            _ink = ink;
            _accent = accent;
            _arm = arm;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            style.right = 0;
            style.bottom = 0;
            generateVisualContent += Draw;
        }

        /// <summary>How many boxes the brackets stand round now.</summary>
        public int Boxes => _boxes.Count;

        public void Show(IEnumerable<Rect> boxes)
        {
            _boxes.Clear();
            _boxes.AddRange(boxes);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            painter.strokeColor = _accent ? _ink.Accent : _ink.Cream;
            painter.lineWidth = 3f;
            painter.lineCap = LineCap.Butt;
            painter.lineJoin = LineJoin.Miter;
            float a = _arm;
            foreach (Rect box in _boxes)
            {
                float x = box.x;
                float y = box.y;
                float w = box.width;
                float h = box.height;
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, y + a));
                painter.LineTo(new Vector2(x, y));
                painter.LineTo(new Vector2(x + a, y));
                painter.MoveTo(new Vector2(x + w - a, y));
                painter.LineTo(new Vector2(x + w, y));
                painter.LineTo(new Vector2(x + w, y + a));
                painter.MoveTo(new Vector2(x + w, y + h - a));
                painter.LineTo(new Vector2(x + w, y + h));
                painter.LineTo(new Vector2(x + w - a, y + h));
                painter.MoveTo(new Vector2(x + a, y + h));
                painter.LineTo(new Vector2(x, y + h));
                painter.LineTo(new Vector2(x, y + h - a));
                painter.Stroke();
            }
        }
    }

    /// <summary>Insight's pick: a dashed red outline round each tarp that can still be lifted.</summary>
    public sealed class PickFigure : VisualElement
    {
        private readonly Ink _ink;
        private readonly List<Rect> _boxes = new();

        public PickFigure(Ink ink)
        {
            _ink = ink;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            style.right = 0;
            style.bottom = 0;
            generateVisualContent += Draw;
        }

        public void Show(IEnumerable<Rect> boxes)
        {
            _boxes.Clear();
            _boxes.AddRange(boxes);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            painter.strokeColor = _ink.Accent;
            painter.lineWidth = 2.5f;
            var corners = new Vector2[4];
            foreach (Rect box in _boxes)
            {
                corners[0] = new Vector2(box.xMin, box.yMin);
                corners[1] = new Vector2(box.xMax, box.yMin);
                corners[2] = new Vector2(box.xMax, box.yMax);
                corners[3] = new Vector2(box.xMin, box.yMax);
                Shapes.StrokeDashedPolygon(painter, corners, 4, Vector2.zero, 7f, 5f);
            }
        }
    }

    /// <summary>The kinds of a particle: a confetti square of a burst, or a puff of dust.</summary>
    public enum ParticleKind
    {
        Square,
        Puff,
    }

    /// <summary>One particle of a burst or of dust, drawn once and moved by its transform.</summary>
    public sealed class ParticleFigure : VisualElement
    {
        private Color _colour;
        private ParticleKind _kind;

        public ParticleFigure()
        {
            pickingMode = PickingMode.Ignore;
            usageHints = UsageHints.DynamicTransform;
            style.position = Position.Absolute;
            generateVisualContent += Draw;
        }

        /// <summary>Makes the particle a square or a puff of this size and colour, centred on the point.</summary>
        public void Set(ParticleKind kind, float size, Color colour, Vector2 at)
        {
            _kind = kind;
            _colour = colour;
            style.left = at.x - (size / 2f);
            style.top = at.y - (size / 2f);
            style.width = size;
            style.height = size;
            style.translate = new Translate(0, 0);
            style.rotate = new Rotate(Angle.Degrees(0f));
            style.scale = new Scale(Vector2.one);
            style.opacity = 1f;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float size = resolvedStyle.width;
            if (size <= 0f || _colour.a <= 0f)
            {
                return;
            }

            if (_kind == ParticleKind.Square)
            {
                Shapes.FillRect(context.painter2D, 0f, 0f, size, size, _colour);
            }
            else
            {
                Shapes.FillCircle(context.painter2D, new Vector2(size / 2f, size / 2f), size / 2f, _colour);
            }
        }
    }

    /// <summary>
    /// What the stage draws for a moment and then drops: the five sparks of a bump (the prototype's contact) and the
    /// shrinking ring of an autoplay touch, each redrawn as it grows or shrinks.
    /// </summary>
    public sealed class FlashFigure : VisualElement
    {
        private readonly Ink _ink;
        private Vector2 _at;
        private Vector2 _away;
        private float _radius;
        private bool _sparks;

        public FlashFigure(Ink ink)
        {
            _ink = ink;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            style.right = 0;
            style.bottom = 0;
            generateVisualContent += Draw;
        }

        /// <summary>The sparks of a bump at the point, flying back from the direction the piece moved in, grown by the scale.</summary>
        public void Sparks(Vector2 at, Vector2 moving, float grow, float opacity)
        {
            _sparks = true;
            _at = at;
            _away = moving;
            _radius = grow;
            style.opacity = opacity;
            MarkDirtyRepaint();
        }

        /// <summary>A touch's ring of this radius at the point.</summary>
        public void Ring(Vector2 at, float radius, float opacity)
        {
            _sparks = false;
            _at = at;
            _radius = radius;
            style.opacity = opacity;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            painter.strokeColor = _ink.Cream;
            if (_sparks)
            {
                painter.lineWidth = 2.2f;
                painter.lineCap = LineCap.Round;
                painter.BeginPath();
                float back = Mathf.Atan2(-_away.y, -_away.x);
                for (int spark = 0; spark < 5; spark++)
                {
                    float angle = back + ((spark - 2) * 0.55f);
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    painter.MoveTo(_at + (direction * 4f * _radius));
                    painter.LineTo(_at + (direction * 11f * _radius));
                }

                painter.Stroke();
                return;
            }

            painter.lineWidth = 2.5f;
            painter.BeginPath();
            Shapes.Circle(painter, _at, _radius);
            painter.Stroke();
        }
    }
}
