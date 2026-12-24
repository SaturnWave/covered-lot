using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The place of a ticket whose print keeps its sizes: it lays the ticket out over all of itself, but at least as wide as
    /// the sheet's --cl-least says that print needs. In a window with less room the whole ticket is drawn smaller instead, and
    /// fills the place all the same.
    /// </summary>
    public sealed class TicketPlace : VisualElement
    {
        private static readonly CustomStyleProperty<float> LeastProperty = new("--cl-least");

        private readonly VisualElement _ticket;
        private float _least;

        /// <param name="className">The class that gives the place its size, and the least width of what lies in it.</param>
        public TicketPlace(string className, VisualElement ticket)
        {
            _ticket = ticket;
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            ticket.style.position = Position.Absolute;
            ticket.style.left = 0f;
            ticket.style.top = 0f;
            ticket.style.transformOrigin = new TransformOrigin(0f, 0f);
            Add(ticket);
            RegisterCallback<GeometryChangedEvent>(_ => Fill());
            RegisterCallback<CustomStyleResolvedEvent>(ReadTheLeastWidth);
        }

        private void ReadTheLeastWidth(CustomStyleResolvedEvent resolved)
        {
            _least = resolved.customStyle.TryGetValue(LeastProperty, out float least) ? least : 0f;
            Fill();
        }

        private void Fill()
        {
            Vector2 room = layout.size;
            if (!(room.x > 0f) || !(room.y > 0f))
            {
                return;
            }

            float scale = room.x < _least ? room.x / _least : 1f;
            _ticket.style.width = room.x / scale;
            _ticket.style.height = room.y / scale;
            _ticket.style.scale = new Scale(Vector2.one * scale);
        }
    }
}
