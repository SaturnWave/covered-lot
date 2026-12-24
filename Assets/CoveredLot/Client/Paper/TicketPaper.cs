using System;
using CoveredLot.Client.Drawing;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The paper of a ticket (docs/design-q198/pick/a.css, ".pap" and ".part"): a cream sheet made of stubs, its corners cut,
    /// a dashed tear line with a notch at each end where two stubs meet, a darker edge 2 units under it and a soft shadow on
    /// the ground. The stubs are elements anywhere inside the paper, which their styles lay out; the paper draws them all
    /// under its content from where they lie, so that no ground shows between two that meet. One of them may have gone dull,
    /// as the half of a duel that lost is, and one may be missing: not printed yet, or torn out.
    /// </summary>
    public sealed class TicketPaper : VisualElement
    {
        /// <summary>The colour of the shadow under a paper that has one of its own in the sheet.</summary>
        internal static readonly CustomStyleProperty<Color> ShadowProperty = new("--cl-paper-shadow");

        /// <summary>How far the paper's darker edge shows below it.</summary>
        private const float EdgeDepth = 2f;

        private const float TearThickness = 2f;

        /// <summary>Two edges this near are one, as layout rounds to the display's pixels.</summary>
        private const float Near = 0.5f;

        /// <summary>The share of the box that the stubs of a whole paper fill; what they lack of it is the layout's rounding.</summary>
        private const float WholeShare = 0.99f;

        /// <summary>A torn head or foot: so many teeth across the paper, each so deep (docs/design-q198/pick/a.css, "Torn edges").</summary>
        private const int EndTeeth = 26;
        private const float EndToothDepth = 7f;

        /// <summary>A torn side (docs/design-q198/pick/a.css, ".torn-r").</summary>
        private const int SideTeeth = 8;

        /// <summary>The teeth along a side, and along the edges of a stub torn out, one to so many units (docs/design-q198/pick/result.html, "teeth").</summary>
        private const float ToothDepth = 5f;
        private const float ToothWidth = 10f;

        /// <summary>How far before the teeth a tear line ends.</summary>
        private const float TearEndsBefore = 6f;

        private readonly Ink _ink;
        private readonly PaperCut _cut;
        private VisualElement[] _stubs = { };
        private Option<VisualElement> _missing = Option.None<VisualElement>();
        private MissingStub _missingAs;
        private Option<Color> _shadow = Option.None<Color>();

        /// <summary>Where each stub lies on the paper, as the drawing under way has read it.</summary>
        private Rect[] _places = { };

        /// <summary>Where the missing one would lie; no size at all on a whole paper.</summary>
        private Rect _gap;

        /// <summary>The outline of the stub that is drawn next: its points, and how many there are.</summary>
        private Vector2[] _outline = new Vector2[16];
        private int _points;

        /// <param name="className">The class that gives the paper its size and lays its stubs out.</param>
        public TicketPaper(Ink ink, PaperCut cut, string className)
        {
            _ink = ink;
            _cut = cut;
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(Redraw);
            RegisterCallback<CustomStyleResolvedEvent>(ReadTheShadow);
        }

        /// <summary>How the paper ends at its head.</summary>
        public PaperEdge Head { get; set; } = PaperEdge.Cut;

        /// <summary>How the paper ends at its foot.</summary>
        public PaperEdge Foot { get; set; } = PaperEdge.Cut;

        /// <summary>Whether what stood at the paper's right side has been torn off it, which leaves teeth there.</summary>
        public bool IsTornAtTheRight { get; set; }

        /// <summary>
        /// Whether the paper is a stub that has been torn off another one, whose head it lay under and which had more to the
        /// right of it: it has teeth along its head and its right side, as that one has where it was.
        /// </summary>
        public bool IsAStubTornOff { get; set; }

        /// <summary>The stub whose paper has gone dull; None on a paper that is all fresh.</summary>
        public Option<VisualElement> Dull { get; set; }

        /// <summary>The stub whose tear lines are darker, as those between the halves of a duel are; None on other papers.</summary>
        public Option<VisualElement> DarklyTorn { get; set; }

        /// <summary>
        /// Whether two stubs that meet at a third one's side are notched there too, or run up to it whole, which leaves no
        /// hole inside a paper's face.
        /// </summary>
        public bool NotchesInside { get; set; } = true;

        private bool IsTornOut => _missing.HasValue && _missingAs == MissingStub.TornOut;

        private Color Shadow => _shadow.Or(_ink.Shadow50);

        /// <summary>
        /// Makes the paper of these stubs, each an element inside it, or the paper itself for a sheet of one stub. A stub that
        /// is not shown is left out.
        /// </summary>
        public void MakeOf(params VisualElement[] stubs)
        {
            foreach (VisualElement stub in stubs)
            {
                MustLieOnThePaper(stub, nameof(stubs));
            }

            foreach (VisualElement stub in _stubs)
            {
                stub.UnregisterCallback<GeometryChangedEvent>(Redraw);
            }

            _stubs = stubs;
            _places = new Rect[stubs.Length];
            foreach (VisualElement stub in _stubs)
            {
                stub.RegisterCallback<GeometryChangedEvent>(Redraw);
            }

            MarkDirtyRepaint();
        }

        /// <summary>
        /// Leaves one stub out of the paper, whose place this element inside it keeps: one that is not printed yet, whose shape
        /// is dashed on the ground, or one that was torn out, which leaves teeth along the edges the others shared with it.
        /// </summary>
        public void LeaveOut(VisualElement stub, MissingStub missing)
        {
            MustLieOnThePaper(stub, nameof(stub));
            if (_missing.TryGet(out VisualElement? before))
            {
                before.UnregisterCallback<GeometryChangedEvent>(Redraw);
            }

            _missing = Option.Some(stub);
            _missingAs = missing;
            stub.RegisterCallback<GeometryChangedEvent>(Redraw);
            MarkDirtyRepaint();
        }

        private void MustLieOnThePaper(VisualElement stub, string argument)
        {
            if (stub != this && !Contains(stub))
            {
                throw new ArgumentException("A paper is made of what lies on it.", argument);
            }
        }

        private void ReadTheShadow(CustomStyleResolvedEvent resolved)
        {
            _shadow = resolved.customStyle.TryGetValue(ShadowProperty, out Color shadow) ? Option.Some(shadow) : Option.None<Color>();
            MarkDirtyRepaint();
        }

        private void Redraw(GeometryChangedEvent changed) => MarkDirtyRepaint();

        private void Draw(MeshGenerationContext context)
        {
            var paper = new Rect(0f, 0f, layout.width, layout.height);
            if (!_ink.IsResolved || !(paper.width > 0f) || !(paper.height > 0f))
            {
                return;
            }

            for (int stub = 0; stub < _stubs.Length; stub++)
            {
                _places[stub] = PlaceOf(_stubs[stub]);
            }

            _gap = _missing.TryGet(out VisualElement? missing) ? PlaceOf(missing) : Rect.zero;
            DrawShadow(context, paper);
            FillStubs(context, paper, new Vector2(0f, EdgeDepth), _ => _ink.PaperSide);
            FillStubs(context, paper, Vector2.zero, ColourOf);
            JoinStubs(context.painter2D);
            DrawTears(context.painter2D, paper);
            if (IsShown(_gap) && !IsTornOut)
            {
                DrawFreePlace(context, paper);
            }
        }

        private Color ColourOf(VisualElement stub) => IsIn(Dull, stub) ? _ink.DullPaper : _ink.Cream;

        /// <summary>
        /// The paper's shadow: its box's where the stubs fill it, and else each stub's own, which together are as the shadow
        /// of the whole shape is.
        /// </summary>
        private void DrawShadow(MeshGenerationContext context, Rect paper)
        {
            float filled = 0f;
            foreach (Rect stub in _places)
            {
                filled += IsShown(stub) ? stub.width * stub.height : 0f;
            }

            var drop = new Vector2(0f, _cut.ShadowDrop);
            if (filled >= WholeShare * paper.width * paper.height)
            {
                SoftShadow.Draw(context, paper, drop, _cut.ShadowDeviation, Shadow);
                return;
            }

            foreach (Rect stub in _places)
            {
                if (IsShown(stub))
                {
                    SoftShadow.Draw(context, stub, drop, _cut.ShadowDeviation, Shadow);
                }
            }
        }

        private void FillStubs(MeshGenerationContext context, Rect paper, Vector2 offset, Func<VisualElement, Color> colourOf)
        {
            for (int stub = 0; stub < _stubs.Length; stub++)
            {
                if (IsShown(_places[stub]))
                {
                    SetOutline(_places[stub], paper);
                    Shapes.FillPolygon(context, _outline, _points, offset, colourOf(_stubs[stub]));
                }
            }
        }

        /// <summary>Writes a stub's outline, clockwise from its upper left corner.</summary>
        private void SetOutline(Rect stub, Rect paper)
        {
            var headLeft = new Vector2(stub.xMin, stub.yMin);
            var headRight = new Vector2(stub.xMax, stub.yMin);
            var footRight = new Vector2(stub.xMax, stub.yMax);
            var footLeft = new Vector2(stub.xMin, stub.yMax);
            Tear head = TearAlongTheHead(stub, paper);
            Tear right = TearAlongTheRight(stub, paper);
            Tear foot = TearAlongTheFoot(stub, paper);
            Tear left = TearAlongTheLeft(stub);

            bool atHead = IsNear(stub.yMin, paper.yMin);
            bool atFoot = IsNear(stub.yMax, paper.yMax);
            float cutHeadLeft = left.EndsAt(headLeft) || head.EndsAt(headLeft) ? 0f : CutAt(headLeft, atHead, Head);
            float cutHeadRight = head.EndsAt(headRight) || right.EndsAt(headRight) ? 0f : CutAt(headRight, atHead, Head);
            float cutFootRight = right.EndsAt(footRight) || foot.EndsAt(footRight) ? 0f : CutAt(footRight, atFoot, Foot);
            float cutFootLeft = foot.EndsAt(footLeft) || left.EndsAt(footLeft) ? 0f : CutAt(footLeft, atFoot, Foot);

            _points = 0;
            AddSide(headLeft, cutHeadLeft, headRight, cutHeadRight, head);
            AddSide(headRight, cutHeadRight, footRight, cutFootRight, right);
            AddSide(footRight, cutFootRight, footLeft, cutFootLeft, foot);
            AddSide(footLeft, cutFootLeft, headLeft, cutHeadLeft, left);
        }

        private Tear TearAlongTheHead(Rect stub, Rect paper)
        {
            var inward = new Vector2(0f, 1f);
            if (Head == PaperEdge.Torn && IsNear(stub.yMin, paper.yMin))
            {
                return new Tear(new Vector2(stub.xMin, stub.yMin), new Vector2(stub.xMax, stub.yMin), EndTeeth, inward * EndToothDepth);
            }

            if (IsAStubTornOff)
            {
                return TearBetween(new Vector2(stub.xMin, stub.yMin), new Vector2(stub.xMax, stub.yMin), inward);
            }

            return IsTornOut && IsNear(_gap.yMax, stub.yMin)
                ? TearBetween(new Vector2(Mathf.Max(stub.xMin, _gap.xMin), stub.yMin), new Vector2(Mathf.Min(stub.xMax, _gap.xMax), stub.yMin), inward)
                : Tear.None;
        }

        private Tear TearAlongTheRight(Rect stub, Rect paper)
        {
            var inward = new Vector2(-1f, 0f);
            if (IsTornAtTheRight && IsNear(stub.xMax, paper.xMax))
            {
                return new Tear(new Vector2(stub.xMax, stub.yMin), new Vector2(stub.xMax, stub.yMax), SideTeeth, inward * ToothDepth);
            }

            if (IsAStubTornOff)
            {
                return TearBetween(new Vector2(stub.xMax, stub.yMin), new Vector2(stub.xMax, stub.yMax), inward);
            }

            return IsTornOut && IsNear(_gap.xMin, stub.xMax)
                ? TearBetween(new Vector2(stub.xMax, Mathf.Max(stub.yMin, _gap.yMin)), new Vector2(stub.xMax, Mathf.Min(stub.yMax, _gap.yMax)), inward)
                : Tear.None;
        }

        private Tear TearAlongTheFoot(Rect stub, Rect paper)
        {
            var inward = new Vector2(0f, -1f);
            if (Foot == PaperEdge.Torn && IsNear(stub.yMax, paper.yMax))
            {
                return new Tear(new Vector2(stub.xMax, stub.yMax), new Vector2(stub.xMin, stub.yMax), EndTeeth, inward * EndToothDepth);
            }

            return IsTornOut && IsNear(_gap.yMin, stub.yMax)
                ? TearBetween(new Vector2(Mathf.Min(stub.xMax, _gap.xMax), stub.yMax), new Vector2(Mathf.Max(stub.xMin, _gap.xMin), stub.yMax), inward)
                : Tear.None;
        }

        private Tear TearAlongTheLeft(Rect stub) => IsTornOut && IsNear(_gap.xMax, stub.xMin)
            ? TearBetween(new Vector2(stub.xMin, Mathf.Min(stub.yMax, _gap.yMax)), new Vector2(stub.xMin, Mathf.Max(stub.yMin, _gap.yMin)), new Vector2(1f, 0f))
            : Tear.None;

        /// <summary>The tear a stub leaves along an edge it shared, a tooth to every so many units of it.</summary>
        private static Tear TearBetween(Vector2 from, Vector2 to, Vector2 inward) =>
            new(from, to, Mathf.Max(2, Mathf.RoundToInt((to - from).magnitude / ToothWidth)), inward * ToothDepth);

        /// <summary>Adds one side of a stub, from corner to corner as they are cut, with the teeth of what is torn of it.</summary>
        private void AddSide(Vector2 from, float cutFrom, Vector2 to, float cutTo, Tear tear)
        {
            Vector2 along = (to - from).normalized;
            Add(from + (along * cutFrom));
            int steps = 2 * tear.Teeth;
            for (int step = 0; step < steps; step++)
            {
                Add(tear.PointAt(step, steps));
            }

            if (steps > 0)
            {
                Add(tear.To);
            }

            Add(to - (along * cutTo));
        }

        private void Add(Vector2 point)
        {
            if (_points == _outline.Length)
            {
                Array.Resize(ref _outline, 2 * _outline.Length);
            }

            _outline[_points] = point;
            _points++;
        }

        /// <summary>
        /// How far a stub is cut at this corner of its own: as the paper is where no other stub comes to it, or not at all at
        /// the end of a paper with square corners; and by a notch where another one does, printed yet or not.
        /// </summary>
        private float CutAt(Vector2 corner, bool isAtTheEnd, PaperEdge end)
        {
            int corners = 0;
            bool isAtASide = false;
            foreach (Rect stub in _places)
            {
                Count(stub);
            }

            if (!IsTornOut)
            {
                Count(_gap);
            }

            // The stub's own corner is one of them.
            bool isShared = corners > 1;
            if (!isShared && !isAtASide)
            {
                return isAtTheEnd && end == PaperEdge.Square ? 0f : _cut.Corner;
            }

            return isShared && isAtASide && !NotchesInside ? 0f : _cut.Notch;

            void Count(Rect stub)
            {
                if (IsShown(stub) && Touches(stub, corner))
                {
                    bool isACorner = (IsNear(corner.x, stub.xMin) || IsNear(corner.x, stub.xMax)) && (IsNear(corner.y, stub.yMin) || IsNear(corner.y, stub.yMax));
                    corners += isACorner ? 1 : 0;
                    isAtASide |= !isACorner;
                }
            }
        }

        /// <summary>
        /// Lays a strip of the paper over each edge that two stubs share, from notch to notch, as the smoothing of both edges
        /// would let the ground through. A dull stub then has its own side of the strip back.
        /// </summary>
        private void JoinStubs(Painter2D painter)
        {
            for (int first = 0; first < _stubs.Length; first++)
            {
                for (int second = 0; second < _stubs.Length; second++)
                {
                    if (first != second && IsShown(_places[first]) && IsShown(_places[second]))
                    {
                        JoinAcross(painter, first, second);
                        JoinDown(painter, first, second);
                    }
                }
            }
        }

        /// <summary>Joins two stubs of which the one lies over the other.</summary>
        private void JoinAcross(Painter2D painter, int upper, int lower)
        {
            const float side = 1f;
            float y = _places[lower].yMin;
            float from = Mathf.Max(_places[upper].xMin, _places[lower].xMin);
            float to = Mathf.Min(_places[upper].xMax, _places[lower].xMax);
            if (!IsNear(_places[upper].yMax, y) || to - from < Near)
            {
                return;
            }

            float start = from + CutWhereTheyMeet(new Vector2(from, y));
            float length = to - CutWhereTheyMeet(new Vector2(to, y)) - start;
            Shapes.FillRect(painter, start, y - side, length, 2f * side, _ink.Cream);
            if (IsIn(Dull, _stubs[upper]))
            {
                Shapes.FillRect(painter, start, y - side, length, side, _ink.DullPaper);
            }

            if (IsIn(Dull, _stubs[lower]))
            {
                Shapes.FillRect(painter, start, y, length, side, _ink.DullPaper);
            }
        }

        /// <summary>Joins two stubs that lie beside each other.</summary>
        private void JoinDown(Painter2D painter, int left, int right)
        {
            const float side = 1f;
            float x = _places[right].xMin;
            float from = Mathf.Max(_places[left].yMin, _places[right].yMin);
            float to = Mathf.Min(_places[left].yMax, _places[right].yMax);
            if (!IsNear(_places[left].xMax, x) || to - from < Near)
            {
                return;
            }

            float start = from + CutWhereTheyMeet(new Vector2(x, from));
            float length = to - CutWhereTheyMeet(new Vector2(x, to)) - start;
            Shapes.FillRect(painter, x - side, start, 2f * side, length, _ink.Cream);
            if (IsIn(Dull, _stubs[left]))
            {
                Shapes.FillRect(painter, x - side, start, side, length, _ink.DullPaper);
            }

            if (IsIn(Dull, _stubs[right]))
            {
                Shapes.FillRect(painter, x, start, side, length, _ink.DullPaper);
            }
        }

        /// <summary>How far the edge that two stubs share is cut at this end of it: by a notch, or not at all where the teeth of a third one begin.</summary>
        private float CutWhereTheyMeet(Vector2 end) => IsTornOut && Touches(_gap, end) ? 0f : CutAt(end, false, PaperEdge.Cut);

        /// <summary>
        /// The tear lines along each stub's top and down its left side, wherever another stub lies there or is to come, on this
        /// stub's side of the edge. Where one was torn out its teeth stand in the line's place, and under the last one beside it
        /// a stub's left side is the paper's own.
        /// </summary>
        private void DrawTears(Painter2D painter, Rect paper)
        {
            const float middle = TearThickness / 2f;
            painter.lineWidth = TearThickness;
            for (int index = 0; index < _stubs.Length; index++)
            {
                Rect stub = _places[index];
                if (!IsShown(stub))
                {
                    continue;
                }

                painter.strokeColor = IsIn(DarklyTorn, _stubs[index]) ? _ink.DarkTear : _ink.TicketDash;
                if (!IsNear(stub.yMin, paper.yMin))
                {
                    float y = stub.yMin + middle;
                    Tear torn = TearAlongTheHead(stub, paper);
                    float to = torn.IsTorn ? torn.From.x - TearEndsBefore : stub.xMax - _cut.TearInset;
                    DrawTear(painter, new Vector2(stub.xMin + _cut.TearInset, y), new Vector2(to, y));
                }

                if (!IsNear(stub.xMin, paper.xMin) && !TearAlongTheLeft(stub).IsTorn)
                {
                    float x = stub.xMin + middle;
                    DrawTear(painter, new Vector2(x, stub.yMin + _cut.TearInset), new Vector2(x, EndOfTheTearDown(stub) - _cut.TearInset));
                }
            }
        }

        /// <summary>How far down a stub's left side others lie beside it or are to come; all the way where none does.</summary>
        private float EndOfTheTearDown(Rect stub)
        {
            float end = IsTornOut ? stub.yMin : EndBeside(_gap);
            foreach (Rect other in _places)
            {
                end = Mathf.Max(end, EndBeside(other));
            }

            return end > stub.yMin ? Mathf.Min(end, stub.yMax) : stub.yMax;

            float EndBeside(Rect other) => IsShown(other) && IsNear(other.xMax, stub.xMin) ? other.yMax : stub.yMin;
        }

        private static void DrawTear(Painter2D painter, Vector2 from, Vector2 to)
        {
            if (to.x > from.x || to.y > from.y)
            {
                Shapes.StrokeBorderDashes(painter, from, to, TearThickness);
            }
        }

        /// <summary>
        /// The place of a stub that is not printed yet: its shape, a little lighter than the ground, dashed where no other stub
        /// borders it, with its own corner whole (docs/design-q198/pick/result.html, "outline").
        /// </summary>
        private void DrawFreePlace(MeshGenerationContext context, Rect paper)
        {
            const float middle = TearThickness / 2f;
            const float leg = 7f;
            const float dash = 8f;
            const float gap = 6f;
            SetOutline(_gap, paper);
            Shapes.FillPolygon(context, _outline, _points, Vector2.zero, _ink.FreeStub);

            Painter2D painter = context.painter2D;
            painter.strokeColor = _ink.FreeStubLine;
            painter.lineWidth = TearThickness;
            float left = _gap.xMin + _cut.Notch;
            float right = _gap.xMax - _cut.Notch;
            float top = _gap.yMin + middle;
            float side = _gap.xMax - middle;
            if (!IsNear(_gap.xMax, paper.xMax))
            {
                float bottom = _gap.yMax - middle;
                Shapes.StrokeDashedLine(painter, new Vector2(left, top), new Vector2(right, top), dash, gap);
                Shapes.StrokeDashedLine(painter, new Vector2(left, bottom), new Vector2(right, bottom), dash, gap);
                return;
            }

            float corner = _gap.xMax - _cut.Corner;
            Shapes.StrokeDashedLine(painter, new Vector2(corner - leg, top), new Vector2(left, top), dash, gap);
            painter.BeginPath();
            painter.MoveTo(new Vector2(corner - leg, top));
            painter.LineTo(new Vector2(corner, top));
            painter.LineTo(new Vector2(side, _gap.yMin + _cut.Corner));
            painter.LineTo(new Vector2(side, _gap.yMin + _cut.Corner + leg));
            painter.Stroke();
            Shapes.StrokeDashedLine(painter, new Vector2(side, _gap.yMin + _cut.Corner + leg + gap), new Vector2(side, _gap.yMax - _cut.Notch), dash, gap);
        }

        /// <summary>Where the stub lies on the paper: its own place in its parent, and each parent's up to the paper.</summary>
        private Rect PlaceOf(VisualElement stub)
        {
            Vector2 corner = Vector2.zero;
            for (VisualElement at = stub; at != this; at = at.hierarchy.parent)
            {
                corner += at.layout.position;
            }

            return new Rect(corner, stub.layout.size);
        }

        private static bool IsIn(Option<VisualElement> one, VisualElement stub) => one.TryGet(out VisualElement? named) && named == stub;

        /// <summary>Whether a stub in this place is laid out: a hidden one, or one no layout has reached yet, has no size.</summary>
        private static bool IsShown(Rect place) => place.width > 0f && place.height > 0f;

        /// <summary>Whether the point lies in the place or on its edge.</summary>
        private static bool Touches(Rect place, Vector2 point) =>
            point.x > place.xMin - Near && point.x < place.xMax + Near && point.y > place.yMin - Near && point.y < place.yMax + Near;

        private static bool IsNear(float one, float other) => Mathf.Abs(one - other) < Near;

        /// <summary>What is torn of a stub's side, clockwise around it: from where to where, its teeth, and how far each goes into the paper.</summary>
        private readonly struct Tear
        {
            private readonly Vector2 _inward;

            public Tear(Vector2 from, Vector2 to, int teeth, Vector2 inward)
            {
                From = from;
                To = to;
                Teeth = teeth;
                _inward = inward;
            }

            /// <summary>Of a side that is whole.</summary>
            public static Tear None => default;

            public Vector2 From { get; }

            public Vector2 To { get; }

            public int Teeth { get; }

            public bool IsTorn => Teeth > 0;

            /// <summary>Whether the teeth run up to this corner, which is then square.</summary>
            public bool EndsAt(Vector2 corner) => IsTorn && (IsAt(From, corner) || IsAt(To, corner));

            /// <summary>The point after so many of the tear's steps: every second one lies in the paper.</summary>
            public Vector2 PointAt(int step, int steps) => Vector2.Lerp(From, To, (float)step / steps) + (step % 2 == 0 ? Vector2.zero : _inward);

            private static bool IsAt(Vector2 end, Vector2 corner) => IsNear(end.x, corner.x) && IsNear(end.y, corner.y);
        }
    }
}
