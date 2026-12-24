using UnityEngine;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The bevel's three colours, the sheet's --cl-bevel-top, --cl-bevel-clear and --cl-bevel-bottom through the ink, faded
    /// as the figure that wears the bevel is, and the gradient they make down an outline (<see cref="Bevel"/>).
    /// </summary>
    public readonly struct BevelInk
    {
        private readonly Color _top;
        private readonly Color _clear;
        private readonly Color _bottom;

        private BevelInk(Color top, Color clear, Color bottom)
        {
            _top = top;
            _clear = clear;
            _bottom = bottom;
        }

        /// <summary>The ink's bevel colours under the fade; <see cref="GroundFade.None"/> keeps them as they are.</summary>
        public static BevelInk Of(Ink ink, GroundFade fade) => new(fade.Of(ink.BevelTop), fade.Of(ink.BevelClear), fade.Of(ink.BevelBottom));

        /// <summary>The bevel of a large cloth, whose light is weaker.</summary>
        public static BevelInk OnCloth(Ink ink) => new(ink.ClothBevelTop, ink.BevelClear, ink.BevelBottom);

        /// <summary>
        /// The colour a fraction of the way down the outline: the light at 0, clear at <see cref="Bevel.ClearAt"/> and the
        /// shade at 1, each channel straight between them as Unity's Gradient blends its keys, and held beyond both ends as
        /// the stroke's clamped gradient was.
        /// </summary>
        public Color At(float down)
        {
            float t = Mathf.Clamp01(down);
            return t <= Bevel.ClearAt
                ? Color.Lerp(_top, _clear, t / Bevel.ClearAt)
                : Color.Lerp(_clear, _bottom, (t - Bevel.ClearAt) / (1f - Bevel.ClearAt));
        }
    }
}
