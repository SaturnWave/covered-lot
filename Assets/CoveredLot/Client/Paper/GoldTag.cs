using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The tag that hangs on the covered lot with the gold a win pays ("30 GOLD"): the title's LOT plate in cream
    /// (docs/design-q198/kit/more.css, ".ltag.cream"), a base under it, a hole at its square end and its other end's corners
    /// cut. The sheet gives its height, and every measure of the shape follows from it.
    /// </summary>
    public sealed class GoldTag : VisualElement
    {
        /// <summary>The height the design gives the shape's measures at.</summary>
        private const float DesignHeight = 46f;
        private const float Cut = 15f;
        private const float BaseDepth = 4f;
        private const float HoleMiddle = 17f;
        private const float HoleRadius = 6f;

        private readonly Ink _ink;
        private readonly Label _word = Classed.Label(StyleNames.GoldTagWord, PickingMode.Ignore);
        private readonly Vector2[] _corners = new Vector2[6];

        public GoldTag(Ink ink)
        {
            _ink = ink;
            AddToClassList(StyleNames.GoldTag);
            pickingMode = PickingMode.Ignore;
            Add(_word);
            generateVisualContent += Draw;
        }

        public void Show(string word) => _word.text = word;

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
            _corners[0] = new Vector2(0f, 0f);
            _corners[1] = new Vector2(width - cut, 0f);
            _corners[2] = new Vector2(width, cut);
            _corners[3] = new Vector2(width, height - cut);
            _corners[4] = new Vector2(width - cut, height);
            _corners[5] = new Vector2(0f, height);
            Shapes.FillPolygon(context, _corners, _corners.Length, new Vector2(0f, BaseDepth * unit), _ink.CreamBase);
            Shapes.FillPolygon(context, _corners, _corners.Length, Vector2.zero, _ink.Cream);
            Shapes.FillCircle(context.painter2D, new Vector2(HoleMiddle * unit, height / 2f), HoleRadius * unit, _ink.Mark);
        }
    }
}
