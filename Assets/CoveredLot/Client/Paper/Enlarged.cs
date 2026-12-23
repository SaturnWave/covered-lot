using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// Shows what it holds larger than that is laid out, by the sheet's --cl-zoom, and takes the room it then needs, as the
    /// design's CSS zoom does: a whole ticket, its cuts and its shadow with it, for a window with more room than a phone's.
    /// </summary>
    public sealed class Enlarged : VisualElement
    {
        private static readonly CustomStyleProperty<float> ZoomProperty = new("--cl-zoom");

        private readonly VisualElement _content;
        private readonly FollowedSize _size = new();
        private float _zoom = 1f;

        /// <param name="content">What is shown, whose own class gives its width.</param>
        /// <param name="className">The class that gives the zoom.</param>
        public Enlarged(VisualElement content, string className)
        {
            _content = content;
            AddToClassList(StyleNames.Enlarged);
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            content.style.position = Position.Absolute;
            content.style.left = 0f;
            content.style.top = 0f;
            content.style.transformOrigin = new TransformOrigin(0f, 0f);
            Add(content);
            content.RegisterCallback<GeometryChangedEvent>(_ => FollowTheContent());
            RegisterCallback<CustomStyleResolvedEvent>(ReadZoom);
        }

        private void ReadZoom(CustomStyleResolvedEvent resolved)
        {
            _zoom = resolved.customStyle.TryGetValue(ZoomProperty, out float zoom) ? zoom : 1f;
            _content.style.scale = new Scale(Vector2.one * _zoom);
            TakeRoom();
        }

        private void FollowTheContent()
        {
            if (_size.Follow(_content.layout.size))
            {
                TakeRoom();
            }
        }

        private void TakeRoom()
        {
            Vector2 size = _size.Value;
            if (size.x > 0f && size.y > 0f)
            {
                style.width = size.x * _zoom;
                style.height = size.y * _zoom;
            }
        }
    }
}
