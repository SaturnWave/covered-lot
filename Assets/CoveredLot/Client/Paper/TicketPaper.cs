using System;
using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The paper of a ticket (docs/design-q198/pick/a.css, ".pap" and ".part"): a cream sheet made of stubs, its corners cut,
    /// a dashed tear line with a notch at each end where two stubs meet, a darker edge 2 units under it and a soft shadow on
    /// the ground. The stubs are elements anywhere inside the paper, which their styles lay out; the paper draws them all
    /// under its content from where they lie, so that no ground shows between two that meet.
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

        /// <summary>A torn end: so many teeth across the paper, each so deep (docs/design-q198/pick/a.css, "Torn edges").</summary>
        private const int Teeth = 26;
        private const float ToothDepth = 7f;
        private const int PointsAlongATear = (2 * Teeth) + 1;

        private readonly Ink _ink;
        private readonly PaperCut _cut;
        private readonly Vector2[] _outline = new Vector2[2 * PointsAlongATear];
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
            FillStubs(context, paper, new Vector2(0f, EdgeDepth), _ink.PaperSide);
            FillStubs(context, paper, Vector2.zero, _ink.Cream);
            foreach (Rect stub in _places)
            {
                if (IsShown(stub))
                {
                    DrawTears(context.painter2D, stub, paper);
                }
            }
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

        private void FillStubs(MeshGenerationContext context, Rect paper, Vector2 offset, Color colour)
        {
            foreach (Rect stub in _places)
            {
                if (IsShown(stub))
                {
                    Shapes.FillPolygon(context, _outline, SetOutline(stub, paper), offset, colour);
                }
            }
        }

        /// <summary>Writes the stub's outline, clockwise from its upper left corner, and returns how many points it has.</summary>
        private int SetOutline(Rect stub, Rect paper)
        {
            bool atHead = IsNear(stub.yMin, paper.yMin);
            bool atFoot = IsNear(stub.yMax, paper.yMax);
            var topLeft = new Vector2(stub.xMin, stub.yMin);
            var topRight = new Vector2(stub.xMax, stub.yMin);
            var footRight = new Vector2(stub.xMax, stub.yMax);
            var footLeft = new Vector2(stub.xMin, stub.yMax);
            bool isTornOffAtTheHead = atHead && Head == PaperEdge.Torn;
            int count = 0;
            if (isTornOffAtTheHead)
            {
                count = Tear(count, topLeft, topRight, ToothDepth);
            }
            else
            {
                float right = CutAt(topRight, atHead, Head);
                _outline[count++] = topLeft + new Vector2(CutAt(topLeft, atHead, Head), 0f);
                _outline[count++] = topRight + new Vector2(-right, 0f);
                _outline[count++] = topRight + new Vector2(0f, right);
            }

            if (atFoot && Foot == PaperEdge.Torn)
            {
                count = Tear(count, footRight, footLeft, -ToothDepth);
            }
            else
            {
                float right = CutAt(footRight, atFoot, Foot);
                float left = CutAt(footLeft, atFoot, Foot);
                _outline[count++] = footRight + new Vector2(0f, -right);
                _outline[count++] = footRight + new Vector2(-right, 0f);
                _outline[count++] = footLeft + new Vector2(left, 0f);
                _outline[count++] = footLeft + new Vector2(0f, -left);
            }

            if (!isTornOffAtTheHead)
            {
                _outline[count++] = topLeft + new Vector2(0f, CutAt(topLeft, atHead, Head));
            }

            return count;
        }

        /// <summary>Adds a torn end from one corner to the other, every second point as deep into the paper as a tooth.</summary>
        private int Tear(int count, Vector2 from, Vector2 to, float depth)
        {
            for (int point = 0; point < PointsAlongATear; point++)
            {
                Vector2 along = Vector2.Lerp(from, to, (float)point / (PointsAlongATear - 1));
                _outline[count++] = along + new Vector2(0f, point % 2 == 0 ? 0f : depth);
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
        /// The tear lines along the stub's top and down its left side, wherever another stub lies there: first a strip of the
        /// paper over the edge the two share, from notch to notch, as the smoothing of both edges would let the ground through,
        /// then the dashes, on this stub's side of the edge.
        /// </summary>
        private void DrawTears(Painter2D painter, Rect stub, Rect paper)
        {
            painter.lineWidth = TearThickness;
            if (!IsNear(stub.yMin, paper.yMin))
            {
                Shapes.FillRect(painter, stub.xMin + _cut.Notch, stub.yMin - 1f, stub.width - (2f * _cut.Notch), 2f, _ink.Cream);
                float y = stub.yMin + (TearThickness / 2f);
                painter.strokeColor = _ink.TicketDash;
                Shapes.StrokeBorderDashes(painter, new Vector2(stub.xMin + _cut.TearInset, y), new Vector2(stub.xMax - _cut.TearInset, y), TearThickness);
            }

            if (!IsNear(stub.xMin, paper.xMin))
            {
                Shapes.FillRect(painter, stub.xMin - 1f, stub.yMin + _cut.Notch, 2f, stub.height - (2f * _cut.Notch), _ink.Cream);
                float x = stub.xMin + (TearThickness / 2f);
                painter.strokeColor = _ink.TicketDash;
                Shapes.StrokeBorderDashes(painter, new Vector2(x, stub.yMin + _cut.TearInset), new Vector2(x, stub.yMax - _cut.TearInset), TearThickness);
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

        /// <summary>Whether a stub in this place is laid out: a hidden one, or one no layout has reached yet, has no size.</summary>
        private static bool IsShown(Rect place) => place.width > 0f && place.height > 0f;

        /// <summary>Whether the point lies in the place or on its edge.</summary>
        private static bool Touches(Rect place, Vector2 point) =>
            point.x > place.xMin - Near && point.x < place.xMax + Near && point.y > place.yMin - Near && point.y < place.yMax + Near;

        private static bool IsNear(float one, float other) => Mathf.Abs(one - other) < Near;
    }
}
