using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A league band's tag as it stands beside a name, on a tear of the table and among the tags to win (Q189, Q199;
    /// docs/design-q198/pick/a.css, "The place tags"): the title's LOT plate in the band's own material, a base under it, a
    /// hole at its square end and its other end's corners cut. Every measure follows from its height.
    /// </summary>
    public sealed class PlaceTag : VisualElement
    {
        /// <summary>The height the design gives the shape's measures at.</summary>
        private const float DesignHeight = 46f;
        private const float Cut = 15f;
        private const float BaseDepth = 4f;
        private const float HoleMiddle = 17f;
        private const float HoleRadius = 6f;
        private const float LightDepth = 2f;

        /// <summary>The word: its size, how far from the tag's two ends it stands, and how much more room it has over it than under it.</summary>
        private const float WordSize = 26f;
        private const float WordFromTheHole = 32f;
        private const float WordFromTheEnd = 17f;
        private const float WordDrop = 3f;

        private readonly float _unit;
        private readonly Vector2[] _corners = new Vector2[6];
        private readonly Vector2[] _light = new Vector2[4];
        private TagInk _ink;

        /// <param name="height">The tag's height without its base, in units.</param>
        public PlaceTag(PlaceTagPicture picture, float height)
        {
            _unit = height / DesignHeight;
            AddToClassList(StyleNames.PlaceTag);
            AddToClassList(StyleNames.Of(picture.Band));
            pickingMode = PickingMode.Ignore;
            style.height = height;
            style.marginBottom = BaseDepth * _unit;
            style.paddingTop = WordDrop * _unit;
            style.paddingLeft = WordFromTheHole * _unit;
            style.paddingRight = WordFromTheEnd * _unit;
            Label word = PaperText.Print(StyleNames.PlaceTagWord, picture.Text);
            word.style.fontSize = WordSize * _unit;
            Add(word);
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                _ink = TagInk.Of(resolved.customStyle);
                MarkDirtyRepaint();
            });
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (_ink.Face.a <= 0f || !(width > 0f) || !(height > 0f))
            {
                return;
            }

            float cut = Cut * _unit;
            _corners[0] = new Vector2(0f, 0f);
            _corners[1] = new Vector2(width - cut, 0f);
            _corners[2] = new Vector2(width, cut);
            _corners[3] = new Vector2(width, height - cut);
            _corners[4] = new Vector2(width - cut, height);
            _corners[5] = new Vector2(0f, height);
            Shapes.FillPolygon(context, _corners, _corners.Length, new Vector2(0f, BaseDepth * _unit), _ink.Side);
            Shapes.FillPolygon(context, _corners, _corners.Length, Vector2.zero, _ink.Face);

            float light = Mathf.Max(1f, LightDepth * _unit);
            _light[0] = new Vector2(0f, 0f);
            _light[1] = new Vector2(width - cut, 0f);
            _light[2] = new Vector2(width - cut + light, light);
            _light[3] = new Vector2(0f, light);
            Shapes.FillPolygon(context, _light, _light.Length, Vector2.zero, _ink.Light);
            Shapes.FillCircle(context.painter2D, new Vector2(HoleMiddle * _unit, height / 2f), HoleRadius * _unit, _ink.Hole);
        }
    }
}
