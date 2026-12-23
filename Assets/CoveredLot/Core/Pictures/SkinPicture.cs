using System;
using System.Collections.Generic;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// A skin's price as stacks of coins, all as high: the coins the player has, and the dashed places of those still to come.
    /// </summary>
    public sealed class SavedCoinsPicture
    {
        /// <summary>The design's six (docs/design-q198/pick/shop.html, "saving").</summary>
        private const int StackCount = 6;

        /// <summary>What a coin of the picture is worth: twice as much where the window is wide and low.</summary>
        private const int GoldInACoin = 25;
        private const int GoldInACoinOnAWideWindow = 50;

        private SavedCoinsPicture(Gold have, Gold price, int goldInACoin)
        {
            Height = price.Value / goldInACoin / StackCount;
            var stacks = new List<int>(StackCount);
            for (int stack = 0; stack < StackCount; stack++)
            {
                stacks.Add(Math.Max(0, Math.Min(Height, (have.Value / goldInACoin) - (stack * Height))));
            }

            Stacks = ReadOnlyArray.CopyOf(stacks);
        }

        /// <summary>How many coins a full stack has.</summary>
        public int Height { get; }

        /// <summary>How many coins of each stack the player has, the left one first.</summary>
        public ReadOnlyArray<int> Stacks { get; }

        /// <summary>The stacks a window has the room for; None on a narrow one, where the sentence says it alone.</summary>
        internal static Option<SavedCoinsPicture> On(TicketForm form, Gold have, Gold price) => form switch
        {
            TicketForm.Square => Option.Some(new SavedCoinsPicture(have, price, GoldInACoin)),
            TicketForm.Wide => Option.Some(new SavedCoinsPicture(have, price, GoldInACoinOnAWideWindow)),
            _ => Option.None<SavedCoinsPicture>(),
        };
    }

    /// <summary>A skin looked at (docs/design-q198/pick/shop.html, "skin"): a large lot on its ground, its price, and the plate that gets it.</summary>
    public sealed class SkinPicture
    {
        private readonly Gold _gold;

        private SkinPicture(AppScreen.SkinInShop screen)
        {
            _gold = screen.Page.Gold;
            Skin = screen.Skin;
            Name = Copy.NameOf(screen.Skin);
            Gold = Copy.GoldFigure(_gold);
            Terms = screen.IsForSale ? Option.Some(new SkinTermsPicture.ForGold(screen.Page.MoneyGoods)) : Option.None<SkinTermsPicture.ForGold>();
            Have = screen.IsForSale ? Copy.GoldBeside(_gold, ShopGold.SkinPrice) : Copy.YouHave(_gold);
            CanGet = screen.IsForSale && screen.Page.CanPayForASkin;
        }

        public string Title { get; } = Copy.ShopHeading;

        /// <summary>"1,250", in the bar.</summary>
        public string Gold { get; }

        public LotSkin Skin { get; }

        /// <summary>"SANDSTONE"</summary>
        public string Name { get; }

        /// <summary>What it costs; None once the player has got it.</summary>
        public Option<SkinTermsPicture.ForGold> Terms { get; }

        /// <summary>"You have 1,250. 850 more to go."</summary>
        public string Have { get; }

        public string Get { get; } = Copy.GetSkin;

        /// <summary>Whether the plate gets it: the gold reaches. Otherwise the plate is dull.</summary>
        public bool CanGet { get; }

        /// <summary>On the flat tile in the plate's place, once the player has got it.</summary>
        public string InUse { get; } = Copy.SkinInUse;

        public string SkinsRule { get; } = Copy.SkinsRule;

        public static SkinPicture Of(AppScreen.SkinInShop screen) => new(screen);

        /// <summary>The price as coins on a window that has the room for them; None on the others, and once the player has got the skin.</summary>
        public Option<SavedCoinsPicture> SavedOn(TicketForm form) =>
            Terms.HasValue ? SavedCoinsPicture.On(form, _gold, ShopGold.SkinPrice) : Option.None<SavedCoinsPicture>();
    }
}
