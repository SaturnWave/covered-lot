using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A line of print that keeps its size while it fits its place and is drawn smaller when it does not: the ticket's date,
    /// whose widest numbers and names ("28", "WEDNESDAY") run past the paper at the size the others fill it. It is scaled as
    /// it is drawn, about its left end and the middle of its height, so that nothing around it is laid out again and its size
    /// cannot start a loop with its own layout. Its place is its parent's content box, from the label's own left margin on.
    /// </summary>
    public sealed class FittedLabel : Label
    {
        private bool _fitQueued;

        public FittedLabel(string className)
        {
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            style.transformOrigin = new TransformOrigin(Length.Percent(0f), Length.Percent(50f));
            RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        /// <summary>Shows this line, fitted to its place.</summary>
        public void Show(string line)
        {
            if (line == text)
            {
                return;
            }

            text = line;
            if (!_fitQueued)
            {
                _fitQueued = true;
                schedule.Execute(() =>
                {
                    _fitQueued = false;
                    Fit();
                });
            }
        }

        private void Fit()
        {
            VisualElement place = hierarchy.parent;
            if (place is null || !(place.contentRect.width > 0f))
            {
                return;
            }

            float room = place.contentRect.width - resolvedStyle.marginLeft;
            float width = MeasureTextSize(text, 0f, MeasureMode.Undefined, 0f, MeasureMode.Undefined).x;
            style.scale = width > room ? new Scale(Vector2.one * (room / width)) : StyleKeyword.Null;
        }
    }
}
