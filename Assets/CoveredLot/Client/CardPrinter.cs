using System;
using System.Collections;
using CoveredLot.Client.Paper;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CoveredLot.Client
{
    /// <summary>
    /// Prints a card as a picture that is on no screen: a panel of its own, made as the game's is, draws the card into a
    /// texture, whose pixels are read back and packed as a PNG. It prints one card at a time.
    /// </summary>
    internal sealed class CardPrinter
    {
        /// <summary>A unit of the card in the picture's pixels, which makes the picture 1080 wide: as much as the apps it goes to show.</summary>
        private const int PixelsPerUnit = 3;

        /// <summary>
        /// The frames a new panel gets before its texture is read. Its styles and its layout take the first; the next ones
        /// draw what waits for them, such as a number fitted to the paper, and draw the whole into the texture.
        /// </summary>
        private const int FramesToDraw = 5;

        private readonly UIDocument _game;
        private bool _isPrinting;

        /// <param name="game">The game's document: a card's panel is made like its own, and the printing runs on its frames.</param>
        public CardPrinter(UIDocument game) => _game = game;

        /// <summary>Prints the card, unless one is being printed.</summary>
        /// <param name="card">What the picture shows, which stands on no screen.</param>
        /// <param name="printed">Takes the picture, a PNG, a few frames later.</param>
        public void Print(SharedDayCard card, Action<byte[]> printed)
        {
            if (_isPrinting)
            {
                return;
            }

            _isPrinting = true;
            _game.StartCoroutine(Printing(card, printed));
        }

        private IEnumerator Printing(SharedDayCard card, Action<byte[]> printed)
        {
            var texture = new RenderTexture(SharedDayCard.Width * PixelsPerUnit, SharedDayCard.Height * PixelsPerUnit, 24, RenderTextureFormat.ARGB32);
            PanelSettings panel = Object.Instantiate(_game.panelSettings);
            var desk = new GameObject(nameof(CardPrinter));
            try
            {
                panel.targetTexture = texture;
                panel.clearColor = true;
                panel.scaleMode = PanelScaleMode.ConstantPixelSize;
                panel.scale = PixelsPerUnit;
                UIDocument document = desk.AddComponent<UIDocument>();
                document.panelSettings = panel;
                document.rootVisualElement.Add(card);
                for (int frame = 0; frame < FramesToDraw; frame++)
                {
                    yield return null;
                }

                printed(PictureOf(texture));
            }
            finally
            {
                Object.Destroy(desk);
                Object.Destroy(panel);
                texture.Release();
                Object.Destroy(texture);
                _isPrinting = false;
            }
        }

        /// <summary>The texture's pixels as a PNG, without their opacity: a picture has none.</summary>
        private static byte[] PictureOf(RenderTexture texture)
        {
            var pixels = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            RenderTexture before = RenderTexture.active;
            try
            {
                RenderTexture.active = texture;
                pixels.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                return pixels.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = before;
                Object.Destroy(pixels);
            }
        }
    }
}
