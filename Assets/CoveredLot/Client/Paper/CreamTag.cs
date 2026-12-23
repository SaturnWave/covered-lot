using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The title's LOT plate in cream with an amount on it (docs/design-q198/kit/more.css, ".ltag.cream"): the gold a win pays,
    /// hung on the covered lot, or a price in the shop. It has a base under it, a hole at its square end and its other end's
    /// corners cut. The sheet gives its height as --cl-tag, and every measure of the shape and of its print follows from it; where
    /// the tag's place is too narrow for the print, that is drawn smaller.
    /// </summary>
    public sealed class CreamTag : VisualElement
    {
        /// <summary>The height the design gives the shape's measures at.</summary>
        private const float DesignHeight = 46f;
        private const float Cut = 15f;
        private const float BaseDepth = 4f;
        private const float HoleMiddle = 17f;
        private const float HoleRadius = 6f;

        /// <summary>The room before the print, which the hole takes, and the one after it.</summary>
        private const float RoomBefore = 32f;
        private const float RoomAfter = 17f;
        private const float PrintSize = 26f;

        /// <summary>The print's figures stand in the middle of the tag, for which its line lies lower by half of this.</summary>
        private const float PrintLower = 3f;

        private static readonly CustomStyleProperty<float> HeightProperty = new("--cl-tag");

        private readonly Ink _ink;
        private readonly FittedLabel _print = new(StyleNames.CreamTagWord);
        private readonly Vector2[] _corners = new Vector2[6];

        /// <param name="className">The class that gives its place and its height.</param>
        /// <param name="amount">What is printed on it.</param>
        public CreamTag(Ink ink, string className, string amount)
        {
            _ink = ink;
            AddToClassList(StyleNames.CreamTag);
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            _print.Show(amount);
            Add(_print);
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                if (resolved.customStyle.TryGetValue(HeightProperty, out float height))
                {
                    TakeHeight(height);
                }
            });
        }

        private void TakeHeight(float height)
        {
            float unit = height / DesignHeight;
            style.height = height;
            style.marginBottom = BaseDepth * unit;
            style.paddingLeft = RoomBefore * unit;
            style.paddingRight = RoomAfter * unit;
            style.paddingTop = PrintLower * unit;
            _print.style.fontSize = PrintSize * unit;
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
