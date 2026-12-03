using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>The two lights of the design's screens (Covered Lot v2): the night lot lit from near the top, or from a third down.</summary>
    public enum Light
    {
        /// <summary>radial-gradient(130% 65% at 50% 8%, glow 0%, mid 50%, edge 100%): the code, home and rules screens.</summary>
        High,

        /// <summary>radial-gradient(130% 60% at 50% 30%, play glow 0%, mid 52%, edge 100%): the play screen.</summary>
        Play,
    }

    /// <summary>
    /// A screen's full-bleed background: the design's elliptical radial gradient, painted once into a small texture from the
    /// sheet's colours and stretched over the element, which reproduces a CSS gradient given in percentages of its box
    /// exactly, in one quad. It fills the whole panel, under the safe-area insets too, so no screen shows bars. The sheet's
    /// colours never change while the game runs, so each light's texture is made once and shared by every backdrop.
    /// </summary>
    public sealed class Backdrop : VisualElement
    {
        private const int TextureWidth = 64;
        private const int TextureHeight = 128;

        private static Texture2D? _highTexture;
        private static Texture2D? _playTexture;

        private readonly Light _light;

        public Backdrop(Light light)
        {
            _light = light;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            style.right = 0;
            style.bottom = 0;
            style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
        }

        /// <summary>Paints the gradient from the ink, once it is resolved.</summary>
        public void Paint(Ink ink)
        {
            if (!ink.IsResolved)
            {
                return;
            }

            Texture2D texture = _light == Light.Play ? (_playTexture ??= Painted(ink, _light)) : (_highTexture ??= Painted(ink, _light));
            style.backgroundImage = new StyleBackground(texture);
        }

        private static Texture2D Painted(Ink ink, Light light)
        {
            (float centreY, float radiusX, float radiusY, float middle, Color glow) = light switch
            {
                Light.Play => (0.30f, 1.30f, 0.60f, 0.52f, ink.PlayGlow),
                _ => (0.08f, 1.30f, 0.65f, 0.50f, ink.BackdropGlow),
            };

            var texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            for (int y = 0; y < TextureHeight; y++)
            {
                for (int x = 0; x < TextureWidth; x++)
                {
                    float u = (x + 0.5f) / TextureWidth;
                    float v = 1f - ((y + 0.5f) / TextureHeight);
                    float dx = (u - 0.5f) / radiusX;
                    float dy = (v - centreY) / radiusY;
                    float reach = Mathf.Sqrt((dx * dx) + (dy * dy));
                    Color colour = reach <= middle
                        ? Color.Lerp(glow, ink.BackdropMid, reach / middle)
                        : Color.Lerp(ink.BackdropMid, ink.BackdropEdge, (reach - middle) / (1f - middle));
                    texture.SetPixel(x, y, colour);
                }
            }

            texture.Apply(false, true);
            return texture;
        }
    }
}
