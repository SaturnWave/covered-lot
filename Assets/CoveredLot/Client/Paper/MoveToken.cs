using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A piece on the sheet of a replay's moves (docs/design-q198/pick/replay.html): printed in its colour, pale while it is
    /// still in the lot, and standing up from the sheet, as the token it has become, while it is the one that left last.
    /// </summary>
    public sealed class MoveToken : VisualElement
    {
        /// <summary>How much larger than its print a piece stands on the sheet, and how far it is turned.</summary>
        private const float StandingSize = 1.3f;
        private const float StandingTurn = -7f;

        private readonly SwatchToken _print;
        private readonly StandingToken _standing;

        /// <param name="size">The print's side, which is the token's place on the sheet.</param>
        public MoveToken(Ink ink, Swatch swatch, float size)
        {
            AddToClassList(StyleNames.ReplayMove);
            pickingMode = PickingMode.Ignore;
            style.width = size;
            style.height = size;
            _print = new SwatchToken(ink, size, outline: 0f);
            _print.Show(swatch);
            Add(_print);
            float side = size * StandingSize;
            _standing = new StandingToken(ink, swatch);
            _standing.style.position = Position.Absolute;
            _standing.style.left = (size - side) / 2f;
            _standing.style.top = (size - side) / 2f;
            _standing.style.width = side;
            _standing.style.height = side;
            _standing.style.rotate = new Rotate(Angle.Degrees(StandingTurn));
            Add(_standing);
            Show(ReplayMoveState.ToCome);
        }

        public void Show(ReplayMoveState state)
        {
            bool stands = state == ReplayMoveState.Latest;
            _print.style.display = stands ? DisplayStyle.None : DisplayStyle.Flex;
            _standing.style.display = stands ? DisplayStyle.Flex : DisplayStyle.None;
            EnableInClassList(StyleNames.ReplayMoveToCome, state == ReplayMoveState.ToCome);
        }

        /// <summary>The token itself: its top with cut corners and a light along the upper edges, on a darker base, over its shadow on the sheet.</summary>
        private sealed class StandingToken : VisualElement
        {
            private const float LightWidth = 1.4f;

            /// <summary>What the cut corners of an outline lose when it is drawn in by one unit: 2 less the root of 2.</summary>
            private const float CornerPerUnitInside = 0.586f;

            private readonly Ink _ink;
            private readonly Swatch _swatch;
            private readonly Vector2[] _outline = new Vector2[8];
            private readonly Vector2[] _inside = new Vector2[8];
            private readonly Vector2[] _light = new Vector2[8];

            public StandingToken(Ink ink, Swatch swatch)
            {
                _ink = ink;
                _swatch = swatch;
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext context)
            {
                float side = resolvedStyle.width;
                if (!_ink.IsResolved || !(side > 0f))
                {
                    return;
                }

                float corner = 0.07f * side;
                Shapes.Octagon(_outline, 0f, 0f, side, side, corner);
                Shapes.FillPolygon(context, _outline, _outline.Length, new Vector2(0.09f * side, 0.21f * side), _ink.Shadow30);
                Shapes.FillPolygon(context, _outline, _outline.Length, new Vector2(0f, 0.1f * side), _ink.SideOf(_swatch));
                Shapes.FillPolygon(context, _outline, _outline.Length, Vector2.zero, _ink.TopOf(_swatch));
                Shapes.FillMark(context.painter2D, Palette.MarkOf(_swatch), 0.2f * side, new Vector2(side / 2f, side / 2f), _ink.Mark);
                Shapes.Octagon(_inside, LightWidth, LightWidth, side - (2f * LightWidth), side - (2f * LightWidth), corner - (CornerPerUnitInside * LightWidth));
                LightTheUpperEdges();
                Shapes.FillPolygon(context, _light, _light.Length, Vector2.zero, _ink.Gleam55);
            }

            /// <summary>The band from the left corner's cut over the head to the right one's, between the outline and the one drawn inside it.</summary>
            private void LightTheUpperEdges()
            {
                _light[0] = _outline[7];
                _light[1] = _outline[0];
                _light[2] = _outline[1];
                _light[3] = _outline[2];
                _light[4] = _inside[2];
                _light[5] = _inside[1];
                _light[6] = _inside[0];
                _light[7] = _inside[7];
            }
        }
    }
}
