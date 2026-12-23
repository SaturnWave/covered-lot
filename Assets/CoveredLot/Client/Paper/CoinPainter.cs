using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// Draws stacks of gold (docs/design-q198/kit/more.js, "coins"): coins with cut corners in the yellow of the game's pieces,
    /// one on another, the stacks of a pile side by side and a little over each other. Every measure is a fraction of a coin's
    /// width.
    /// </summary>
    internal sealed class CoinPainter
    {
        /// <summary>How high a coin's face stands on the screen, as it is seen from above.</summary>
        public const float Face = 0.42f;

        /// <summary>How thick a coin is.</summary>
        public const float Thickness = 0.2f;

        /// <summary>How far a coin's corners are cut.</summary>
        public const float Cut = 0.156f;

        /// <summary>The room a pile keeps over itself and under its foot, for its shadow.</summary>
        public const float RoomRound = 0.1f;

        private const float Step = 0.86f;

        /// <summary>The dark line under each coin's band.</summary>
        private const float Line = 0.044f;

        private const float RingWidth = 0.62f;
        private const float RingHeight = 0.2352f;
        private const float RingCut = 0.0832f;

        private readonly Ink _ink;
        private readonly Vector2[] _coin = new Vector2[8];
        private readonly Vector2[] _ring = new Vector2[8];

        public CoinPainter(Ink ink) => _ink = ink;

        /// <summary>How far from a pile's left end this stack of it begins, the first one counted as none.</summary>
        public static float LeftOf(int stack, float coin) => stack * Step * coin;

        /// <summary>How wide a pile of so many stacks is.</summary>
        public static float WidthOf(int stacks, float coin) => LeftOf(stacks - 1, coin) + coin;

        /// <summary>How high a stack of so many coins stands on the screen, from its foot to its top's far edge.</summary>
        public static float HeightOf(int coins, float coin) => ((coins * Thickness) + Face) * coin;

        /// <summary>Draws a stack whose foot's left end is here.</summary>
        public void DrawStack(MeshGenerationContext context, Vector2 foot, int coins, float coin)
        {
            Shapes.Octagon(_coin, -coin / 2f, -Face * coin / 2f, coin, Face * coin, Cut * coin);
            Vector2 lowest = foot + (new Vector2(1f, -Face) * coin / 2f);
            Shapes.FillPolygon(context, _coin, _coin.Length, lowest + (new Vector2(0.06f, 0.08f) * coin), _ink.Shadow40);
            for (int each = 0; each < coins; each++)
            {
                Vector2 at = lowest - new Vector2(0f, each * Thickness * coin);
                Shapes.FillPolygon(context, _coin, _coin.Length, at, _ink.CoinEdge);
                Shapes.FillPolygon(context, _coin, _coin.Length, at - new Vector2(0f, Line * coin), _ink.CoinBand);
            }

            DrawTop(context, lowest - new Vector2(0f, coins * Thickness * coin), coin);
        }

        /// <summary>The highest coin's face, with the ring struck in it.</summary>
        private void DrawTop(MeshGenerationContext context, Vector2 at, float coin)
        {
            Shapes.FillPolygon(context, _coin, _coin.Length, at, _ink.TopOf(Swatch.Yellow));
            Shapes.Octagon(_ring, at.x - (RingWidth * coin / 2f), at.y - (RingHeight * coin / 2f), RingWidth * coin, RingHeight * coin, RingCut * coin);
            Shapes.FillStroke(context.painter2D, _ring, _ring.Length, Mathf.Max(1f, 0.05f * coin), LineJoin.Miter, _ink.SideOf(Swatch.Yellow));
        }
    }
}
