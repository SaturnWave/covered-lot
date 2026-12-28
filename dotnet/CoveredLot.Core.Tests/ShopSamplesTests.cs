using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleMeta;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The captures run's samples of the shop show what the picked design's pages show (docs/design-q198/STATES.md and
    /// pick/shop.html, with the numbers of kit/data.js and pick/states.js): the same words, prices and piles of coins in each
    /// state, so the captures can be laid beside the design's pictures; and the states the design leaves to the build say what
    /// STATES.md asks of them.
    /// </summary>
    public sealed class ShopSamplesTests
    {
        private const string Gold = "600 $1.99 (3) | 1,700 $4.99 (5 3) | 3,600 $9.99 (7 5 3) | 7,800 $19.99 (9 8 6 4)";
        private const string LargeAmounts = "600 IDR\u00A029,000 (3) | 1,700 IDR\u00A079,000 (5 3) | 3,600 IDR\u00A0159,000 (7 5 3) | 7,800 IDR\u00A0329,000 (9 8 6 4)";
        private const string StarterPack = "STARTER PACK, 1,200 GOLD AND THE SLATE SKIN, ONCE PER PLAYER, ";
        private const string RemoveAds = "REMOVE ADS, No more ads between levels. $4.99";

        [Theory]
        [InlineData(ShopSample.Page, StarterPack + "NEW, $1.99 (9 7 4) | " + Gold + " | " + RemoveAds + " | RESTORE PURCHASES")]
        [InlineData(ShopSample.BeforeTheStarterPack, "no starter pack | " + Gold + " | " + RemoveAds + " | RESTORE PURCHASES")]
        [InlineData(ShopSample.PackBought, "no starter pack | " + Gold + " | " + RemoveAds + " | RESTORE PURCHASES")]
        [InlineData(ShopSample.AdsRemoved, StarterPack + "seen, $1.99 (9 7 4) | " + Gold + " | ADS REMOVED | RESTORE PURCHASES")]
        [InlineData(ShopSample.Owned, "no starter pack | " + Gold + " | ADS REMOVED | RESTORE PURCHASES")]
        [InlineData(
            ShopSample.LongPrices,
            StarterPack + "NEW, IDR\u00A029,000 (9 7 4) | " + LargeAmounts + " | REMOVE ADS, No more ads between levels. IDR\u00A079,000 | RESTORE PURCHASES")]
        [InlineData(ShopSample.Asking, "awaited: ONE MOMENT")]
        [InlineData(ShopSample.NoAnswer, "missing: TRY AGAIN")]
        public void The_goods_for_money_are_the_design_s(ShopSample sample, string says)
        {
            Assert.Equal(says, ShopWords.Of(ShopOf(sample).Goods));
        }

        [Theory]
        [InlineData(ShopSample.Page, "1,250", "CONCRETE IN USE | ASPHALT 2,100 GOLD WORTH $6.97 | SANDSTONE 2,100 GOLD WORTH $6.97 | BRICK 2,100 GOLD WORTH $6.97")]
        [InlineData(ShopSample.Owned, "2,450", "CONCRETE IN USE | SLATE [USE] | ASPHALT 2,100 GOLD WORTH $6.97 | SANDSTONE 2,100 GOLD WORTH $6.97 | BRICK 2,100 GOLD WORTH $6.97")]
        [InlineData(
            ShopSample.LongPrices,
            "1,250",
            "CONCRETE IN USE | ASPHALT 2,100 GOLD WORTH IDR\u00A0101,500 | SANDSTONE 2,100 GOLD WORTH IDR\u00A0101,500 | BRICK 2,100 GOLD WORTH IDR\u00A0101,500")]
        [InlineData(ShopSample.Asking, "1,250", "CONCRETE IN USE | ASPHALT 2,100 GOLD | SANDSTONE 2,100 GOLD | BRICK 2,100 GOLD")]
        [InlineData(ShopSample.NoAnswer, "1,250", "CONCRETE IN USE | ASPHALT 2,100 GOLD | SANDSTONE 2,100 GOLD | BRICK 2,100 GOLD")]
        public void The_skins_and_the_player_s_gold_are_the_design_s(ShopSample sample, string gold, string skins)
        {
            ShopPicture shop = ShopOf(sample);

            Assert.Equal(("SHOP", gold, "Skins change how the lot looks, never how it plays."), (shop.Title, shop.Gold, shop.SkinsRule));
            Assert.Equal(skins, string.Join(" | ", shop.Skins.Select(ShopWords.Of)));
        }

        [Fact]
        public void The_shelf_has_the_grounds_of_the_Daily_Lot_as_the_design_s_player_has_them()
        {
            Assert.All(Enum.GetValues<ShopSample>().Where(sample => PlayerOn(sample).Screen is AppScreen.Shop), sample =>
                Assert.Equal("COBBLE [USE] | TIMBER AT 30 DAYS | MARBLE AT 100 DAYS | BRASS AT 365 DAYS", string.Join(" | ", ShopOf(sample).Grounds.Select(ShopWords.Of))));
        }

        [Theory]
        [InlineData(ShopSample.Ground, "TIMBER", LotSkin.Timber, "30: AT 30 DAYS SOLVED, 23, You have 23. 7 more to go.", SkinHold.ForDays)]
        [InlineData(ShopSample.GroundOfAHundred, "MARBLE", LotSkin.Marble, "100: AT 100 DAYS SOLVED, 23, You have 23. 77 more to go.", SkinHold.ForDays)]
        [InlineData(ShopSample.GroundOfAYear, "BRASS", LotSkin.Brass, "365: AT 365 DAYS SOLVED, 23, You have 23. 342 more to go.", SkinHold.ForDays)]
        [InlineData(ShopSample.GroundEarned, "COBBLE", LotSkin.Cobble, "7: EARNED AT 7 DAYS SOLVED", SkinHold.Theirs)]
        [InlineData(ShopSample.GroundOfAMonthEarned, "TIMBER", LotSkin.Timber, "30: EARNED AT 30 DAYS SOLVED", SkinHold.Theirs)]
        [InlineData(ShopSample.GroundOfAYearEarned, "BRASS", LotSkin.Brass, "365: EARNED AT 365 DAYS SOLVED", SkinHold.Theirs)]
        [InlineData(ShopSample.GroundInUse, "COBBLE", LotSkin.Cobble, "7: EARNED AT 7 DAYS SOLVED", SkinHold.InUse)]
        public void A_ground_that_is_looked_at_says_what_the_design_s_says(ShopSample sample, string name, LotSkin skin, string stub, SkinHold hold)
        {
            GroundPicture ground = GroundPicture.Of(Assert.IsType<AppScreen.GroundInShop>(PlayerOn(sample).Screen));

            Assert.Equal(("SHOP", "1,250", name, skin, hold), (ground.Title, ground.Gold, ground.Name, ground.Skin, ground.Hold));
            Assert.Equal(stub, WordsOf(ground.Stub));
            Assert.Equal(
                ("DAILY LOT", "USE IT", "IN USE", "Skins change how the lot looks, never how it plays."),
                (ground.DailyLot, ground.Use, ground.InUse, ground.SkinsRule));
        }

        [Theory]
        [InlineData(TicketForm.Phone, "The store did/not answer.")]
        [InlineData(TicketForm.Split, "The store did/not answer.")]
        [InlineData(TicketForm.Tall, "The store did/not answer.")]
        [InlineData(TicketForm.Square, "The store/did not/answer.")]
        [InlineData(TicketForm.Wide, "The store/did not/answer.")]
        public void The_words_in_place_of_the_goods_break_as_the_design_s_do(TicketForm form, string says)
        {
            Assert.Equal(says, string.Join("/", ShopGoodsPicture.Missing.LinesOn(form)));
        }

        [Theory]
        [InlineData(ShopSample.Restored, "RESTORE PURCHASES/Your purchases+are back./", "Back Main BACK")]
        [InlineData(ShopSample.NothingMissing, "RESTORE PURCHASES/You have all+your purchases./", "Back Main BACK")]
        [InlineData(ShopSample.StoreSilent, "RESTORE PURCHASES/The store did+not answer./", "TryAgain Main TRY AGAIN, Back Plain BACK")]
        [InlineData(ShopSample.PaidLater, "NOT PAID YET/It is yours+once it is paid./", "Back Main BACK")]
        public void The_slip_says_what_came_of_the_player_s_purchases(ShopSample sample, string says, string plates)
        {
            Assert.True(ShopOf(sample).Slip.TryGet(out SlipPicture? slip));

            Assert.Equal((says, plates), (DuelWords.Of(slip), DuelWords.PlatesOf(slip)));
        }

        [Fact]
        public void Only_the_store_s_own_window_makes_the_page_wait_and_it_says_nothing_over_itself()
        {
            Assert.All(Enum.GetValues<ShopSample>().Where(sample => PlayerOn(sample).Screen is AppScreen.Shop), sample =>
                Assert.Equal(sample == ShopSample.AtTheStore, ShopOf(sample).WaitsForTheStore));
            Assert.False(ShopOf(ShopSample.AtTheStore).Slip.HasValue);
            Assert.Equal(ShopWords.Of(ShopOf(ShopSample.Page).Goods), ShopWords.Of(ShopOf(ShopSample.AtTheStore).Goods));
        }

        [Theory]
        [InlineData(ShopSample.Skin, "1,250", "2,100 GOLD WORTH $6.97", "You have 1,250. 850 more to go.", false)]
        [InlineData(ShopSample.SkinInReach, "2,450", "2,100 GOLD WORTH $6.97", "You have 2,450. You keep 350.", true)]
        [InlineData(ShopSample.SkinAtLongPrices, "1,250", "2,100 GOLD WORTH IDR\u00A0101,500", "You have 1,250. 850 more to go.", false)]
        [InlineData(ShopSample.SkinGot, "350", "got", "You have 350.", false)]
        public void A_skin_that_is_looked_at_says_what_the_design_s_says(ShopSample sample, string gold, string terms, string have, bool canGet)
        {
            SkinPicture skin = SkinOf(sample);

            Assert.Equal(("SHOP", "SANDSTONE", LotSkin.Sandstone), (skin.Title, skin.Name, skin.Skin));
            Assert.Equal((gold, terms), (skin.Gold, skin.Terms.TryGet(out SkinTermsPicture.ForGold? price) ? ShopWords.Of(price) : "got"));
            Assert.Equal((have, "GET IT", canGet, "IN USE"), (skin.Have, skin.Get, skin.CanGet, skin.InUse));
        }

        [Fact]
        public void With_exactly_the_price_the_sentence_says_that_it_is_enough()
        {
            Assert.Equal("You have 2,100. Just enough.", SkinPicture.Of(new Buyer(gold: 2100).LooksAt(LotSkin.Brick)).Have);
        }

        /// <summary>The design's six stacks for 1,250 gold: 50 coins of 84 on the open phone, 25 of 42 on a tablet held sideways.</summary>
        [Theory]
        [InlineData(1250, TicketForm.Square, 14, "14 14 14 8 0 0")]
        [InlineData(1250, TicketForm.Wide, 7, "7 7 7 4 0 0")]
        [InlineData(24, TicketForm.Square, 14, "0 0 0 0 0 0")]
        [InlineData(2099, TicketForm.Square, 14, "14 14 14 14 14 13")]
        [InlineData(2450, TicketForm.Square, 14, "14 14 14 14 14 14")]
        [InlineData(2450, TicketForm.Wide, 7, "7 7 7 7 7 7")]
        public void The_price_stands_as_six_stacks_of_which_the_player_s_gold_fills_the_first(int gold, TicketForm form, int height, string stacks)
        {
            Assert.True(SkinPicture.Of(new Buyer(gold).LooksAt(LotSkin.Brick)).SavedOn(form).TryGet(out SavedCoinsPicture? saved));

            Assert.Equal((height, stacks), (saved.Height, string.Join(" ", saved.Stacks.Select(DuelWords.Number))));
        }

        [Theory]
        [InlineData(TicketForm.Phone)]
        [InlineData(TicketForm.Split)]
        [InlineData(TicketForm.Tall)]
        public void A_narrow_window_has_no_room_for_the_stacks(TicketForm form)
        {
            Assert.False(SkinOf(ShopSample.Skin).SavedOn(form).HasValue);
        }

        [Fact]
        public void Once_the_player_has_the_skin_no_stacks_stand_for_its_price()
        {
            Assert.False(SkinOf(ShopSample.SkinGot).SavedOn(TicketForm.Square).HasValue);
        }

        /// <summary>The design's gold plate on home (pick/home.html): its badge stands for the starter pack until the player has been in the shop.</summary>
        [Fact]
        public void Home_s_plate_shows_the_player_s_gold_and_a_badge_while_the_starter_pack_is_new()
        {
            Navigator player = SamplePlayers.InTheShop(ShopSample.Page);
            Assert.Equal(("1,250", "NEW"), PlateOn(player));

            player.ShowShop();
            player.LeaveShop();
            Assert.Equal(("1,250", string.Empty), PlateOn(player));
            Assert.Equal(("1,250", string.Empty), PlateOn(SamplePlayers.InTheShop(ShopSample.BeforeTheStarterPack)));
        }

        /// <summary>The space at which no line breaks, between a currency's code and its amount, is the store's own: the rules are for the game's words.</summary>
        [Fact]
        public void Every_string_of_the_samples_pages_keeps_the_copy_rules()
        {
            IReadOnlyList<string> strings = PictureStrings.Of(Enum.GetValues<ShopSample>().Select(sample => PictureOf(PlayerOn(sample).Screen)).ToArray());

            Assert.True(strings.Count > 300, "The walk found only " + DuelWords.Number(strings.Count) + " strings.");
            Assert.Empty(strings.Select(text => text.Replace("IDR\u00A0", "IDR ", StringComparison.Ordinal)).Distinct()
                .SelectMany(text => CopyRules.BrokenBy(text).Select(rule => "'" + text + "' " + rule)));
        }

        private static (string Gold, string Badge) PlateOn(Navigator player)
        {
            Assert.True(Assert.IsType<AppScreen.Home>(player.Screen).ShopPlate.TryGet(out ShopInShort? shop));
            ShopPlatePicture plate = ShopPlatePicture.Of(shop);
            return (plate.Gold, plate.Badge.Or(string.Empty));
        }

        private static object PictureOf(AppScreen screen) => screen switch
        {
            AppScreen.Shop shop => ShopPicture.Of(shop),
            AppScreen.SkinInShop skin => SkinPicture.Of(skin),
            AppScreen.GroundInShop ground => GroundPicture.Of(ground),
            _ => throw new XunitException("A sample shows a screen that is none of the shop's: " + screen.GetType().Name),
        };

        /// <summary>"30: AT 30 DAYS SOLVED, 23, You have 23. 7 more to go.", "7: EARNED AT 7 DAYS SOLVED".</summary>
        private static string WordsOf(GroundStubPicture stub) => DuelWords.Number(stub.Days) + ": " + stub switch
        {
            GroundStubPicture.StillToCome toCome => stub.Reach + ", " + DuelWords.Number(toCome.Solved) + ", " + toCome.Have + " " + toCome.ToGo,
            GroundStubPicture.Earned earned => earned.Stamp + " " + stub.Reach,
            _ => throw new XunitException("Not the stub of a ground."),
        };

        private static ShopPicture ShopOf(ShopSample sample) => ShopPicture.Of(Assert.IsType<AppScreen.Shop>(PlayerOn(sample).Screen));

        private static SkinPicture SkinOf(ShopSample sample) => SkinPicture.Of(Assert.IsType<AppScreen.SkinInShop>(PlayerOn(sample).Screen));

        /// <summary>The design's player on the sample's page.</summary>
        private static Navigator PlayerOn(ShopSample sample)
        {
            Navigator navigator = SamplePlayers.InTheShop(sample);
            ShopSamples.Open(sample, navigator);
            return navigator;
        }

        /// <summary>A player with this much gold and nothing bought yet.</summary>
        private sealed class Buyer
        {
            private readonly Navigator _navigator;

            public Buyer(int gold) => _navigator = SamplePlayers.InTheShop(ShopSamples.SaveOf(ShopSample.Page).WithGold(new Gold(gold)), ShopSample.Page);

            public AppScreen.SkinInShop LooksAt(LotSkin skin)
            {
                _navigator.ShowShop();
                _navigator.ChooseSkin(skin);
                return Assert.IsType<AppScreen.SkinInShop>(_navigator.Screen);
            }
        }
    }
}
