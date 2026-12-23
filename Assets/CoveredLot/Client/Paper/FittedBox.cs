using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The place of some print that belongs together, such as a name with a sign after it: the print keeps its size while it
    /// fits the place's width, and is drawn smaller as a whole when it does not, as a <see cref="FittedLabel"/> is by itself.
    /// It is laid out apart from the place, as wide as it wants to be, and the place takes its height. Its own class says
    /// where in the place it stands and toward which point it shrinks.
    /// </summary>
    public sealed class FittedBox : VisualElement
    {
        private readonly VisualElement _print;
        private readonly FollowedSize _size = new();

        /// <param name="className">The class that gives the place its width.</param>
        /// <param name="print">What stands in it.</param>
        public FittedBox(string className, VisualElement print)
        {
            _print = print;
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;

            // Only in a row does the layout leave an element placed by itself the width of its content.
            style.flexDirection = FlexDirection.Row;
            print.style.position = Position.Absolute;
            Add(print);
            RegisterCallback<GeometryChangedEvent>(_ => Fit());
            print.RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        private void Fit()
        {
            Vector2 print = _print.layout.size;
            if (!(print.x > 0f) || !(print.y > 0f))
            {
                return;
            }

            if (_size.Follow(print))
            {
                style.height = print.y;
            }

            float room = contentRect.width;
            if (room > 0f)
            {
                _print.style.scale = print.x > room ? new Scale(Vector2.one * (room / print.x)) : StyleKeyword.Null;
            }
        }
    }
}
