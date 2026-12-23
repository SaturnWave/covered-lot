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
    /// as the half of a duel that lost is.
    /// </summary>
    public sealed class TicketPaper : VisualElement
    {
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
        private const float SideToothDepth = 5f;

        /// <summary>Two points for each corner, and those along a torn head, a torn foot and a torn side.</summary>
        private const int MostPoints = 8 + (2 * ((2 * EndTeeth) + 1)) + (2 * SideTeeth) + 1;

        private readonly Ink _ink;
        private readonly PaperCut _cut;
        private readonly Vector2[] _outline = new Vector2[MostPoints];
        private VisualElement[] _stubs = { };

        /// <summary>Where each stub lies on the paper, as the drawing under way has read it.</summary>
        private Rect[] _places = { };

        /// <param name="className">The class that gives the paper its size and lays its stubs out.</param>
        public TicketPaper(Ink ink, PaperCut cut, string className)
        {
            _ink = ink;
            _cut = cut;
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(Redraw);
        }

        /// <summary>How the paper ends at its head.</summary>
        public PaperEdge Head { get; set; } = PaperEdge.Cut;

        /// <summary>How the paper ends at its foot.</summary>
        public PaperEdge Foot { get; set; } = PaperEdge.Cut;

        /// <summary>Whether what stood at the paper's right side has been torn off it, which leaves teeth there.</summary>
        public bool IsTornAtTheRight { get; set; }

        /// <summary>The stub whose paper has gone dull; None on a paper that is all fresh.</summary>
        public Option<VisualElement> Dull { get; set; }

        /// <summary>The stub whose tear lines are darker, as those between the halves of a duel are; None on other papers.</summary>
        public Option<VisualElement> DarklyTorn { get; set; }

        /// <summary>
        /// Whether two stubs that meet at a third one's side are notched there too, or run up to it whole, which leaves no
        /// hole inside a paper's face.
        /// </summary>
        public bool NotchesInside { get; set; } = true;

        /// <summary>
        /// Makes the paper of these stubs, each an element inside it, or the paper itself for a sheet of one stub. A stub that
        /// is not shown is left out.
        /// </summary>
        public void MakeOf(params VisualElement[] stubs)
        {
            foreach (VisualElement stub in stubs)
            {
                if (stub != this && !Contains(stub))
                {
                    throw new ArgumentException("A paper is made of what lies on it.", nameof(stubs));
                }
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

            DrawShadow(context, paper);
            FillStubs(context, paper, new Vector2(0f, EdgeDepth), _ => _ink.PaperSide);
            FillStubs(context, paper, Vector2.zero, stub => IsIn(Dull, stub) ? _ink.DullPaper : _ink.Cream);
            JoinStubs(context.painter2D, paper);
            DrawTears(context.painter2D, paper);
        }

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
                SoftShadow.Draw(context, paper, drop, _cut.ShadowDeviation, _ink.Shadow50);
                return;
            }

            foreach (Rect stub in _places)
            {
                if (IsShown(stub))
                {
                    SoftShadow.Draw(context, stub, drop, _cut.ShadowDeviation, _ink.Shadow50);
                }
            }
        }

        private void FillStubs(MeshGenerationContext context, Rect paper, Vector2 offset, Func<VisualElement, Color> colourOf)
        {
            for (int stub = 0; stub < _stubs.Length; stub++)
            {
                if (IsShown(_places[stub]))
                {
                    Shapes.FillPolygon(context, _outline, SetOutline(_places[stub], paper), offset, colourOf(_stubs[stub]));
                }
            }
        }

        /// <summary>Writes the stub's outline, clockwise from its upper left corner, and returns how many points it has.</summary>
        private int SetOutline(Rect stub, Rect paper)
        {
            bool atHead = IsNear(stub.yMin, paper.yMin);
            bool atFoot = IsNear(stub.yMax, paper.yMax);
            bool isTornAtTheHead = atHead && Head == PaperEdge.Torn;
            bool isTornAtTheFoot = atFoot && Foot == PaperEdge.Torn;
            bool isTornAtTheSide = IsTornAtTheRight && IsNear(stub.xMax, paper.xMax);
            var headLeft = new Vector2(stub.xMin, stub.yMin);
            var headRight = new Vector2(stub.xMax, stub.yMin);
            var footRight = new Vector2(stub.xMax, stub.yMax);
            var footLeft = new Vector2(stub.xMin, stub.yMax);

            // A corner where a tear ends is square.
            float cutHeadLeft = isTornAtTheHead ? 0f : CutAt(headLeft, atHead, Head);
            float cutHeadRight = isTornAtTheHead || isTornAtTheSide ? 0f : CutAt(headRight, atHead, Head);
            float cutFootRight = isTornAtTheFoot || isTornAtTheSide ? 0f : CutAt(footRight, atFoot, Foot);
            float cutFootLeft = isTornAtTheFoot ? 0f : CutAt(footLeft, atFoot, Foot);

            int count = 0;
            _outline[count++] = headLeft + new Vector2(cutHeadLeft, 0f);
            if (isTornAtTheHead)
            {
                count = Tear(count, headLeft, headRight, EndTeeth, new Vector2(0f, EndToothDepth));
            }

            _outline[count++] = headRight + new Vector2(-cutHeadRight, 0f);
            _outline[count++] = headRight + new Vector2(0f, cutHeadRight);
            if (isTornAtTheSide)
            {
                count = Tear(count, headRight, footRight, SideTeeth, new Vector2(-SideToothDepth, 0f));
            }

            _outline[count++] = footRight + new Vector2(0f, -cutFootRight);
            _outline[count++] = footRight + new Vector2(-cutFootRight, 0f);
            if (isTornAtTheFoot)
            {
                count = Tear(count, footRight, footLeft, EndTeeth, new Vector2(0f, -EndToothDepth));
            }

            _outline[count++] = footLeft + new Vector2(cutFootLeft, 0f);
            _outline[count++] = footLeft + new Vector2(0f, -cutFootLeft);
            _outline[count++] = headLeft + new Vector2(0f, cutHeadLeft);
            return count;
        }

        /// <summary>Adds a torn edge from one corner to the other: every second point lies as far into the paper as a tooth is deep.</summary>
        private int Tear(int count, Vector2 from, Vector2 to, int teeth, Vector2 inward)
        {
            int steps = 2 * teeth;
            for (int step = 0; step <= steps; step++)
            {
                _outline[count++] = Vector2.Lerp(from, to, (float)step / steps) + (step % 2 == 0 ? Vector2.zero : inward);
            }

            return count;
        }

        /// <summary>
        /// How far a stub is cut at this corner of its own: as the paper is where no other stub comes to it, or not at all at
        /// the end of a paper with square corners; and by a notch where another one does.
        /// </summary>
        private float CutAt(Vector2 corner, bool isAtTheEnd, PaperEdge end)
        {
            int corners = 0;
            bool isAtASide = false;
            foreach (Rect stub in _places)
            {
                if (IsShown(stub) && Touches(stub, corner))
                {
                    bool isACorner = (IsNear(corner.x, stub.xMin) || IsNear(corner.x, stub.xMax)) && (IsNear(corner.y, stub.yMin) || IsNear(corner.y, stub.yMax));
                    corners += isACorner ? 1 : 0;
                    isAtASide |= !isACorner;
                }
            }

            // The stub's own corner is one of them.
            bool isShared = corners > 1;
            if (!isShared && !isAtASide)
            {
                return isAtTheEnd && end == PaperEdge.Square ? 0f : _cut.Corner;
            }

            return isShared && isAtASide && !NotchesInside ? 0f : _cut.Notch;
        }

        /// <summary>
        /// Lays a strip of the paper over each edge that two stubs share, from notch to notch, as the smoothing of both edges
        /// would let the ground through. A dull stub then has its own side of the strips back.
        /// </summary>
        private void JoinStubs(Painter2D painter, Rect paper)
        {
            const float side = 1f;
            float notch = _cut.Notch;
            foreach (Rect stub in _places)
            {
                if (IsShown(stub) && !IsNear(stub.yMin, paper.yMin))
                {
                    Shapes.FillRect(painter, stub.xMin + notch, stub.yMin - side, stub.width - (2f * notch), 2f * side, _ink.Cream);
                }

                if (IsShown(stub) && !IsNear(stub.xMin, paper.xMin))
                {
                    Shapes.FillRect(painter, stub.xMin - side, stub.yMin + notch, 2f * side, stub.height - (2f * notch), _ink.Cream);
                }
            }

            for (int stub = 0; stub < _stubs.Length; stub++)
            {
                if (IsIn(Dull, _stubs[stub]) && IsShown(_places[stub]))
                {
                    TakeBackItsSides(_places[stub]);
                }
            }

            void TakeBackItsSides(Rect dull)
            {
                float across = dull.width - (2f * notch);
                float down = dull.height - (2f * notch);
                if (!IsNear(dull.yMin, paper.yMin))
                {
                    Shapes.FillRect(painter, dull.xMin + notch, dull.yMin, across, side, _ink.DullPaper);
                }

                if (!IsNear(dull.yMax, paper.yMax))
                {
                    Shapes.FillRect(painter, dull.xMin + notch, dull.yMax - side, across, side, _ink.DullPaper);
                }

                if (!IsNear(dull.xMin, paper.xMin))
                {
                    Shapes.FillRect(painter, dull.xMin, dull.yMin + notch, side, down, _ink.DullPaper);
                }

                if (!IsNear(dull.xMax, paper.xMax))
                {
                    Shapes.FillRect(painter, dull.xMax - side, dull.yMin + notch, side, down, _ink.DullPaper);
                }
            }
        }

        /// <summary>The tear lines along each stub's top and down its left side, wherever another stub lies there, on this stub's side of the edge.</summary>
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
                    Shapes.StrokeBorderDashes(painter, new Vector2(stub.xMin + _cut.TearInset, y), new Vector2(stub.xMax - _cut.TearInset, y), TearThickness);
                }

                if (!IsNear(stub.xMin, paper.xMin))
                {
                    float x = stub.xMin + middle;
                    Shapes.StrokeBorderDashes(painter, new Vector2(x, stub.yMin + _cut.TearInset), new Vector2(x, stub.yMax - _cut.TearInset), TearThickness);
                }
            }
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
    }
}
