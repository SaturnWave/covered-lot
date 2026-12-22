using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>How a ticket's paper ends at its foot. Closed set.</summary>
    public enum PaperFoot
    {
        /// <summary>Its lower corners are cut as its upper ones are.</summary>
        Cut,

        /// <summary>Its lower corners are square: a slip's, whose plates lie over them.</summary>
        Square,
    }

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

        private readonly Ink _ink;
        private readonly PaperFoot _foot;
        private readonly PaperCut _cut;
        private readonly Vector2[] _corners = new Vector2[8];
        private VisualElement[] _stubs = { };

        /// <param name="className">The class that gives the paper its size and lays its stubs out.</param>
        public TicketPaper(Ink ink, PaperFoot foot, PaperCut cut, string className)
        {
            _ink = ink;
            _foot = foot;
            _cut = cut;
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(Redraw);
        }

        /// <summary>
        /// Makes the paper of these stubs, each an element inside it, or the paper itself for a sheet of one stub. A stub that
        /// is not shown is left out.
        /// </summary>
        public void MakeOf(params VisualElement[] stubs)
        {
            foreach (VisualElement stub in _stubs)
            {
                stub.UnregisterCallback<GeometryChangedEvent>(Redraw);
            }

            _stubs = stubs;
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

            SoftShadow.Draw(context, paper, new Vector2(0f, _cut.ShadowDrop), _cut.ShadowDeviation, _ink.Shadow50);
            FillStubs(context, paper, new Vector2(0f, EdgeDepth), _ink.PaperSide);
            FillStubs(context, paper, Vector2.zero, _ink.Cream);
            foreach (VisualElement stub in _stubs)
            {
                if (IsShown(stub))
                {
                    DrawTears(context.painter2D, PlaceOf(stub), paper);
                }
            }
        }

        private void FillStubs(MeshGenerationContext context, Rect paper, Vector2 offset, Color colour)
        {
            foreach (VisualElement stub in _stubs)
            {
                if (IsShown(stub))
                {
                    SetCorners(PlaceOf(stub), paper);
                    Shapes.FillPolygon(context, _corners, _corners.Length, offset, colour);
                }
            }
        }

        /// <summary>The stub's outline: each corner cut as the paper's own where it is one of the paper's, and as a joint's elsewhere.</summary>
        private void SetCorners(Rect stub, Rect paper)
        {
            bool atLeft = IsNear(stub.xMin, paper.xMin);
            bool atRight = IsNear(stub.xMax, paper.xMax);
            bool atTop = IsNear(stub.yMin, paper.yMin);
            bool atFoot = IsNear(stub.yMax, paper.yMax);
            float lower = _foot == PaperFoot.Cut ? _cut.Corner : 0f;
            float topLeft = atTop && atLeft ? _cut.Corner : _cut.Notch;
            float topRight = atTop && atRight ? _cut.Corner : _cut.Notch;
            float footRight = atFoot && atRight ? lower : _cut.Notch;
            float footLeft = atFoot && atLeft ? lower : _cut.Notch;
            _corners[0] = new Vector2(stub.xMin + topLeft, stub.yMin);
            _corners[1] = new Vector2(stub.xMax - topRight, stub.yMin);
            _corners[2] = new Vector2(stub.xMax, stub.yMin + topRight);
            _corners[3] = new Vector2(stub.xMax, stub.yMax - footRight);
            _corners[4] = new Vector2(stub.xMax - footRight, stub.yMax);
            _corners[5] = new Vector2(stub.xMin + footLeft, stub.yMax);
            _corners[6] = new Vector2(stub.xMin, stub.yMax - footLeft);
            _corners[7] = new Vector2(stub.xMin, stub.yMin + topLeft);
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

        /// <summary>Whether the stub is laid out: a hidden one, or one no layout has reached yet, has no size.</summary>
        private static bool IsShown(VisualElement stub) => stub.layout.width > 0f && stub.layout.height > 0f;

        private static bool IsNear(float one, float other) => Mathf.Abs(one - other) < Near;
    }
}
