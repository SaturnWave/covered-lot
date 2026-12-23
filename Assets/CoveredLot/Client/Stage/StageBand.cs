using CoveredLot.Core.Layout;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Stage
{
    /// <summary>Where a screen has the bands of its stage: the lot's, and the bays'.</summary>
    internal static class StageBand
    {
        /// <summary>
        /// A band's rect in the column that the stage fills: its layout's offsets added up through the pieces that hold it (a
        /// screen may nest its bands in a row, a column and a panel). The offsets leave out the screen host's grow and shrink
        /// as a screen comes in, which the column shares with the stage. None before the band's first layout.
        /// </summary>
        public static Option<PanelRect> RectIn(VisualElement column, VisualElement band)
        {
            Rect rect = band.layout;
            if (!(rect.width > 0f && rect.height > 0f) || float.IsNaN(rect.x) || float.IsNaN(rect.y))
            {
                // Not laid out yet, or hidden: an element's layout is NaN before its first layout.
                return Option.None<PanelRect>();
            }

            Vector2 at = rect.position;
            for (VisualElement? holder = band.hierarchy.parent; holder is not null && holder != column; holder = holder.hierarchy.parent)
            {
                at += holder.layout.position;
            }

            if (float.IsNaN(at.x) || float.IsNaN(at.y))
            {
                return Option.None<PanelRect>();
            }

            return Option.Some(new PanelRect(
                new HorizontalPanelUnits(Mathf.Max(0, Mathf.RoundToInt(at.x))),
                new VerticalPanelUnits(Mathf.Max(0, Mathf.RoundToInt(at.y))),
                new PanelSize(new HorizontalPanelUnits(Mathf.RoundToInt(rect.width)), new VerticalPanelUnits(Mathf.RoundToInt(rect.height)))));
        }

        /// <summary>Whether the stage was laid out in a band at exactly this place and size.</summary>
        public static bool IsWhereItWas(Option<PanelRect> laid, PanelRect band) =>
            laid.TryGet(out PanelRect was)
            && was.X.Value == band.X.Value && was.Y.Value == band.Y.Value
            && was.Size.Width.Value == band.Size.Width.Value && was.Size.Height.Value == band.Size.Height.Value;
    }
}
