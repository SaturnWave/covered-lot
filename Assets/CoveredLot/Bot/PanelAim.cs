using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Bot
{
    /// <summary>A point of the game's panel, in the panel's units from its top-left corner, y down: where an element lies.</summary>
    internal readonly struct PanelPoint
    {
        public PanelPoint(Vector2 value) => Value = value;

        public Vector2 Value { get; }

        /// <summary>The point this far away, in the panel's units.</summary>
        public PanelPoint Plus(Vector2 offset) => new(Value + offset);
    }

    /// <summary>A point of the screen as the Input System's touches give it: in pixels from the bottom-left corner, y up.</summary>
    internal readonly struct TouchPoint
    {
        public TouchPoint(Vector2 value) => Value = value;

        public Vector2 Value { get; }
    }

    /// <summary>
    /// Where a touch must land for the panel to take it at a point. The Input System's UI Toolkit provider turns a touch's
    /// position into a screen position from the top-left corner (it flips y), and the panel maps that into its own units by
    /// its scale; this works the panel's map out from two screen corners (RuntimePanelUtils.ScreenToPanel) and runs it
    /// backwards, then flips y back. The panel's map is linear, so two points fix it.
    /// </summary>
    internal readonly struct PanelAim
    {
        private readonly Vector2 _panelAtOrigin;
        private readonly Vector2 _panelPerPixel;
        private readonly float _screenHeight;

        private PanelAim(Vector2 panelAtOrigin, Vector2 panelPerPixel, float screenHeight)
        {
            _panelAtOrigin = panelAtOrigin;
            _panelPerPixel = panelPerPixel;
            _screenHeight = screenHeight;
        }

        /// <summary>The aim at the panel on the screen as it is now; it fails when the screen has no size or the panel no extent.</summary>
        public static PanelAim Of(IPanel panel)
        {
            var corner = new Vector2(Screen.width, Screen.height);
            if (corner.x <= 0f || corner.y <= 0f)
            {
                throw new InvalidOperationException("The screen has no size, so no touch can land on the panel.");
            }

            Vector2 origin = RuntimePanelUtils.ScreenToPanel(panel, Vector2.zero);
            Vector2 far = RuntimePanelUtils.ScreenToPanel(panel, corner);
            Vector2 perPixel = new((far.x - origin.x) / corner.x, (far.y - origin.y) / corner.y);
            if (Mathf.Approximately(perPixel.x, 0f) || Mathf.Approximately(perPixel.y, 0f))
            {
                throw new InvalidOperationException("The panel maps the whole screen to a line, so no touch can aim at a point of it.");
            }

            return new PanelAim(origin, perPixel, corner.y);
        }

        /// <summary>The touch that the panel takes at the point.</summary>
        public TouchPoint TouchAt(PanelPoint point)
        {
            Vector2 fromTopLeft = new((point.Value.x - _panelAtOrigin.x) / _panelPerPixel.x, (point.Value.y - _panelAtOrigin.y) / _panelPerPixel.y);
            return new TouchPoint(new Vector2(fromTopLeft.x, _screenHeight - fromTopLeft.y));
        }
    }
}
