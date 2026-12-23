using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The one closed tarp over all that costs money while the player cannot buy it (docs/design-q198/pick/shop.html, "off"):
    /// the reason is painted on it, and what lies under it shows through, all on one foot line: the packs of gold, and where
    /// the tarp has the room, a lot.
    /// </summary>
    internal sealed class ClosedCloth : VisualElement
    {
        /// <summary>The tarp's unit on a large window.</summary>
        private const float LargeUnit = 1.2f;

        /// <summary>The room under the cloth for its side.</summary>
        private const float SideRoom = 10f;

        /// <summary>How far in from the cloth's ends, and up from its foot, the goods under it lie.</summary>
        private const float GoodsInset = 24f;
        private const float GoodsFoot = 28f;

        private readonly Ink _ink;
        private readonly TicketForm _form;
        private readonly ReadOnlyArray<ReadOnlyArray<int>> _piles;
        private readonly PulledTarp _tarp;
        private readonly RaisedGoods _goods;
        private readonly VisualElement _words;

        public ClosedCloth(Ink ink, ShopGoodsPicture.Covered covered, TicketForm form)
        {
            _ink = ink;
            _form = form;
            _piles = covered.Piles;
            _tarp = new PulledTarp(ink);
            _goods = new RaisedGoods(ink);
            _words = Classed.Box(
                StyleNames.ClothWords,
                new PaintedLines(StyleNames.ClothLines, ShopGoodsPicture.Covered.LinesOn(form), () => ink.Tarp),
                PaperText.Sentence(StyleNames.ClothWhy, covered.Why));
            AddToClassList(StyleNames.ClosedCloth);
            pickingMode = PickingMode.Ignore;
            Add(_words);
            generateVisualContent += Draw;
            _words.RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
        }

        private float Unit => _form is TicketForm.Square or TicketForm.Wide ? LargeUnit : 1f;

        private void Draw(MeshGenerationContext context)
        {
            var size = new Vector2(layout.width, layout.height - (SideRoom * Unit));
            if (!_ink.IsResolved || !(size.x > 0f) || !(size.y > 0f))
            {
                return;
            }

            _tarp.Draw(context, size, unit: Unit, foldRoom: float.PositiveInfinity, Array.Empty<ClothLump>());
            float under = _words.layout.yMax;
            if (under > 0f)
            {
                DrawGoods(context, size, under);
            }
        }

        /// <summary>What shows through the cloth under its words.</summary>
        private void DrawGoods(MeshGenerationContext context, Vector2 cloth, float under)
        {
            float inset = GoodsInset * Unit;
            float room = cloth.x - (2f * inset);
            var foot = new Vector2(inset, cloth.y - (GoodsFoot * Unit));
            switch (_form)
            {
                case TicketForm.Wide:
                    // One lot and the largest pack, side by side.
                    _goods.DrawLot(context, foot + new Vector2(10f, -225f), cell: 54f, unit: Unit);
                    _goods.DrawPile(context, new Vector2(cloth.x - inset - 247f, foot.y + 2f), _piles[_piles.Count - 1], coin: 69f, unit: Unit);
                    break;
                case TicketForm.Square:
                    float cell = room / 5.5f;
                    float over = (foot.y - (74f * Unit) - under - (4f * cell)) / 2f;
                    if (over > 0f)
                    {
                        _goods.DrawLot(context, new Vector2((cloth.x - (5f * cell)) / 2f, under + over), cell: cell, unit: Unit);
                    }

                    _goods.DrawPiles(context, foot, _piles, room: room, most: room, unit: Unit);
                    break;
                default:
                    // The highest pile has nine coins; the height of a tenth stays free over it.
                    float most = (foot.y - under - 10f) / CoinPainter.HeightOf(10, 1f);
                    if (most > 0f)
                    {
                        _goods.DrawPiles(context, foot, _piles, room: room, most: most, unit: Unit);
                    }

                    break;
            }
        }
    }
}
