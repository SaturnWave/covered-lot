using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The title's LOT plate in cream with an amount on it (docs/design-q198/kit/more.css, ".ltag.cream"): the gold a win pays,
    /// hung on the covered lot, or a price in the shop. It has a base under it, a hole at its square end and its other end's
    /// corners cut. The sheet gives its height as --cl-tag where the page does not, and every measure of the shape and of its
    /// print follows from it; where the tag's place is too narrow for the print, that is drawn smaller.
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

        /// <summary>How far the shadow of a tag that hangs falls to the right and down: on paper, and on the ground, which is further back.</summary>
        private static readonly Vector2 ShadowOnPaper = new(5f, 6f);
        private static readonly Vector2 ShadowOnTheGround = new(3f, 4f);

        private static readonly CustomStyleProperty<float> HeightProperty = new("--cl-tag");

        private readonly Ink _ink;

        /// <summary>What the tag throws a shadow of its own on; None for one whose place has the shadow.</summary>
        private readonly Option<TagBehind> _behind;
        private readonly FittedLabel _print = new(StyleNames.CreamTagWord);
        private readonly Vector2[] _corners = new Vector2[6];

        /// <summary>The corners of the tag and its base in one shape.</summary>
        private readonly Vector2[] _whole = new Vector2[6];

        /// <param name="className">The class that gives its place and its height.</param>
        /// <param name="amount">What is printed on it.</param>
        public CreamTag(Ink ink, string className, string amount)
            : this(ink, amount, Option.None<TagBehind>())
        {
            AddToClassList(className);
            RegisterCallback<CustomStyleResolvedEvent>(resolved =>
            {
                if (resolved.customStyle.TryGetValue(HeightProperty, out float height))
                {
                    TakeHeight(height);
                }
            });
        }

        /// <summary>A tag of this height, whatever the sheet says, that hangs before something and throws a hard shadow on it.</summary>
        public CreamTag(Ink ink, string amount, float height, TagBehind behind)
            : this(ink, amount, Option.Some(behind)) => TakeHeight(height);

        private CreamTag(Ink ink, string amount, Option<TagBehind> behind)
        {
            _ink = ink;
            _behind = behind;
            AddToClassList(StyleNames.CreamTag);
            pickingMode = PickingMode.Ignore;
            _print.Show(amount);
            Add(_print);
            generateVisualContent += Draw;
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
            var toTheBase = new Vector2(0f, BaseDepth * unit);
            if (_behind.TryGet(out TagBehind behind))
            {
                DrawShadow(context, toTheBase, behind);
            }

            Shapes.FillPolygon(context, _corners, _corners.Length, toTheBase, _ink.CreamBase);
            Shapes.FillPolygon(context, _corners, _corners.Length, Vector2.zero, _ink.Cream);
            Shapes.FillCircle(context.painter2D, new Vector2(HoleMiddle * unit, height / 2f), HoleRadius * unit, _ink.Mark);
        }

        /// <summary>The shadow of the tag and its base as one shape, the upper corners the tag's and the lower ones the base's: as dark all over.</summary>
        private void DrawShadow(MeshGenerationContext context, Vector2 toTheBase, TagBehind behind)
        {
            for (int corner = 0; corner < _corners.Length; corner++)
            {
                _whole[corner] = _corners[corner] + (corner < 3 ? Vector2.zero : toTheBase);
            }

            bool isOnPaper = behind == TagBehind.Paper;
            Shapes.FillPolygon(context, _whole, _whole.Length, isOnPaper ? ShadowOnPaper : ShadowOnTheGround, isOnPaper ? _ink.Shadow26 : _ink.Shadow34);
        }
    }
}
