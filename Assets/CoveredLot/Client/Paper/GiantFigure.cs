using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A ticket's largest figure. The sheet's --cl-giant is its size with two digits, at which it is as wide as the line under
    /// it; with three or four it is set smaller, so that it stays as wide, and its box, as high as its digits, gets lower.
    /// </summary>
    public sealed class GiantFigure : Label
    {
        private static readonly CustomStyleProperty<float> SizeProperty = new("--cl-giant");

        /// <summary>The shares of the size that three digits and four are set in.</summary>
        private const float OfThreeDigits = 0.65f;
        private const float OfFourDigits = 0.489f;

        /// <summary>How high the digits are, how far in from its box's left edge the first one starts, and the most its box has past the last one, for each unit of the size.</summary>
        private const float DigitHeight = 0.69f;
        private const float DigitInset = 0.0361f;
        private const float PastTheDigits = 0.051f;

        /// <param name="className">The class that gives the size.</param>
        /// <param name="figure">The figure in digits, up to four of them.</param>
        public GiantFigure(string className, string figure)
        {
            text = figure;
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            RegisterCallback<CustomStyleResolvedEvent>(TakeItsSize);
        }

        private void TakeItsSize(CustomStyleResolvedEvent resolved)
        {
            if (!resolved.customStyle.TryGetValue(SizeProperty, out float ofTwoDigits))
            {
                return;
            }

            float size = ofTwoDigits * ShareOf(text.Length);
            style.fontSize = size;
            style.height = DigitHeight * size;
            style.marginLeft = -DigitInset * size;
            style.marginRight = -PastTheDigits * size;
        }

        private static float ShareOf(int digits) => digits switch
        {
            <= 2 => 1f,
            3 => OfThreeDigits,
            _ => OfFourDigits,
        };
    }
}
