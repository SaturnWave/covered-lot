using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// Lines of print under each other that keep their size while the longest fits their place, and are all drawn smaller
    /// alike when it does not, as a <see cref="FittedLabel"/> is by itself: the two names of a duel's opponent, beside what
    /// stands in the same row. Their place is this element's own width.
    /// </summary>
    public sealed class FittedLines : VisualElement
    {
        private readonly Label[] _lines;

        /// <param name="className">The class that gives the lines their place.</param>
        /// <param name="lineClass">Each line's class.</param>
        public FittedLines(string className, string lineClass, params string[] lines)
        {
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            _lines = new Label[lines.Length];
            for (int index = 0; index < lines.Length; index++)
            {
                // A plain label in every language: how large the lines are drawn is said here alone.
                var line = new Label(lines[index]) { pickingMode = PickingMode.Ignore };
                line.AddToClassList(lineClass);
                line.style.transformOrigin = new TransformOrigin(Length.Percent(0f), Length.Percent(50f));
                _lines[index] = line;
                Add(line);
            }

            RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        private void Fit()
        {
            float room = contentRect.width;
            if (!(room > 0f))
            {
                return;
            }

            float widest = 0f;
            foreach (Label line in _lines)
            {
                widest = Mathf.Max(widest, line.MeasureTextSize(line.text, 0f, MeasureMode.Undefined, 0f, MeasureMode.Undefined).x);
            }

            StyleScale scale = widest > room ? new Scale(Vector2.one * (room / widest)) : StyleKeyword.Null;
            foreach (Label line in _lines)
            {
                line.style.scale = scale;
            }
        }
    }
}
