using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Pictures
{
    /// <summary>A pack of gold: as many coins as it looks worth, its amount and its price.</summary>
    public sealed class GoldPackPicture
    {
        internal GoldPackPicture(StoreProduct product, StorePrices prices)
        {
            Product = product;
            Stacks = StacksOf(product);
            Amount = Copy.GoldFigure(ShopGold.In(product));
            Price = prices.Of(product).Text;
        }

        public StoreProduct Product { get; }

        /// <summary>How many coins each stack of its pile has, the left one first.</summary>
        public ReadOnlyArray<int> Stacks { get; }

        /// <summary>"1,700"</summary>
        public string Amount { get; }

        /// <summary>"$4.99", as the store writes it.</summary>
        public string Price { get; }

        /// <summary>The design's piles (docs/design-q198/kit/data.js): a larger pack has more and higher stacks.</summary>
        internal static ReadOnlyArray<int> StacksOf(StoreProduct product) => product switch
        {
            StoreProduct.SmallGold => ReadOnlyArray.Of(3),
            StoreProduct.MediumGold => ReadOnlyArray.Of(5, 3),
            StoreProduct.LargeGold => ReadOnlyArray.Of(7, 5, 3),
            StoreProduct.HugeGold => ReadOnlyArray.Of(9, 8, 6, 4),
            StoreProduct.StarterPack => ReadOnlyArray.Of(9, 7, 4),
            _ => throw new ArgumentOutOfRangeException(nameof(product), product, "The product holds no gold."),
        };
    }

    /// <summary>The starter pack, half out from under its tarp, on which its words are painted.</summary>
    public sealed class StarterPackPicture
    {
        internal StarterPackPicture(StorePrices prices, StarterPackOffer offer)
        {
            Price = prices.Of(StoreProduct.StarterPack).Text;
            Badge = offer == StarterPackOffer.New ? Option.Some(Copy.NewBadge) : Option.None<string>();
        }

        public string Top { get; } = Copy.StarterPackTop;

        public string Bottom { get; } = Copy.StarterPackBottom;

        /// <summary>"1,200 GOLD AND THE SLATE SKIN"</summary>
        public string Holds { get; } = Copy.StarterPackHolds(ShopGold.In(StoreProduct.StarterPack));

        public string Once { get; } = Copy.StarterPackOnce;

        /// <summary>"NEW" the first time the player sees it; None after.</summary>
        public Option<string> Badge { get; }

        public string Price { get; }

        /// <summary>The coins beside its lot.</summary>
        public ReadOnlyArray<int> Stacks { get; } = GoldPackPicture.StacksOf(StoreProduct.StarterPack);

        /// <summary>The skin whose ground its lot stands on.</summary>
        public LotSkin Skin { get; } = LotSkin.Slate;
    }

    /// <summary>The plate that sells Remove Ads, or the flat tile in its place once it is bought. Closed set.</summary>
    public abstract class RemoveAdsPicture
    {
        private RemoveAdsPicture()
        {
        }

        public sealed class Plate : RemoveAdsPicture
        {
            internal Plate(StorePrices prices) => Price = prices.Of(StoreProduct.RemoveAds).Text;

            public string Name { get; } = Copy.RemoveAds;

            public string Brings { get; } = Copy.RemoveAdsBrings;

            public string Price { get; }
        }

        public sealed class Tile : RemoveAdsPicture
        {
            internal Tile()
            {
            }

            public string Words { get; } = Copy.AdsRemoved;
        }
    }

    /// <summary>What the shop's page has where the goods for money stand. Closed set.</summary>
    public abstract class ShopGoodsPicture
    {
        private ShopGoodsPicture()
        {
        }

        internal static ShopGoodsPicture Of(ShopPage page) => page.MoneyGoods switch
        {
            MoneyGoods.Off => new Covered(),
            MoneyGoods.Asked => new Awaited(),
            MoneyGoods.NoAnswer => new Missing(),
            MoneyGoods.OnSale sale => new OnSale(page, sale.Prices),
            _ => throw new ArgumentOutOfRangeException(nameof(page), "The shop has no picture for these goods."),
        };

        /// <summary>One closed tarp over all of them, with the reason painted on it: the player cannot buy for money.</summary>
        public sealed class Covered : ShopGoodsPicture
        {
            private static readonly ReadOnlyArray<string> ThreeLines = ReadOnlyArray.Of(Copy.MoneyOffTop, Copy.MoneyOffMiddle, Copy.MoneyOffBottom);
            private static readonly ReadOnlyArray<string> TwoLines = ReadOnlyArray.Of(Copy.MoneyOffTop + " " + Copy.MoneyOffMiddle, Copy.MoneyOffBottom);

            internal Covered()
            {
            }

            public string Why { get; } = Copy.MoneyOffWhy;

            /// <summary>The coins of each pack of gold under it, from the smallest, which show through.</summary>
            public ReadOnlyArray<ReadOnlyArray<int>> Piles { get; } = ReadOnlyArray.CopyOf(ShopGold.Packs.Select(GoldPackPicture.StacksOf));

            /// <summary>The lines painted on it: a tablet held upright has the width for two.</summary>
            public static ReadOnlyArray<string> LinesOn(TicketForm form) => form == TicketForm.Tall ? TwoLines : ThreeLines;
        }

        /// <summary>Their place, empty while the store is asked; the words come only when it takes a while.</summary>
        public sealed class Awaited : ShopGoodsPicture
        {
            internal Awaited()
            {
            }

            public string Words { get; } = Copy.DailyAsking;
        }

        /// <summary>Their place, empty because the store did not answer.</summary>
        public sealed class Missing : ShopGoodsPicture
        {
            private static readonly ReadOnlyArray<string> TwoLines = ReadOnlyArray.Of(Copy.StoreSilentTop, Copy.StoreSilentBottom);
            private static readonly ReadOnlyArray<string> ThreeLines = ReadOnlyArray.Of(Copy.StoreSilentFirst, Copy.StoreSilentSecond, Copy.StoreSilentThird);

            internal Missing()
            {
            }

            public string TryAgain { get; } = Copy.TryAgain;

            /// <summary>What happened, one line to a row of the empty place.</summary>
            public static ReadOnlyArray<string> LinesOn(TicketForm form) => form is TicketForm.Square or TicketForm.Wide ? ThreeLines : TwoLines;
        }

        public sealed class OnSale : ShopGoodsPicture
        {
            internal OnSale(ShopPage page, StorePrices prices)
            {
                StarterPack = page.StarterPack == StarterPackOffer.None ? Option.None<StarterPackPicture>() : Option.Some(new StarterPackPicture(prices, page.StarterPack));
                var packs = new List<GoldPackPicture>();
                foreach (StoreProduct pack in ShopGold.Packs)
                {
                    packs.Add(new GoldPackPicture(pack, prices));
                }

                Packs = ReadOnlyArray.CopyOf(packs);
                RemoveAds = page.AdsRemoved ? new RemoveAdsPicture.Tile() : new RemoveAdsPicture.Plate(prices);
            }

            /// <summary>None before it is open to the player, and once it is theirs: the gold stands first then.</summary>
            public Option<StarterPackPicture> StarterPack { get; }

            /// <summary>From the smallest.</summary>
            public ReadOnlyArray<GoldPackPicture> Packs { get; }

            public RemoveAdsPicture RemoveAds { get; }

            public string Restore { get; } = Copy.RestorePurchases;
        }
    }

    /// <summary>What stands under a skin's name in the shop. Closed set.</summary>
    public abstract class SkinTermsPicture
    {
        private SkinTermsPicture()
        {
        }

        internal static SkinTermsPicture Of(SkinHold hold, MoneyGoods goods) => hold switch
        {
            SkinHold.ForGold => new ForGold(goods),
            SkinHold.Theirs => new Theirs(),
            SkinHold.InUse => new InUse(),
            _ => throw new ArgumentOutOfRangeException(nameof(hold), hold, "The shop has no words for this."),
        };

        public sealed class ForGold : SkinTermsPicture
        {
            internal ForGold(MoneyGoods goods)
            {
                Price = Copy.GoldPriceTag(ShopGold.SkinPrice);
                Worth = goods is MoneyGoods.OnSale sale ? Option.Some(Copy.Worth(sale.Prices.WorthOf(ShopGold.SkinPrice))) : Option.None<string>();
            }

            /// <summary>"2,100 GOLD"</summary>
            public string Price { get; }

            /// <summary>"WORTH $6.97" (K24); None while no gold is sold to the player, or the store has not said for how much.</summary>
            public Option<string> Worth { get; }
        }

        public sealed class Theirs : SkinTermsPicture
        {
            internal Theirs()
            {
            }

            public string Use { get; } = Copy.UseSkin;
        }

        public sealed class InUse : SkinTermsPicture
        {
            internal InUse()
            {
            }

            public string Words { get; } = Copy.SkinInUse;
        }
    }

    /// <summary>A skin among the others: a small lot on its ground, its name and its terms.</summary>
    public sealed class ShopSkinPicture
    {
        internal ShopSkinPicture(ShopSkin skin, MoneyGoods goods)
        {
            Skin = skin.Skin;
            Name = Copy.NameOf(skin.Skin);
            Terms = SkinTermsPicture.Of(skin.Hold, goods);
        }

        public LotSkin Skin { get; }

        public string Name { get; }

        public SkinTermsPicture Terms { get; }
    }

    /// <summary>
    /// The shop's page (Q107 to Q110), as the design the user picked draws it (docs/design-q198/pick/shop.html): the player's
    /// gold in the bar, what costs money, and the skins.
    /// </summary>
    public sealed class ShopPicture
    {
        private ShopPicture(AppScreen.Shop screen)
        {
            Gold = Copy.GoldFigure(screen.Page.Gold);
            Goods = ShopGoodsPicture.Of(screen.Page);
            var skins = new List<ShopSkinPicture>();
            foreach (ShopSkin skin in screen.Page.Skins)
            {
                skins.Add(new ShopSkinPicture(skin, screen.Page.MoneyGoods));
            }

            Skins = ReadOnlyArray.CopyOf(skins);
            WaitsForTheStore = screen.Notice == ShopNotice.AtTheStore;
            Slip = SlipPicture.Of(screen.Notice);
        }

        public string Title { get; } = Copy.ShopHeading;

        /// <summary>"1,250"</summary>
        public string Gold { get; }

        public ShopGoodsPicture Goods { get; }

        public ReadOnlyArray<ShopSkinPicture> Skins { get; }

        public string SkinsRule { get; } = Copy.SkinsRule;

        /// <summary>Whether the page takes no press but the way back: the player is in the store's window, or the store is asked what they have bought.</summary>
        public bool WaitsForTheStore { get; }

        /// <summary>What came of restoring the purchases; None while the page says nothing.</summary>
        public Option<SlipPicture> Slip { get; }

        public static ShopPicture Of(AppScreen.Shop screen) => new(screen);
    }
}
