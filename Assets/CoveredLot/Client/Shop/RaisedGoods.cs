using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// Draws what shows through a closed tarp of the goods under it (docs/design-q198/pick/shop.html, "covered"): each is a
    /// raised outline with a thin dark side, as the lumps in the Daily Lot's tarp are.
    /// </summary>
    internal sealed class RaisedGoods
    {
        /// <summary>The cloth over a lot past its cells, in cells.</summary>
        private const float LotRim = 0.16f;

        /// <summary>The least room between two piles that lie side by side.</summary>
        private const float PileGap = 13f;

        private readonly Ink _ink;
        private readonly Vector2[] _slab = new Vector2[4];
        private readonly Vector2[] _piece = new Vector2[6];
        private readonly Vector2[] _top = new Vector2[8];

        public RaisedGoods(Ink ink) => _ink = ink;

        /// <summary>The lot every page pictures, with the upper left corner of its first cell here.</summary>
        /// <param name="unit">The size of the cloth's unit.</param>
        /// <remarks>Every call names the cell and the unit, as two sizes side by side would swap unseen.</remarks>
        public void DrawLot(MeshGenerationContext context, Vector2 corner, float cell, float unit)
        {
            PicturedLot lot = PicturedLot.Small;
            var place = new LotPlace(corner - (Vector2.one * LotRim * cell), cell, rim: LotRim * cell);
            float side = Mathf.Min(5f * unit, 0.11f * cell);
            Vector2 slab = place.SizeFor(lot.Cells);
            _slab[0] = place.Corner;
            _slab[1] = place.Corner + new Vector2(slab.x, 0f);
            _slab[2] = place.Corner + slab;
            _slab[3] = place.Corner + new Vector2(0f, slab.y);
            Raise(context, _slab, Vector2.zero, 1.3f * side, _ink.RaisedSlab);
            foreach (PicturedPiece piece in lot.Pieces)
            {
                LotPainter.Outline(_piece, piece, cell);
                Raise(context, _piece, place.MiddleOf(piece.Row, piece.Column, piece.Cells), side, _ink.RaisedTop);
            }
        }

        /// <summary>Piles of coins on one foot line, spread from this point over the room to its right.</summary>
        /// <param name="most">How wide a coin may be; it is less where the room holds no more.</param>
        /// <remarks>Every call names the room and the most, as two sizes side by side would swap unseen.</remarks>
        public void DrawPiles(MeshGenerationContext context, Vector2 foot, ReadOnlyArray<ReadOnlyArray<int>> piles, float room, float most, float unit)
        {
            int gaps = piles.Count - 1;
            float coins = 0f;
            foreach (ReadOnlyArray<int> pile in piles)
            {
                coins += CoinPainter.WidthOf(pile.Count, 1f);
            }

            float coin = Mathf.Min(most, (room - (gaps * PileGap * unit)) / coins);
            float gap = (room - (coins * coin)) / gaps;
            foreach (ReadOnlyArray<int> pile in piles)
            {
                DrawPile(context, foot, pile, coin: coin, unit: unit);
                foot.x += CoinPainter.WidthOf(pile.Count, coin) + gap;
            }
        }

        /// <summary>A pile of coins whose foot's left end is here, the top of each of its stacks lit.</summary>
        /// <remarks>Every call names the coin's width and the unit, as two sizes side by side would swap unseen.</remarks>
        public void DrawPile(MeshGenerationContext context, Vector2 foot, ReadOnlyArray<int> stacks, float coin, float unit)
        {
            Vector2[] front = FrontOf(foot, stacks, coin);
            Raise(context, front, Vector2.zero, 4f * unit, _ink.RaisedFront);
            for (int stack = 0; stack < stacks.Count; stack++)
            {
                var corner = new Vector2(foot.x + CoinPainter.LeftOf(stack, coin), foot.y - CoinPainter.HeightOf(stacks[stack], coin));
                Shapes.Octagon(_top, corner.x, corner.y, coin, CoinPainter.Face * coin, Cut(coin));
                Shapes.FillPolygon(context, _top, _top.Length, Vector2.zero, _ink.RaisedTop);
            }
        }

        /// <summary>How far a coin's corners are cut as it shows through the cloth.</summary>
        private static float Cut(float coin) => 0.16f * coin;

        /// <summary>The outline of a whole pile, over its stacks from the left and back along its foot.</summary>
        private static Vector2[] FrontOf(Vector2 foot, ReadOnlyArray<int> stacks, float coin)
        {
            float cut = Cut(coin);
            int last = stacks.Count - 1;
            var front = new Vector2[5 + (3 * stacks.Count)];
            int at = 0;
            float over = foot.y - CoinPainter.HeightOf(stacks[0], coin);
            front[at++] = new Vector2(foot.x, foot.y - cut);
            front[at++] = new Vector2(foot.x, over + cut);
            front[at++] = new Vector2(foot.x + cut, over);
            for (int stack = 0; stack <= last; stack++)
            {
                float right = foot.x + CoinPainter.LeftOf(stack, coin) + coin;
                over = foot.y - CoinPainter.HeightOf(stacks[stack], coin);
                float under = stack < last ? foot.y - CoinPainter.HeightOf(stacks[stack + 1], coin) : foot.y - cut;
                front[at++] = new Vector2(right - cut, over);
                front[at++] = new Vector2(right, over + cut);
                front[at++] = new Vector2(right, under);
            }

            front[at++] = new Vector2(foot.x + CoinPainter.LeftOf(last, coin) + coin - cut, foot.y);
            front[at] = new Vector2(foot.x + cut, foot.y);
            return front;
        }

        private void Raise(MeshGenerationContext context, Vector2[] outline, Vector2 at, float side, Color face)
        {
            Shapes.FillPolygon(context, outline, outline.Length, at + new Vector2(0f, side), _ink.TarpFold);
            Shapes.FillPolygon(context, outline, outline.Length, at, face);
        }
    }
}
