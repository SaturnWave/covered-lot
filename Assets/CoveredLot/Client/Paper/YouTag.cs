using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The white tag that hangs on the player's own tarp among everyone's tries (docs/design-q198/pick/daily.css, ".ytag"):
    /// the clue tag of the game's tarps with "YOU" on it. The sheet gives its height, and the shape follows from it.
    /// </summary>
    public sealed class YouTag : VisualElement
    {
        /// <summary>The height the design gives the shape's measures at.</summary>
        private const float DesignHeight = 17f;
        private const float Cut = 3.5f;
        private const float HoleMiddle = 4.5f;
        private const float HoleRadius = 1.5f;

        private static readonly Vector2 ShadowOffset = new(0.8f, 1.8f);

        private readonly Ink _ink;
        private readonly Vector2[] _corners = new Vector2[6];

        public YouTag(Ink ink, string word)
        {
            _ink = ink;
            AddToClassList(StyleNames.YouTag);
            pickingMode = PickingMode.Ignore;
            Label print = Classed.Label(StyleNames.YouTagWord, PickingMode.Ignore);
            print.text = word;
            Add(print);
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (!_ink.IsResolved || !(width > 0f) || !(height > 0f))
            {
                return;
            }

            float unit = height / DesignHeight;
            float cut = Cut * unit;
            _corners[0] = new Vector2(cut, 0f);
            _corners[1] = new Vector2(width, 0f);
            _corners[2] = new Vector2(width, height);
            _corners[3] = new Vector2(cut, height);
            _corners[4] = new Vector2(0f, height - cut);
            _corners[5] = new Vector2(0f, cut);
            Shapes.FillPolygon(context, _corners, _corners.Length, ShadowOffset * unit, _ink.Shadow35);
            Shapes.FillPolygon(context, _corners, _corners.Length, Vector2.zero, _ink.White);
            Shapes.FillCircle(context.painter2D, new Vector2(HoleMiddle * unit, height / 2f), HoleRadius * unit, _ink.TarpSide);
        }
    }
}
