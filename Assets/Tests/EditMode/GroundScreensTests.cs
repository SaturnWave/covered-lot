using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Grounds;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Shop;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The grounds that days at the Daily Lot give (Q222, drawn as Q229 approved), opened as a player opens them, for the
    /// players of <see cref="ShopSamples"/>. They stand on a shelf under the shop's wares, which keep their places over it. A
    /// press on one looks at it on its own page, which counts its days on a stub and leads to the Daily Lot; once it is the
    /// player's, the page and the shelf put it in use. The shelf and the stub lie where the drawing has them, and a page lies
    /// whole in two narrower windows too.
    /// </summary>
    [HostileCulture]
    public sealed class GroundScreensTests : PaperScreensFixture
    {
        /// <summary>How far two things may lie from where they belong: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        /// <summary>How far a place may lie from the drawing's, whose boxes were read in whole units: on the tablet a pixel is two thirds of one.</summary>
        private const float FromTheDrawing = 2f;

        private static readonly ShopSample[] Grounds =
        {
            ShopSample.Ground, ShopSample.GroundOfAHundred, ShopSample.GroundOfAYear, ShopSample.GroundEarned,
            ShopSample.GroundOfAMonthEarned, ShopSample.GroundOfAYearEarned, ShopSample.GroundInUse,
        };

        private static readonly PaperWindow[] Windows = PaperWindow.All.Concat(PaperWindow.Narrower).ToArray();

        /// <summary>The four lots on the shelf as they are drawn: how wide each is, and where they begin from the window's left.</summary>
        private static readonly Dictionary<string, (float Width, float[] Lefts)> DrawnShelves = new()
        {
            ["phone"] = (71f, new[] { 16f, 101.7f, 187.3f, 273f }),
            ["split"] = (81f, new[] { 16f, 110.3f, 204.7f, 299f }),
            ["tablet-up"] = (106f, new[] { 16f, 136.7f, 257.3f, 378f }),
            ["inner-up"] = (143f, new[] { 33f, 210f, 419f, 596f }),
            ["inner-side"] = (143f, new[] { 16f, 234f, 452f, 670f }),
            ["tablet-side"] = (138f, new[] { 16f, 336f, 656f, 976f }),
        };

        /// <summary>The stub on a page as it is drawn, before it is turned: its top and its height, in the order of the windows of <see cref="PaperWindow.All"/>.</summary>
        private static IEnumerable<TestCaseData> DrawnStubs()
        {
            yield return Drawn(ShopSample.Ground, (508f, 147f), (441f, 153f), (488f, 118f), (185f, 434f), (241f, 378f), (353f, 278f));
            yield return Drawn(ShopSample.GroundOfAHundred, (519f, 135f), (452f, 143f), (475f, 132f), (222f, 397f), (435f, 184f), (379f, 252f));
            yield return Drawn(ShopSample.GroundOfAYear, (513f, 142f), (443f, 151f), (469f, 138f), (312f, 307f), (286f, 333f), (365f, 266f));
            yield return Drawn(ShopSample.GroundEarned, (480f, 174f), (418f, 176f), (436f, 170f), (362f, 257f), (350f, 269f), (283f, 348f));

            static TestCaseData Drawn(ShopSample sample, params (float Top, float Height)[] stubs) => new(sample, stubs);
        }

        [Test]
        public void The_shelf_has_the_four_grounds_with_the_days_that_give_them()
        {
            ScreenHost host = ShowOnAPhone(At(ShopSample.Page));

            Assert.That(OnTheShelf(host).Select(ground => string.Join(" ", ShownElements.LabelTexts(ground))), Is.EqualTo(new[]
            {
                "COBBLE USE", "TIMBER AT 30 DAYS", "MARBLE AT 100 DAYS", "BRASS AT 365 DAYS",
            }));
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void The_shelf_s_lots_stand_where_the_drawing_has_them(PaperWindow window)
        {
            ScreenHost host = Show(At(ShopSample.Owned), window);
            Rect[] lots = OnTheShelf(host).Select(ground => TheOne(ground, StyleNames.SmallLot).worldBound).ToArray();
            (float width, float[] lefts) = DrawnShelves[window.ToString()];

            Assert.That(lots.Select(lot => lot.xMin), Is.EqualTo(lefts).Within(FromTheDrawing), "where they begin");
            Assert.That(lots.Select(lot => lot.width), Is.All.EqualTo(width).Within(FromTheDrawing), "how wide they are");
            Assert.That(lots.Select(lot => lot.yMin), Is.All.EqualTo(lots[0].yMin).Within(Rounding), "their tops, in one line");
        }

        /// <summary>The page is longer by the shelf, and nothing over it moves or shrinks for it by more than the two pixels that rounding a longer page can take.</summary>
        [Test]
        public void The_wares_stand_where_they_stood_without_the_shelf([Values(ShopSample.Page, ShopSample.Owned, ShopSample.MoneyOff, ShopSample.NoAnswer)] ShopSample sample)
        {
            foreach (PaperWindow window in Windows)
            {
                Navigator withoutDays = PlayerOver(ShopSamples.SaveOf(sample), Desks.None.With(ShopSamples.DeskOf(sample)));
                withoutDays.ShowShop();
                ScreenHost bare = Show(withoutDays, window);
                bool hadAShelf = Shows(bare.Shop, StyleNames.Grounds);
                List<Rect> before = PlacesOfTheWares(bare);
                bare.RemoveFromHierarchy();

                ScreenHost host = Show(At(sample), window);
                List<Rect> places = PlacesOfTheWares(host);
                Rect shelf = TheOne(host.Shop, StyleNames.Grounds).worldBound;

                Assert.That(hadAShelf, Is.False, "the premise: whether a player without a Daily Lot has the shelf, at " + window);
                Assert.That(places.Count, Is.EqualTo(before.Count).And.GreaterThan(2), "the wares at " + window);
                float twoPixels = (2f / window.PixelsPerUnit) + 0.01f;
                foreach ((Rect now, Rect then) in places.Zip(before, (now, then) => (now, then)))
                {
                    float moved = Mathf.Max(Vector2.Distance(now.min, then.min), Vector2.Distance(now.max, then.max));
                    Assert.That(moved, Is.LessThanOrEqualTo(twoPixels), "how far a ware at " + now + " lies from where it stood, " + then + ", at " + window);
                }

                Assert.That(places.Max(place => place.yMax), Is.LessThanOrEqualTo(shelf.yMin + Rounding), "the wares' foot, against the shelf's top, at " + window);
                host.RemoveFromHierarchy();
            }
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.All))]
        public void A_ground_is_looked_at_and_the_way_back_leads_to_the_same_place_in_the_shop(PaperWindow window)
        {
            ScreenHost host = Show(At(ShopSample.Page), window);
            ScrollView scroll = ScrollToTheEnd(host);
            float place = scroll.scrollOffset.y;

            Press(host, GroundNamed(host, "TIMBER"));
            List<string> name = Texts(host.Ground, StyleNames.PaintedLetters);
            bool looked = Shows(host, StyleNames.GroundPage);
            PressTheWayBack(host, host.Ground);

            Assert.That(place, Is.GreaterThan(0f), "the premise: how far down the shelf stands");
            Assert.That(looked, Is.True, "whether the ground's page showed");
            Assert.That(name, Is.EqualTo(new[] { "TIMBER" }), "the name painted on its page");
            Assert.That(Shows(host, StyleNames.Shop), Is.True, "whether the shop shows after the way back");
            Assert.That(scroll.scrollOffset.y, Is.EqualTo(place).Within(Rounding), "how far down the shop the player is again");
        }

        [Test]
        public void One_of_the_player_s_grounds_is_put_in_use_on_the_shelf_and_can_still_be_looked_at()
        {
            ScreenHost host = ShowOnAPhone(At(ShopSample.Page));
            ScrollToTheEnd(host);

            Click(simulate, host, GroundNamed(host, "COBBLE"), StyleNames.SkinUse);
            List<string> onTheShelf = ShownElements.LabelTexts(GroundNamed(host, "COBBLE"));
            bool isStillInTheShop = Shows(host, StyleNames.Shop);
            Press(host, GroundNamed(host, "COBBLE"));

            Assert.That(isStillInTheShop, Is.True, "whether USE left the shop as it was");
            Assert.That(onTheShelf, Is.EqualTo(new[] { "COBBLE", "IN USE" }), "the ground that is in use");
            Assert.That(host.Ink.Laid, Is.EqualTo(LotSkin.Cobble), "the skin the lots have");
            Assert.That(Shows(host, StyleNames.GroundPage), Is.True, "whether a press on it looks at it");
        }

        /// <summary>From there the player goes home, and the shop has no place left to come back to.</summary>
        [Test]
        public void The_plate_under_a_ground_still_to_come_leads_to_the_daily_lot_and_the_shop_opens_at_its_top_again()
        {
            ScreenHost host = ShowOnAPhone(At(ShopSample.Page));
            ScrollView scroll = ScrollToTheEnd(host);
            Press(host, GroundNamed(host, "TIMBER"));

            ClickReading(simulate, host, host.Ground, "DAILY LOT");
            bool isAtTheDailyLot = Shows(host, StyleNames.Daily);
            PressTheWayBack(host, host.Daily);
            bool isHome = Shows(host, StyleNames.Home);
            Press(host, TheOne(host.Home, StyleNames.HomeGold));

            Assert.That(isAtTheDailyLot, Is.True, "whether the plate led to the Daily Lot");
            Assert.That(isHome, Is.True, "whether the way back from there leads home");
            Assert.That(Shows(host, StyleNames.Shop), Is.True, "whether the shop shows");
            Assert.That(scroll.scrollOffset.y, Is.EqualTo(0f).Within(Rounding), "how far down the shop opens");
        }

        [Test]
        public void The_plate_under_an_earned_ground_puts_it_in_use()
        {
            ScreenHost host = ShowOnAPhone(At(ShopSample.GroundEarned));

            ClickReading(simulate, host, host.Ground, "USE IT");
            List<string> tile = Texts(host.Ground, StyleNames.FlatTileWords);
            List<PlateButton> plates = Plates(host.Ground, StyleNames.WordPlate);
            PressTheWayBack(host, host.Ground);

            Assert.That(tile, Is.EqualTo(new[] { "IN USE" }), "the tile in the plate's place");
            Assert.That(plates, Is.Empty, "the plates left on the page");
            Assert.That(host.Ink.Laid, Is.EqualTo(LotSkin.Cobble), "the skin the lots have");
            Assert.That(ShownElements.LabelTexts(GroundNamed(host, "COBBLE")), Is.EqualTo(new[] { "COBBLE", "IN USE" }), "the ground on the shelf");
        }

        [TestCase(ShopSample.Ground, "TIMBER AT 30 DAYS SOLVED You have 23. 7 more to go. DAILY LOT")]
        [TestCase(ShopSample.GroundEarned, "COBBLE EARNED AT 7 DAYS SOLVED USE IT")]
        [TestCase(ShopSample.GroundOfAYearEarned, "BRASS EARNED AT 365 DAYS SOLVED USE IT")]
        [TestCase(ShopSample.GroundInUse, "COBBLE EARNED AT 7 DAYS SOLVED IN USE")]
        public void A_page_says_what_gives_the_ground_and_how_far_the_player_is(ShopSample sample, string words)
        {
            ScreenHost host = ShowOnAPhone(At(sample));

            Assert.That(
                string.Join(" ", ShownElements.LabelTexts(host.Ground)),
                Is.EqualTo(words + " Skins change how the lot looks, never how it plays. SHOP 1,250"));
        }

        /// <summary>Under a hundred holes, or a year's, the stamp has no room.</summary>
        [Test]
        public void An_earned_ground_s_stub_has_its_holes_while_they_leave_the_stamp_room([ValueSource(nameof(Grounds))] ShopSample sample)
        {
            ScreenHost host = ShowOnAPhone(At(sample));

            Assert.That(Shows(host.Ground, StyleNames.GroundHoles), Is.EqualTo(sample != ShopSample.GroundOfAYearEarned));
        }

        [Test]
        public void A_page_lies_whole_in_narrower_windows_too([ValueSource(nameof(Grounds))] ShopSample sample)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Narrower)
            {
                ScreenHost host = Show(At(sample), window);
                faults.AddRange(FaultsOf(host.Ground, window).Select(fault => "at " + window + " " + fault));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [Test]
        public void The_parts_of_a_page_keep_clear_of_each_other_in_every_window([ValueSource(nameof(Grounds))] ShopSample sample)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in Windows)
            {
                ScreenHost host = Show(At(sample), window);
                (string Name, Rect Place)[] parts = new[] { StyleNames.SkinLot, StyleNames.PaintedWord, StyleNames.GroundReach, StyleNames.GroundStub, StyleNames.SkinFoot }
                    .SelectMany(name => ShownElements.WithClass(host.Ground, name).Select(part => (name, part.worldBound)))
                    .ToArray();
                Assert.That(parts.Length, Is.GreaterThanOrEqualTo(4), "the page's parts at " + window);
                faults.AddRange(parts.SelectMany((part, index) => parts.Skip(index + 1).Where(other => LieOnEachOther(part.Place, other.Place)).Select(other => "at " + window + " " + part + " lies on " + other)));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [TestCaseSource(nameof(DrawnStubs))]
        public void The_stub_lies_where_the_drawing_has_it(ShopSample sample, (float Top, float Height)[] drawn)
        {
            foreach ((PaperWindow window, (float top, float height)) in PaperWindow.All.Zip(drawn, (window, stub) => (window, stub)))
            {
                ScreenHost host = Show(At(sample), window);
                VisualElement stub = TheOne(host.Ground, StyleNames.GroundStub);
                float at = stub.parent.ChangeCoordinatesTo(host, stub.layout.position).y;

                Assert.That(at, Is.EqualTo(top).Within(FromTheDrawing), "its top at " + window);
                Assert.That(stub.layout.height, Is.EqualTo(height).Within(FromTheDrawing), "its height at " + window);
                host.RemoveFromHierarchy();
            }
        }

        /// <summary>The pattern goes on past the lot to the yard's edges. A lot has three rows at least, in the last of which its pillar stands.</summary>
        [Test]
        public void The_yard_is_laid_in_line_with_the_lot_s_cells([ValueSource(nameof(Grounds))] ShopSample sample)
        {
            foreach (PaperWindow window in Windows)
            {
                ScreenHost host = Show(At(sample), window);
                Yard yard = host.Ground.Q<Yard>();
                LotOnItsGround lot = host.Ground.Q<LotOnItsGround>();
                Assert.That(yard.Laid.TryGet(out LaidGround laid), Is.True, "whether the yard has a pattern at " + window);
                PatternPlace place = laid.Place;

                Assert.That(place.Slab.position + laid.Corner, Is.EqualTo(new Vector2(0f, 2f)), "where the pattern begins, under the light along the yard's far edge, at " + window);
                Assert.That(place.Slab.size, Is.EqualTo(yard.layout.size - new Vector2(0f, 2f)), "how far it reaches at " + window);
                Assert.That(laid.Corner.x, Is.EqualTo(lot.layout.center.x - (place.Across / 2f)).Within(Rounding), "the left end of the cells, in the middle of the lot's place, at " + window);
                Assert.That(new[] { lot.layout.width - place.Across, lot.layout.height - place.Down }, Is.All.GreaterThanOrEqualTo(3f - Rounding), "what the cells leave of the lot's place at " + window);
                Assert.That(place.Cells.Down, Is.GreaterThanOrEqualTo(3), "the rows at " + window);
                host.RemoveFromHierarchy();
            }
        }

        /// <summary>Under the wares it lies in its one flat tone, on which their print is read.</summary>
        [Test]
        public void The_shop_s_own_yard_has_no_pattern_with_a_patterned_ground_in_use()
        {
            ScreenHost host = ShowOnAPhone(At(ShopSample.GroundInUse));
            PressTheWayBack(host, host.Ground);

            Yard yard = host.Shop.Q<Yard>();

            Assert.That(yard.Ground.Skin, Is.EqualTo(LotSkin.Cobble), "the premise: the ground the yard has");
            Assert.That(yard.Laid.HasValue, Is.False, "whether its pattern lies on it");
        }

        private static bool LieOnEachOther(Rect one, Rect other) =>
            Math.Min(one.xMax, other.xMax) - Math.Max(one.xMin, other.xMin) > Rounding && Math.Min(one.yMax, other.yMax) - Math.Max(one.yMin, other.yMin) > Rounding;

        /// <summary>Scrolls the shop to its end, where the shelf stands, and gives back what scrolls.</summary>
        private ScrollView ScrollToTheEnd(ScreenHost host)
        {
            ScrollView scroll = host.Shop.Q<ScrollView>();
            ScrollTo(host, scroll, scroll.verticalScroller.highValue);

            return scroll;
        }

        private void PressTheWayBack(ScreenHost host, PaperPage page) => Click(simulate, host, page.Q<PaperBar>(), StyleNames.Press4);

        private static List<VisualElement> OnTheShelf(ScreenHost host) => ShownElements.WithClass(TheOne(host.Shop, StyleNames.Grounds), StyleNames.ShopSkin);

        private static VisualElement GroundNamed(ScreenHost host, string name) => OnTheShelf(host).Single(ground => Texts(ground, StyleNames.SkinName).Contains(name));

        /// <summary>The places of what fills the shop's yard over the shelf.</summary>
        private static List<Rect> PlacesOfTheWares(ScreenHost host)
        {
            VisualElement wares = TheOne(host.Shop, StyleNames.InHalves);
            return new[] { StyleNames.PackPrice, StyleNames.GoldPack, StyleNames.ShopSkin, StyleNames.EmptyGoodsPlate, StyleNames.SkinsRule }
                .SelectMany(name => ShownElements.WithClass(wares, name))
                .Select(ware => ware.worldBound)
                .ToList();
        }
    }
}
