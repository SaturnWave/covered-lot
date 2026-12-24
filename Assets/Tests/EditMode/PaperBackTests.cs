using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// Android's Back (Q200) on the screens printed on paper, as the screens take it (ScreenHost.Back). On every page of the
    /// Daily Lot, the league, the duels and the shop it does what the page's own way back does, over a slip what the slip's
    /// plate that changes nothing does, and over the choice of the player's sign what its DONE does with nothing picked. How
    /// the league works, which has no way back of its own, is left without an answer and told another time, and the card of a
    /// ground the Daily Lot has given leaves the player's lots as they are. Over a try it asks before it leaves, and Back
    /// again goes on with the try. Over the window of a development build's store it pays nothing.
    /// </summary>
    [HostileCulture]
    public sealed class PaperBackTests : PaperScreensFixture
    {
        /// <summary>The words of the plate that changes nothing, on a slip that has more than the one.</summary>
        private static readonly string[] ChangesNothing = { "BACK", "KEEP" };

        /// <summary>The samples of the league but the one page without a way back of its own.</summary>
        private static readonly LeagueSample[] LeaguePages =
            Enum.GetValues(typeof(LeagueSample)).Cast<LeagueSample>().Where(sample => sample != LeagueSample.Intro).ToArray();

        [Test]
        public void Back_on_the_day_s_page_leads_where_its_own_way_back_does([Values] DailySample sample) =>
            CheckAgainstThePlate(() => OnThePageOf(sample));

        [Test]
        public void Back_on_a_page_of_the_league_leads_where_its_own_way_back_does([ValueSource(nameof(LeaguePages))] LeagueSample sample) =>
            CheckAgainstThePlate(() => At(sample));

        [Test]
        public void Back_on_a_page_of_the_duels_leads_where_its_own_way_back_does([Values] DuelSample sample) =>
            CheckAgainstThePlate(() => At(sample));

        [Test]
        public void Back_on_a_page_of_the_shop_leads_where_its_own_way_back_does([Values] ShopSample sample) =>
            CheckAgainstThePlate(() => At(sample));

        [Test]
        public void Back_leaves_how_the_league_works_without_an_answer_and_it_is_told_another_time()
        {
            ScreenHost host = ShowOnAPhone(OnThePageOf(DailySample.FirstDay));
            Click(simulate, host, host.Daily, StyleNames.LeaguePlate);
            bool told = Shows(host, StyleNames.LeagueIntro);

            bool taken = StepBack(host);
            bool onTheDaysPage = Shows(host, StyleNames.Daily);
            List<string> badge = Texts(host.Daily, StyleNames.LeaguePlateBadge);
            Click(simulate, host, host.Daily, StyleNames.LeaguePlate);

            Assert.That(told, Is.True, "the premise: whether the plate told how the league works");
            Assert.That(taken, Is.True, "whether the screens took Back");
            Assert.That(onTheDaysPage, Is.True, "whether Back led to the day's page");
            Assert.That(badge, Is.EqualTo(new[] { "NEW" }), "the badge on the league's plate, which a player who has answered does not see");
            Assert.That(Shows(host, StyleNames.LeagueIntro), Is.True, "whether the plate tells it again");
        }

        [Test]
        public void Back_on_the_card_of_a_new_ground_keeps_the_skin_in_use_and_leads_to_the_day_s_page()
        {
            ScreenHost host = ShowOnAPhone(At(PrizeSample.Month));
            bool shown = Shows(host, StyleNames.PrizePage);

            bool taken = StepBack(host);

            Assert.That(shown, Is.True, "the premise: whether the card showed");
            Assert.That(taken, Is.True, "whether the screens took Back");
            Assert.That(host.Ink.Laid, Is.EqualTo(LotSkin.Concrete), "the skin the lots have");
            Assert.That(Shows(host, StyleNames.Daily), Is.True, "whether the day's page shows");
        }

        [Test]
        public void Back_over_a_first_try_at_the_day_s_lot_asks_and_Back_again_goes_on_with_it()
        {
            ScreenHost host = ShowOnAPhone(OnThePageOf(DailySample.TryOpen));
            ClickReading(simulate, host, host.Daily, "CONTINUE");

            CheckTheTryIsKept(host);
        }

        [Test]
        public void Back_over_a_duel_s_try_asks_and_Back_again_goes_on_with_it()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.TryOpen));
            Click(simulate, host, host.Duels, StyleNames.DuelStart);

            CheckTheTryIsKept(host);
        }

        [Test]
        public void Back_over_the_missing_connection_s_slip_stays_on_the_day_s_page()
        {
            ScreenHost host = ShowOnAPhone(OnThePageOf(DailySample.Offline));
            ClickReading(simulate, host, host.Daily, "PLAY");
            bool asked = Shows(host.Daily, StyleNames.SlipCard);

            bool taken = StepBack(host);

            Assert.That(asked, Is.True, "the premise: whether the slip came");
            Assert.That(taken, Is.True, "whether the screens took Back over the slip");
            Assert.That(Shows(host.Daily, StyleNames.SlipCard), Is.False, "whether the slip still shows");
            Assert.That(Shows(host, StyleNames.Daily), Is.True, "whether the day's page still shows");
        }

        [Test]
        public void Back_over_the_test_store_s_window_pays_nothing_and_Back_again_leaves_the_shop()
        {
            var store = new TestStore();
            ScreenHost host = Show(InTheShopOf(store), PaperWindow.Phone, Option.Some(store));
            Press(host, ShownElements.WithClass(host.Shop, StyleNames.GoldPack)[0]);
            bool asked = store.Asks.HasValue;

            bool taken = StepBack(host);
            bool asksStill = store.Asks.HasValue;
            bool isInTheShop = Shows(host, StyleNames.Shop);
            List<string> purse = Texts(host.Shop, StyleNames.PurseGold);
            StepBack(host);

            Assert.That(asked, Is.True, "the premise: whether the store asked about the pack");
            Assert.That(taken, Is.True, "whether the screens took Back over the store's window");
            Assert.That(asksStill, Is.False, "whether the store still asks");
            Assert.That(isInTheShop, Is.True, "whether the shop shows under the closed window");
            Assert.That(purse, Is.EqualTo(new[] { "1,250" }), "the purse after Back");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether Back again leads home");
        }

        /// <summary>
        /// Shows the player's page twice: once the plate of <see cref="ThePlateBack"/> leads back, and once Back does. The two
        /// end at the same screen with the same words.
        /// </summary>
        private void CheckAgainstThePlate(Func<Navigator> player)
        {
            ScreenHost pressed = ShowOnAPhone(player());
            string before = WhatShows(pressed);
            Press(pressed, ThePlateBack(pressed));
            string afterThePlate = WhatShows(pressed);
            pressed.RemoveFromHierarchy();

            ScreenHost stepped = ShowOnAPhone(player());
            bool taken = StepBack(stepped);

            Assert.That(afterThePlate, Is.Not.EqualTo(before), "the premise: whether the plate leads anywhere");
            Assert.That(taken, Is.True, "whether the screens took Back");
            Assert.That(WhatShows(stepped), Is.EqualTo(afterThePlate), "what shows after Back, beside what shows after the plate");
        }

        private void CheckTheTryIsKept(ScreenHost host)
        {
            AppScreen inPlay = host.Navigator.Screen;

            bool taken = StepBack(host);
            List<string> asked = Texts(SlipOver(host.Play), StyleNames.ButtonLabel);
            bool takenAgain = StepBack(host);

            Assert.That(inPlay.SessionInPlay.HasValue, Is.True, "the premise: whether a try is in play");
            Assert.That(taken, Is.True, "whether the screens took Back over the try");
            Assert.That(asked, Is.EqualTo(new[] { "KEEP PLAYING", "LEAVE" }), "what Back asked");
            Assert.That(takenAgain, Is.True, "whether the screens took Back over the slip");
            Assert.That(Shows(host.Play, StyleNames.SlipCard), Is.False, "whether the slip still shows after Back again");
            Assert.That(host.Navigator.Screen, Is.SameAs(inPlay), "the screen after Back twice");
        }

        /// <summary>Android's Back, and the frames after it. Returns whether the screens took it.</summary>
        private bool StepBack(ScreenHost host)
        {
            bool taken = host.Back();
            Settle(simulate, host);

            return taken;
        }

        /// <summary>
        /// The slip's plate that changes nothing where a slip lies over the page, DONE where the choice of the player's sign
        /// does, and otherwise the page's own way back.
        /// </summary>
        private static VisualElement ThePlateBack(ScreenHost host)
        {
            List<WordPlate> onASlip = ShownElements.WithClass(host, StyleNames.SlipCard).SelectMany(card => ShownElements.OfType<WordPlate>(card)).ToList();
            if (onASlip.Count > 0)
            {
                return onASlip.Single(plate => ChangesNothing.Contains(plate.Word));
            }

            return Shows(host, StyleNames.Signs)
                ? ShownElements.OfType<WordPlate>(host.League.Signs).Single()
                : ShownElements.OfType<PaperBar>(host).Single().Q(className: StyleNames.Press4);
        }

        /// <summary>The screen and the words on it.</summary>
        private static string WhatShows(ScreenHost host) =>
            host.Navigator.Screen.GetType().Name + ": " + string.Join(" | ", ShownElements.LabelTexts(host));
    }
}
