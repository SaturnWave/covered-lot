using System.Collections;
using System.IO;
using CoveredLot.Client;
using CoveredLot.Core.Layout;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CoveredLot.Bot
{
    /// <summary>
    /// A picture of the game's screens where a leg stopped, saved as a PNG. A batch-mode editor shows no screen to capture,
    /// so the game's panel is pointed at a texture of the design's phone, as the captures run points it, and the picture is
    /// read from the texture two frames later: a batch-mode editor never reaches a frame's end. The panel lays the screens
    /// out again at the texture's size, so the picture shows the leg's last state at the phone's shape; then the panel goes
    /// back to the screen.
    /// </summary>
    internal static class BotPicture
    {
        /// <summary>The design's phone, as the captures run renders it.</summary>
        private const int Width = 1080;

        private const int Height = 2424;

        /// <summary>The units the game's panel has on that phone.</summary>
        private static PanelScale Scale
        {
            get
            {
                var phone = new PixelSize(new HorizontalPixels(Width), new VerticalPixels(Height));

                return PanelScale.For(phone, new PixelRect(new HorizontalPixels(0), new VerticalPixels(0), phone));
            }
        }

        public static IEnumerator Take(GameOnScreen game, string path)
        {
            UIDocument document = game.Document;
            PanelSettings onScreen = document.panelSettings;
            var texture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            PanelSettings toTexture = Object.Instantiate(onScreen);
            var pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            try
            {
                texture.Create();
                toTexture.targetTexture = texture;
                toTexture.clearColor = true;
                PanelFit.To(toTexture, Scale);
                document.panelSettings = toTexture;
                yield return null;
                yield return null;
                RenderTexture before = RenderTexture.active;
                RenderTexture.active = texture;
                pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                pixels.Apply();
                RenderTexture.active = before;
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                document.panelSettings = onScreen;
                Object.Destroy(pixels);
                Object.Destroy(toTexture);
                texture.Release();
                Object.Destroy(texture);
            }
        }
    }
}
