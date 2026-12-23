using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// A skin's price as stacks of coins (docs/design-q198/pick/shop.html, "saving"): those the player has, and the dashed
    /// places of those still to come. As wide as its place, and as high as its stacks are then.
    /// </summary>
    internal sealed class SavedCoins : VisualElement
    {
        private readonly Ink _ink;
        private readonly SavedCoinsPicture _saved;
        private readonly CoinPainter _painter;
        private readonly Func<GroundInk> _ground;
        private readonly Vector2[] _outline = new Vector2[8];
        private float _coin;

        /// <param name="ground">The ground they stand on, which an empty place shows.</param>
        public SavedCoins(Ink ink, SavedCoinsPicture saved, Func<GroundInk> ground)
        {
            _ink = ink;
            _saved = saved;
            _painter = new CoinPainter(ink);
            _ground = ground;
            AddToClassList(StyleNames.SavedCoins);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ => TakeHeight());
        }

        private void TakeHeight()
        {
            float coin = layout.width / CoinPainter.WidthOf(_saved.Stacks.Count, 1f);
            if (coin > 0f)
            {
                _coin = coin;
                style.height = CoinPainter.HeightOf(_saved.Height, coin) + (2f * CoinPainter.RoomRound * coin);
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || !(_coin > 0f))
            {
                return;
            }

            float foot = layout.height - (CoinPainter.RoomRound * _coin);
            for (int stack = 0; stack < _saved.Stacks.Count; stack++)
            {
                if (_saved.Stacks[stack] < _saved.Height)
                {
                    DrawEmptyPlace(context, new Vector2(CoinPainter.LeftOf(stack, _coin), foot), _saved.Stacks[stack]);
                }
            }

            for (int stack = 0; stack < _saved.Stacks.Count; stack++)
            {
                if (_saved.Stacks[stack] > 0)
                {
                    _painter.DrawStack(context, new Vector2(CoinPainter.LeftOf(stack, _coin), foot), _saved.Stacks[stack], _coin);
                }
            }
        }

        /// <summary>The place over the coins a stack has already, up to its full height; it hides the one behind it.</summary>
        private void DrawEmptyPlace(MeshGenerationContext context, Vector2 foot, int coins)
        {
            float face = CoinPainter.Face * _coin;
            float cut = CoinPainter.Cut * _coin;
            float left = foot.x + 1f;
            float width = _coin - 2f;
            float low = foot.y - (coins * CoinPainter.Thickness * _coin);
            float high = foot.y - CoinPainter.HeightOf(_saved.Height, _coin);
            Shapes.Octagon(_outline, left, high, width, low - high, cut);
            DrawDashed(context);
            Shapes.Octagon(_outline, left, high, width, face, cut);
            DrawDashed(context);
        }

        private void DrawDashed(MeshGenerationContext context)
        {
            Shapes.FillPolygon(context, _outline, _outline.Length, Vector2.zero, _ground().Top);
            Painter2D painter = context.painter2D;
            painter.strokeColor = _ink.CoinPlace;
            painter.lineWidth = 1.6f;
            painter.lineCap = LineCap.Butt;
            Shapes.StrokeDashedPolygon(painter, _outline, _outline.Length, Vector2.zero, 4f, 3.5f);
        }
    }
}
