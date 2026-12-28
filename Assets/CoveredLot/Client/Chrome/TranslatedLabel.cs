using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>
    /// A line of print in a language other than English, the one the screens are drawn for (docs/localisation.md), or one with
    /// an amount of the player's money in it, which is as long as their currency makes it: where its box is narrower than its
    /// words, they are drawn as much smaller. In a row its box gives way to what stands beside it, so
    /// that a longer line takes no more than the row has left; a box around it that is to give way as well does so in the
    /// sheet (.cl-translated). A figure alone, or a colour's letter, is as long in every language, and takes its room in a row as
    /// the sheet gives it.
    /// The words are scaled as they are drawn, toward the side they are set from, so that nothing around them is laid out again
    /// and their size cannot start a loop with their own layout. A label whose words break over lines by themselves stays as
    /// it is.
    /// </summary>
    internal sealed class TranslatedLabel : Label
    {
        /// <summary>A box rounded to the display's pixels may be this much narrower than its words, which then keep their size.</summary>
        private const float Rounding = 0.5f;

        /// <summary>The lines drawn at one size, the smallest that any of them needs: this one alone, until it is set with others.</summary>
        private IReadOnlyList<TranslatedLabel> _alike;

        /// <summary>The share of its size at which this line fits its own box.</summary>
        private float _share = 1f;

        public TranslatedLabel()
        {
            _alike = new[] { this };
            RegisterCallback<GeometryChangedEvent>(_ => TakeItsPlace());
            RegisterCallback<ChangeEvent<string>>(_ => TakeItsPlace());
        }

        /// <summary>
        /// Has these lines, which are read together, drawn at one size: a sentence in lines of their own, or the days' names over
        /// a week. In English, whose lines keep the size the sheet gives them, this does nothing.
        /// </summary>
        public static void SetAlike(IEnumerable<Label> lines)
        {
            List<TranslatedLabel> alike = lines.OfType<TranslatedLabel>().ToList();
            foreach (TranslatedLabel line in alike)
            {
                line._alike = alike;
            }

            if (alike.Count > 0)
            {
                alike[0].DrawAlike();
            }
        }

        private static float SideOf(TextAnchor anchor) => anchor switch
        {
            TextAnchor.UpperCenter or TextAnchor.MiddleCenter or TextAnchor.LowerCenter => 50f,
            TextAnchor.UpperRight or TextAnchor.MiddleRight or TextAnchor.LowerRight => 100f,
            _ => 0f,
        };

        /// <summary>Whether a language makes the text longer or shorter, as it does not a figure or a letter that stands alone.</summary>
        private static bool IsWords(string text) => text.Length > 1 && text.Any(char.IsLetter);

        private void TakeItsPlace()
        {
            if (IsInARow(out _))
            {
                style.flexShrink = IsWords(text) ? 1f : StyleKeyword.Null;
            }

            Fit();
        }

        private bool IsInARow(out Align setAt)
        {
            setAt = hierarchy.parent?.resolvedStyle.alignItems ?? Align.Auto;
            return hierarchy.parent?.resolvedStyle.flexDirection is FlexDirection.Row or FlexDirection.RowReverse;
        }

        /// <summary>
        /// The height the words keep as they get smaller: their baseline in a row that is set at its foot, where they stand on
        /// one line with what is beside them, and otherwise the middle, as in a plate.
        /// </summary>
        private Length HeightKept() => IsInARow(out Align setAt) && setAt == Align.FlexEnd
            ? new Length((layout.height / 2f) + (LineOfPrint.MiddleToBaseline * resolvedStyle.fontSize))
            : Length.Percent(50f);

        private void Fit()
        {
            float room = contentRect.width;
            if (!(room > 0f))
            {
                return;
            }

            float words = MeasureTextSize(text, 0f, MeasureMode.Undefined, 0f, MeasureMode.Undefined).x;
            _share = resolvedStyle.whiteSpace == WhiteSpace.NoWrap && words > room + Rounding ? room / words : 1f;
            DrawAlike();
        }

        private void DrawAlike()
        {
            float share = _alike.Min(line => line._share);
            foreach (TranslatedLabel line in _alike)
            {
                line.DrawAt(share);
            }
        }

        private void DrawAt(float share)
        {
            bool isSmaller = share < 1f;
            style.transformOrigin = isSmaller ? new TransformOrigin(Length.Percent(SideOf(resolvedStyle.unityTextAlign)), HeightKept()) : StyleKeyword.Null;
            style.scale = isSmaller ? new Scale(Vector2.one * share) : StyleKeyword.Null;
        }
    }
}
