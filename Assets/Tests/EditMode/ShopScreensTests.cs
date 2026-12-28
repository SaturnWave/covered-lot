using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Grounds;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The shop on the design's screens (Q107 to Q110, drawn as Q199 picked), driven as a player drives it, for the picked
    /// design's own player (<see cref="ShopSamples"/>), in the windows the design was drawn in. Home's plate shows the gold and
    /// opens the shop. Each page lies whole in the window, its words whole and its print sharp, and what is pressed keeps
    /// clear of a fold and of what stands beside it. A skin is looked at on its own page and got there, or used at once; what
    /// costs money is bought in the store's window, which a development build shows as a slip. While nothing is sold for
    /// money, no price in money shows.
    /// </summary>
    [HostileCulture]
    public sealed class ShopScreensTests : PaperScreensFixture
    {
        /// <summary>The least room between home's gold and the plate beside it.</summary>
        private const float ClearOfTheGold = 4f;

        /// <summary>How far two things may lie into each other: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        /// <summary>What a player presses in the shop, by its class. All of the starter pack takes a press too, for its price, which stands on it.</summary>
        private static readonly string[] Wares =
        {
            StyleNames.PackPrice, StyleNames.GoldPack, StyleNames.ShopSkin, StyleNames.AdsPlate, StyleNames.Restore, StyleNames.EmptyGoodsPlate,
        };

        [Test]
        [LongerInSwedish]
        public void A_page_of_the_shop_lies_whole_in_every_window([Values] ShopSample sample)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = Show(At(sample), window);
                faults.AddRange(FaultsOf(PageOf(host), window).Select(fault => "at " + window + " " + fault));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [Test]
        public void What_a_player_presses_keeps_clear_of_the_fold_and_of_the_rest(
            [Values(ShopSample.Page, ShopSample.Owned, ShopSample.LongPrices, ShopSample.NoAnswer)] ShopSample sample)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = Show(At(sample), window);
                List<(string Name, Rect Place)> wares = Wares.SelectMany(name => ShownElements.WithClass(host.Shop, name).Select(ware => (name, ware.worldBound))).ToList();
                Assert.That(wares.Count, Is.GreaterThanOrEqualTo(4), "what can be pressed at " + window);
                faults.AddRange(wares.Where(ware => window.FoldsThrough(ware.Place)).Select(ware => "at " + window + " on the fold: " + ware));
                faults.AddRange(wares.SelectMany((ware, index) => wares.Skip(index + 1).Where(other => LieOnEachOther(ware.Place, other.Place)).Select(other => "at " + window + " " + ware + " lies on " + other)));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        /// <summary>
        /// Sizes are rounded to the display's pixels, so a part that takes its room from another's size may rest at one density
        /// and go back and forth for ever at the next. The panel then logs an error, which fails the test.
        /// </summary>
        [Test]
        public void The_pages_come_to_rest_at_other_densities_too([Values(2f, 2.3f, 2.56f, 3.2f, 3.6f)] float pixelsPerUnit)
        {
            foreach (PaperWindow window in PaperWindow.All.Where(each => each.Size.x <= 500f).Append(PaperWindow.InnerSide))
            {
                foreach (ShopSample sample in new[]
                {
                    ShopSample.Page, ShopSample.Owned, ShopSample.NoAnswer, ShopSample.Skin,
                    ShopSample.Ground, ShopSample.GroundEarned, ShopSample.GroundOfAYearEarned,
                })
                {
                    ScreenHost host = Show(At(sample), window.At(pixelsPerUnit));
                    Assert.That(PageOf(host).worldBound.height, Is.GreaterThan(0f), "the page's height at " + window);
                    host.RemoveFromHierarchy();
                }
            }
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void The_home_s_gold_lies_whole_at_the_bar_s_left_clear_of_what_stands_beside_it(PaperWindow window)
        {
            ScreenHost host = Show(AtHome(ShopSample.Owned), window);
            VisualElement gold = TheOne(host.Home, StyleNames.HomeGold);
            Rect levels = TheOne(host.Home, StyleNames.HomeLevels).worldBound;

            Assert.That(window.HoldsClear(gold.worldBound), Is.True, "whether the plate lies whole in the window: " + gold.worldBound);
            Assert.That(gold.worldBound.xMax, Is.LessThanOrEqualTo(levels.xMin - ClearOfTheGold), "the gold's right end, against LEVELS");
            Assert.That(levels.xMax, Is.LessThan(TheOne(host.Home, StyleNames.HomeSettings).worldBound.xMin), "the right end of LEVELS, against SETTINGS");
            Assert.That(SqueezedLabels(host.Home), Is.Empty, "the home's words with less room than they need");
        }

        [Test]
        public void A_press_on_the_gold_opens_the_shop_and_the_way_back_leads_home_where_the_badge_is_gone()
        {
            ScreenHost host = ShowOnAPhone(AtHome(ShopSample.Page));
            List<string> before = ShownElements.LabelTexts(TheOne(host.Home, StyleNames.HomeGold));

            Press(host, TheOne(host.Home, StyleNames.HomeGold));
            bool shows = Shows(host, StyleNames.Shop);
            PressTheWayBack(host);

            Assert.That(before, Is.EqualTo(new[] { "1,250", "NEW" }), "the gold's plate");
            Assert.That(shows, Is.True, "whether the shop showed");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home shows after the way back");
            Assert.That(ShownElements.LabelTexts(TheOne(host.Home, StyleNames.HomeGold)), Is.EqualTo(new[] { "1,250" }), "the plate once the player has been in the shop");
        }

        /// <summary>The tickets' badges are the home's news, so the gold's stands back while one of them shows (pick/home.css, "fresh").</summary>
        [Test]
        public void The_gold_s_badge_stands_back_while_a_ticket_is_new()
        {
            ScreenHost fresh = ShowOnAPhone(AtHome(ShopSample.Page, DailySample.FirstDay, DuelSample.FirstVisit));
            bool standsBack = TheOne(fresh.Home, StyleNames.HomeGoldBadge).ClassListContains(StyleNames.HomeGoldBadgeQuiet);
            fresh.RemoveFromHierarchy();
            ScreenHost later = ShowOnAPhone(AtHome(ShopSample.Page));

            Assert.That(standsBack, Is.True, "whether the badge stands back beside new tickets");
            Assert.That(TheOne(later.Home, StyleNames.HomeGoldBadge).ClassListContains(StyleNames.HomeGoldBadgeQuiet), Is.False, "whether it does beside tickets the player knows");
        }

        [Test]
        public void A_home_without_a_shop_has_no_gold()
        {
            DailyDesk daily = DailySamples.DeskOf(DailySample.Solved, new ResourcesLevelTexts());
            ScreenHost host = ShowOnAPhone(PlayerOver(daily, LeagueSamples.DeskBeside(DailySample.Solved, daily)));

            Assert.That(Shows(host.Home, StyleNames.HomeGold), Is.False);
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void A_skin_that_gold_buys_is_looked_at_and_the_way_back_leads_to_the_same_place_in_the_shop(PaperWindow window)
        {
            ScreenHost host = Show(At(ShopSample.Owned), window);
            ScrollView scroll = host.Shop.Q<ScrollView>();
            ScrollTo(host, scroll, scroll.verticalScroller.highValue);
            float place = scroll.scrollOffset.y;

            Press(host, SkinNamed(host, "BRICK"));
            List<string> name = Texts(host.Skin, StyleNames.PaintedLetters);
            bool looked = Shows(host, StyleNames.SkinPage);
            PressTheWayBack(host);

            Assert.That(looked, Is.True, "whether the skin's page showed");
            Assert.That(name, Is.EqualTo(new[] { "BRICK" }), "the name painted on its page");
            Assert.That(Shows(host, StyleNames.Shop), Is.True, "whether the shop shows after the way back");
            Assert.That(scroll.scrollOffset.y, Is.EqualTo(place).Within(Rounding), "how far down the shop the player is again");
        }

        [Test]
        public void One_of_the_player_s_skins_is_put_in_use_at_once_and_the_lots_have_its_ground()
        {
            ScreenHost host = ShowOnAPhone(At(ShopSample.Owned));
            Color before = host.Ink.Ground.Top;

            Click(simulate, host, SkinNamed(host, "SLATE"), StyleNames.SkinUse);

            Assert.That(ShownElements.LabelTexts(SkinNamed(host, "SLATE")), Is.EqualTo(new[] { "SLATE", "IN USE" }), "the skin that is in use");
            Assert.That(ShownElements.LabelTexts(SkinNamed(host, "CONCRETE")), Is.EqualTo(new[] { "CONCRETE", "USE" }), "the one that was");
            Assert.That(host.Ink.Ground.Top, Is.EqualTo(host.Ink.GroundOf(LotSkin.Slate).Top).And.Not.EqualTo(before), "the top of the ground under the lots");
        }

        [Test]
        public void Getting_a_skin_takes_its_price_from_the_purse_and_puts_it_in_use()
        {
            ScreenHost host = ShowOnAPhone(At(ShopSample.SkinInReach));
            List<string> before = Texts(host.Skin, StyleNames.PurseGold);

            Click(simulate, host, host.Skin, StyleNames.GetPlate);

            Assert.That(before, Is.EqualTo(new[] { "2,450" }), "the purse before");
            Assert.That(Texts(host.Skin, StyleNames.PurseGold), Is.EqualTo(new[] { "350" }), "the purse after");
            Assert.That(Texts(host.Skin, StyleNames.FlatTileWords), Is.EqualTo(new[] { "IN USE" }), "the tile in the plate's place");
            Assert.That(Shows(host.Skin, StyleNames.GetPlate), Is.False, "whether GET IT still shows");
            Assert.That(host.Ink.Laid, Is.EqualTo(LotSkin.Sandstone), "the skin the lots have");
        }

        [Test]
        public void A_skin_out_of_reach_has_a_dull_plate_that_takes_no_press()
        {
            ScreenHost host = ShowOnAPhone(At(ShopSample.Skin));
            VisualElement plate = TheOne(host.Skin, StyleNames.GetPlate);

            Press(host, plate);

            Assert.That(plate.ClassListContains(StyleNames.GetPlateDull), Is.True, "whether the plate is dull");
            Assert.That(Texts(host.Skin, StyleNames.PurseGold), Is.EqualTo(new[] { "1,250" }), "the purse after the press");
        }

        [Test]
        public void A_pack_of_gold_is_bought_in_the_test_store_s_slip_or_left_there()
        {
            var store = new TestStore(DailySamples.Noon);
            ScreenHost host = Show(InTheShopOf(store), PaperWindow.Phone, Option.Some(store));
            VisualElement pack = ShownElements.WithClass(host.Shop, StyleNames.GoldPack)[0];

            Press(host, pack);
            string asked = string.Join(" ", StoreSays(host));
            PressOverAll(host, "BACK");
            List<string> left = Texts(host.Shop, StyleNames.PurseGold);
            bool isClosed = StoreSays(host).Count == 0;
            Press(host, ShownElements.WithClass(host.Shop, StyleNames.GoldPack)[0]);
            PressOverAll(host, "BUY");

            Assert.That(asked, Is.EqualTo("TEST STORE Buy 600 gold for $1.99? No money is taken. BUY BACK"), "the store's slip");
            Assert.That(left, Is.EqualTo(new[] { "1,250" }), "the purse after BACK");
            Assert.That(isClosed, Is.True, "whether the slip is gone after BACK");
            Assert.That(Texts(host.Shop, StyleNames.PurseGold), Is.EqualTo(new[] { "1,850" }), "the purse after BUY");
            Assert.That(StoreSays(host), Is.Empty, "what the store still says after BUY");
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void The_test_store_s_slip_lies_whole_over_the_shop(PaperWindow window)
        {
            var store = new TestStore(DailySamples.Noon);
            ScreenHost host = Show(InTheShopOf(store), window, Option.Some(store));

            Press(host, TheOne(host.Shop, StyleNames.PackPrice));
            VisualElement slip = StoreSlipOf(host);
            List<PlateButton> plates = ShownElements.OfType<PlateButton>(slip);

            Assert.That(window.HoldsClear(BoundOf(slip, StyleNames.SlipSheet)), Is.True, "whether its paper lies whole in the window");
            Assert.That(plates.Count, Is.EqualTo(2), "its plates");
            Assert.That(plates.Where(plate => !window.HoldsClear(plate.worldBound) || window.FoldsThrough(plate.worldBound)), Is.Empty, "the plates off the window or on its fold");
            Assert.That(SqueezedLabels(slip), Is.Empty, "its words with less room than they need");
        }

        /// <summary>A pack, a skin and Remove Ads: under the store's own window none of them opens anything.</summary>
        [Test]
        public void While_the_store_is_open_the_page_takes_no_press_but_the_way_back()
        {
            ScreenHost host = ShowOnAPhone(At(ShopSample.AtTheStore));
            AppScreen before = host.Navigator.Screen;

            Press(host, SkinNamed(host, "BRICK"));
            Press(host, TheOne(host.Shop, StyleNames.PackPrice));
            bool hasStayed = ReferenceEquals(before, host.Navigator.Screen);
            PressTheWayBack(host);

            Assert.That(hasStayed, Is.True, "whether the shop stayed as it was");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the way back leads home");
        }

        [TestCase(ShopSample.Asking)]
        [TestCase(ShopSample.NoAnswer)]
        public void While_nothing_is_sold_for_money_no_price_in_money_shows(ShopSample sample)
        {
            ScreenHost host = ShowOnAPhone(At(sample));

            Assert.That(ShownElements.LabelTexts(PageOf(host)).Where(text => text.IndexOfAny(new[] { '$' }) >= 0), Is.Empty);
        }

        [Test]
        public void A_store_that_did_not_answer_is_asked_again_by_a_press()
        {
            var store = new SilentOnce();
            ScreenHost host = ShowOnAPhone(InTheShopOf(store));
            bool wasMissing = Shows(host.Shop, StyleNames.EmptyGoods);

            Click(simulate, host, host.Shop, StyleNames.EmptyGoodsPlate);

            Assert.That(wasMissing, Is.True, "whether the goods' place was empty at first");
            Assert.That(Shows(host.Shop, StyleNames.EmptyGoods), Is.False, "whether it still is once the store answered");
            Assert.That(ShownElements.WithClass(host.Shop, StyleNames.GoldPack).Count, Is.EqualTo(4), "the packs of gold");
        }

        [Test]
        public void Restoring_says_in_a_slip_what_came_of_it_and_goes_with_BACK()
        {
            ScreenHost host = ShowOnAPhone(At(ShopSample.NothingMissing));
            List<string> says = ShownElements.LabelTexts(SlipOver(host.Shop));

            ClickReading(simulate, host, SlipOver(host.Shop), "BACK");

            Assert.That(string.Join(" ", says), Is.EqualTo("RESTORE PURCHASES You have all your purchases. BACK"), "the slip");
            Assert.That(ShownElements.LabelTexts(SlipOver(host.Shop)), Is.Empty, "the slip after BACK");
        }

        /// <summary>A tone the sheet left out would be drawn in the colour that stands for a missing one, or not at all.</summary>
        [Test]
        public void The_sheet_gives_a_patterned_ground_every_tone_it_is_drawn_in([Values(LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble, LotSkin.Brass)] LotSkin skin)
        {
            GroundInk ground = ShowOnAPhone(AtHome(ShopSample.Page)).Ink.GroundOf(skin);
            int tones = GroundPatterns.Of(skin, PatternPlace.OnASlab(41f, new LotCells(across: 8, down: 8), 8f)).Layers.Max(layer => layer.Tone) + 1;

            Assert.That((ground.Skin, ground.HasPattern), Is.EqualTo((skin, true)));
            Assert.That(Enumerable.Range(0, tones).Where(tone => ground.ToneOf(tone).a < 1f), Is.Empty, "the tones that are not a whole colour");
            Assert.That(() => ground.ToneOf(tones), Throws.InstanceOf<IndexOutOfRangeException>(), "a tone more than the pattern has");
        }

        /// <summary>The version the store gives everyone never sells for nothing: only the owner's build and the trial's have the store that takes no money.</summary>
        [Test]
        public void A_release_build_sells_nothing_through_the_test_store()
        {
            Assert.That(GameRoot.TestStoreFor(BuildKind.Release).HasValue, Is.False, "whether a release build has it");
            Assert.That(GameRoot.TestStoreFor(BuildKind.Trial).HasValue, Is.True, "whether a trial build has it");
            Assert.That(GameRoot.TestStoreFor(BuildKind.Development).HasValue, Is.True, "whether a development build has it");
        }

        private static bool LieOnEachOther(Rect one, Rect other) =>
            Math.Min(one.xMax, other.xMax) - Math.Max(one.xMin, other.xMin) > Rounding && Math.Min(one.yMax, other.yMax) - Math.Max(one.yMin, other.yMin) > Rounding;

        /// <summary>The shop's page that shows.</summary>
        private static VisualElement PageOf(ScreenHost host) => host.Navigator.Screen switch
        {
            AppScreen.Shop => host.Shop,
            AppScreen.SkinInShop => host.Skin,
            AppScreen.GroundInShop => host.Ground,
            _ => throw new AssertionException("No page of the shop shows."),
        };

        private static VisualElement SkinNamed(ScreenHost host, string name) =>
            ShownElements.WithClass(host.Shop, StyleNames.ShopSkin).Single(skin => Texts(skin, StyleNames.SkinName).Contains(name));

        /// <summary>The test store's slip, which lies over every screen, as the host's own child.</summary>
        private static VisualElement StoreSlipOf(ScreenHost host) => host.Children().OfType<SlipView>().Single();

        private static List<string> StoreSays(ScreenHost host) => ShownElements.LabelTexts(StoreSlipOf(host));

        private void PressOverAll(ScreenHost host, string word) => ClickReading(simulate, host, StoreSlipOf(host), word);

        private void PressTheWayBack(ScreenHost host) => Click(simulate, host, PageOf(host).Q<PaperBar>(), StyleNames.Press4);

        /// <summary>A store that does not answer the first time it is asked for its prices.</summary>
        private sealed class SilentOnce : IAppStore
        {
            private bool _wasAsked;

            public Action HasNews { get; set; } = () => { };

            public void AskForPrices(Action<Option<StorePrices>> answered)
            {
                answered(_wasAsked ? Option.Some(ShopSamples.Prices) : Option.None<StorePrices>());
                _wasAsked = true;
            }

            public void Buy(StoreProduct product, Action<PurchaseEnd> ended) => ended(new PurchaseEnd.NotBought());

            public void AskForPurchases(Action<Option<ReadOnlyArray<StorePurchase>>> answered) => answered(Option.None<ReadOnlyArray<StorePurchase>>());

            public void Settle(StorePurchase purchase)
            {
            }
        }
    }
}
