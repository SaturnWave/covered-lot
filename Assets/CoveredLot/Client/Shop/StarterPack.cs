using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The starter pack (docs/design-q198/pick/shop.html, "starter"): its lot and its gold, half out from under a tarp with its
    /// name painted on it, and its price in front. A press anywhere on it is one on its price. On a narrow window it is as high
    /// as its words ask; on a large one it fills its place, its lot and its gold as large as the room under the tarp allows.
    /// </summary>
    internal sealed class StarterPack : VisualElement
    {
        /// <summary>The tarp's unit on a large window.</summary>
        private const float LargeUnit = 1.2f;

        /// <summary>The room between the words on the tarp and its folds.</summary>
        private const float ClearOfTheWords = 6f;

        private static readonly ClothLump[] NarrowLumps =
        {
            new(new Rect(0.72f, 0.42f, 0.13f, 0.42f), Facing.North),
            new(new Rect(0.875f, 0.38f, 0.09f, 0.34f), Facing.South),
            new(new Rect(0.47f, 0.77f, 0.18f, 0.2f), Facing.West),
        };

        private readonly Ink _ink;
        private readonly TicketForm _form;
        private readonly LotSkin _skin;
        private readonly LotPainter _lots;
        private readonly PulledTarp _tarp;
        private readonly VisualElement _words;
        private readonly CoinsFigure _coins;
        private readonly FollowedSize _ownSize = new();
        private readonly FollowedSize _wordsSize = new();
        private ClothLump[] _lumps = NarrowLumps;
        private LotPlace _lot;
        private float _tarpHeight;

        /// <param name="bought">What a press on it does.</param>
        public StarterPack(Ink ink, StarterPackPicture pack, TicketForm form, Action bought)
        {
            _ink = ink;
            _form = form;
            _skin = pack.Skin;
            _lots = new LotPainter(ink);
            _tarp = new PulledTarp(ink);
            _words = Classed.Box(
                StyleNames.PackWords,
                new PaintedLines(StyleNames.PackName, new[] { pack.Top, pack.Bottom }, () => ink.Tarp),
                PaperText.Print(StyleNames.PackHolds, pack.Holds),
                PaperText.Print(StyleNames.PackOnce, pack.Once));
            _coins = new CoinsFigure(ink, pack.Stacks);
            AddToClassList(StyleNames.StarterPack);
            Classed.OpenByAPress(this, bought);
            Add(_words);
            if (pack.Badge.TryGet(out string? badge))
            {
                Add(PaperText.Print(StyleNames.PackBadge, badge));
            }

            Add(_coins);
            Add(PriceOf(pack, bought));
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ => Follow());
            _words.RegisterCallback<GeometryChangedEvent>(_ => Follow());
        }

        private bool IsLarge => _form is TicketForm.Square or TicketForm.Wide;

        private float Unit => IsLarge ? LargeUnit : 1f;

        private static VisualElement PriceOf(StarterPackPicture pack, Action bought)
        {
            var price = new PlateButton(chamfer: 9, depth: 7, bought);
            price.SetTone(PlateTone.Accent);
            price.AddToClassList(StyleNames.PackPrice);
            price.AddToClassList(StyleNames.Press6);
            price.Face.Add(PaperText.Fitted(StyleNames.PackPriceWord, pack.Price));
            return price;
        }

        private void Follow()
        {
            bool isResized = _ownSize.Follow(layout.size);
            isResized |= _wordsSize.Follow(_words.layout.size);
            if (!isResized || !(_ownSize.Value.x > 0f) || !(_wordsSize.Value.y > 0f))
            {
                return;
            }

            if (IsLarge)
            {
                ArrangeInItsPlace(_ownSize.Value, _wordsSize.Value.y);
            }
            else
            {
                ArrangeUnderItsWords(_wordsSize.Value.y);
            }

            MarkDirtyRepaint();
        }

        /// <summary>On a narrow window: the lot and the gold stand at one size, and the pack is as high as they and its words need.</summary>
        private void ArrangeUnderItsWords(float words)
        {
            const float left = 5f;
            const float foot = 8f;
            const float rim = 5f;
            const float cell = 22.5f;
            const float coin = 29f;
            bool isLow = _form == TicketForm.Split;
            _tarpHeight = words + (isLow ? 38f : 42f);
            float height = _tarpHeight + (isLow ? 82f : 90f);
            style.height = height;
            var atTheTop = new LotPlace(new Vector2(left, 0f), cell, rim: rim);
            Vector2 slab = atTheTop.SizeFor(PicturedLot.Small.Cells);
            _lot = new LotPlace(new Vector2(left, height - foot - atTheTop.Thickness - slab.y), cell, rim: rim);
            PlaceCoins(coin, left: left + slab.x + 4f, foot: foot - 3f);
        }

        /// <summary>On a large window: the lot's first row lies under the tarp, and the gold stands in the middle of the room beside the lot, over its edge where it has less.</summary>
        private void ArrangeInItsPlace(Vector2 place, float words)
        {
            const float left = 4f;
            const float rim = 8f;
            const float underTheTarp = 24f;
            _tarpHeight = Mathf.Max(232f, words + 66f);
            float cell = Mathf.Min(Mathf.Min(54f, 0.141f * place.x), (place.y - _tarpHeight - 96f) / 4f);
            var atTheTarp = new LotPlace(new Vector2(left, _tarpHeight), cell, rim: rim);
            _lot = new LotPlace(new Vector2(left, _tarpHeight - underTheTarp - atTheTarp.Thickness), cell, rim: rim);

            float coin = 1.36f * cell;
            float pile = _coins.WidthAt(coin);
            float beside = place.x - _lot.SizeFor(PicturedLot.Small.Cells).x - pile - 8f;
            PlaceCoins(
                coin,
                left: Mathf.Max(0f, place.x - pile - 2f - Mathf.Max(0f, beside / 2f)),
                foot: place.y - _tarpHeight - (4f * cell) - 8f);

            float clear = (_words.layout.yMax + 8f) / _tarpHeight;
            _lumps = new ClothLump[]
            {
                new(new Rect(0.76f, 0.48f, 0.18f, 0.32f), Facing.East),
                new(new Rect(0.08f, Mathf.Max(0.74f, clear), 0.26f, 0.2f), Facing.West),
                new(new Rect(0.42f, Mathf.Max(0.7f, clear), 0.15f, 0.3f), Facing.North),
            };
        }

        /// <remarks>Every call names both distances, as two of them side by side would swap unseen.</remarks>
        private void PlaceCoins(float coin, float left, float foot)
        {
            _coins.SetCoin(coin);
            _coins.style.left = left;
            _coins.style.bottom = foot;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved || !(_tarpHeight > 0f) || !(_lot.Cell > 0f))
            {
                return;
            }

            _lots.Draw(context, _lot, PicturedLot.Small, _ink.GroundOf(_skin), LotGround.Yard);
            float foldRoom = _tarpHeight - _words.layout.yMax - (8f * Unit) - ClearOfTheWords;
            _tarp.Draw(context, new Vector2(layout.width, _tarpHeight), unit: Unit, foldRoom: foldRoom, _lumps);
        }
    }
}
