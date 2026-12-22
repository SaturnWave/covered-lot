using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The gold beside a win's "+30": a stack of three coins with cut corners (docs/design-q198/kit/more.js, "coins"), in the
    /// yellow of the game's pieces. The sheet gives its size, 1.22 of its width in height.
    /// </summary>
    public sealed class CoinsFigure : VisualElement
    {
        private const int Coins = 3;

        // Every measure below is a fraction of a coin's width.
        private const float Thickness = 0.2f;

        /// <summary>How high a coin's face stands on the screen, as it is seen from above.</summary>
        private const float Face = 0.42f;
        private const float Cut = 0.156f;
        private const float RoomUnder = 0.1f;

        /// <summary>The dark line under each coin's band.</summary>
        private const float Line = 0.044f;

        private const float RingWidth = 0.62f;
        private const float RingHeight = 0.2352f;
        private const float RingCut = 0.0832f;

        private readonly Ink _ink;
        private readonly Vector2[] _coin = new Vector2[8];
        private readonly Vector2[] _ring = new Vector2[8];

        public CoinsFigure(Ink ink)
        {
            _ink = ink;
            AddToClassList(StyleNames.Coins);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            if (!_ink.IsResolved || !(width > 0f))
            {
                return;
            }

            Shapes.Octagon(_coin, -width / 2f, -Face * width / 2f, width, Face * width, Cut * width);
            var foot = new Vector2(width / 2f, layout.height - ((RoomUnder + (Face / 2f)) * width));
            Shapes.FillPolygon(context, _coin, _coin.Length, foot + (new Vector2(0.06f, 0.08f) * width), _ink.Shadow40);
            for (int coin = 0; coin < Coins; coin++)
            {
                var at = foot - new Vector2(0f, coin * Thickness * width);
                Shapes.FillPolygon(context, _coin, _coin.Length, at, _ink.CoinEdge);
                Shapes.FillPolygon(context, _coin, _coin.Length, at - new Vector2(0f, Line * width), _ink.CoinBand);
            }

            DrawTop(context, foot - new Vector2(0f, Coins * Thickness * width), width);
        }

        /// <summary>The highest coin's face, with the ring struck in it.</summary>
        private void DrawTop(MeshGenerationContext context, Vector2 at, float width)
        {
            Shapes.FillPolygon(context, _coin, _coin.Length, at, _ink.TopOf(Swatch.Yellow));
            Shapes.Octagon(_ring, at.x - (RingWidth * width / 2f), at.y - (RingHeight * width / 2f), RingWidth * width, RingHeight * width, RingCut * width);
            Shapes.FillStroke(context.painter2D, _ring, _ring.Length, Mathf.Max(1f, 0.05f * width), LineJoin.Miter, _ink.SideOf(Swatch.Yellow));
        }
    }
}
