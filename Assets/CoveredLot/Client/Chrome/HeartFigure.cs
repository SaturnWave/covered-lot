using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>
    /// The heart beside the number of the player's lives, in the colour of its --cl-icon property: filled while they hold one,
    /// its outline alone while they hold none. The sheet gives its size.
    /// </summary>
    internal sealed class HeartFigure : VisualElement
    {
        private static readonly CustomStyleProperty<Color> ColourProperty = new("--cl-icon");

        /// <summary>The outline's width on the heart's square of 24 units.</summary>
        private const float StrokeWidth = 2f;

        /// <summary>How far the fill's edge may stray from the curves, in units.</summary>
        private const float Tolerance = 0.05f;

        private Color _colour = Color.clear;
        private bool _isFilled;

        public HeartFigure()
        {
            AddToClassList(StyleNames.LivesHeart);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                _colour = resolved.customStyle.TryGetValue(ColourProperty, out Color colour) ? colour : Color.clear;
                MarkDirtyRepaint();
            });
        }

        public bool IsFilled
        {
            get => _isFilled;
            set
            {
                if (value != _isFilled)
                {
                    _isFilled = value;
                    MarkDirtyRepaint();
                }
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            float scale = resolvedStyle.width / Icons.Side;
            if (!(scale > 0f) || _colour.a <= 0f)
            {
                return;
            }

            if (_isFilled)
            {
                foreach (Vector2[] heart in Shapes.Contours(LifeHeart.Path, Vector2.zero, scale, Tolerance))
                {
                    Shapes.FillPolygon(context, heart, heart.Length, Vector2.zero, _colour);
                }
            }

            Painter2D painter = context.painter2D;
            painter.BeginPath();
            Shapes.AddPath(painter, LifeHeart.Path, Vector2.zero, scale);
            painter.strokeColor = _colour;
            painter.lineWidth = StrokeWidth * scale;
            painter.lineJoin = LineJoin.Round;
            painter.Stroke();
        }
    }
}
