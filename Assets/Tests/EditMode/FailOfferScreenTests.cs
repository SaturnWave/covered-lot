using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The fail screen's offers on the play screen (P12 item 5), on the card drawn for them (Q234), driven as a player
    /// drives them in a 360 x 800 panel with the game's theme: the owner's save holds the gold and the first game, the
    /// fail's facts are given (a near miss, a rewind that can win, two moves of reach), and form A's first plain level from
    /// Level 12 is lost along a losing order. Beside the free retry the card has one more bay, a plate for each length of a
    /// rewind and the ad, and the player's gold; what the gold does not pay for is dull and takes no press; taking an option
    /// closes the card and the level goes on, with one more bay or the vehicles a rewind took back, and no dim over it, even
    /// when taken as the card comes in; the ad covers the game and grants once it has played long enough and is closed, and
    /// closed sooner it brings the card back; one that brings a rewind has the card come again for its length. The card waits
    /// for the fail's facts, and a broken analysis shows the plain card with the free retry alone, as the Example's fail does.
    /// </summary>
    [HostileCulture]
    public sealed class FailOfferScreenTests : UITestFixture
    {
        private static readonly Vector2 PhonePanel = new(360, 800);
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));
        private static readonly OfferFacts NearMissAndRewind = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(2));

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void A_fail_screen_shows_its_offers_their_prices_the_rewind_s_lengths_and_the_gold()
        {
            (ScreenHost host, _, _) = LostFromLevel12(gold: 200);

            VisualElement card = host.Play.Q(className: StyleNames.RescueCard);
            Assert.That(Shows(host.Play, StyleNames.RescueCard), Is.True, "whether the card with the rescues shows");
            Assert.That(Texts(card, StyleNames.RescueWhy), Is.EqualTo(new[] { "One more bay or a rewind can still win." }), "why they stand there");
            Assert.That(Plates(card, StyleNames.RescueChoice).Select(plate => string.Join(" ", ShownElements.LabelTexts(plate))), Is.EqualTo(new[] { "RETRY FREE", "+1 BAY 150 GOLD", "WATCH AN AD +1 BAY" }), "the plates");
            Assert.That(ShownElements.LabelTexts(card.Q(className: StyleNames.RescueRewind)), Is.EqualTo(new[] { "REWIND", "MOVES BACK", "1", "2", "50 GOLD" }), "the rewind's lengths and price");
            Assert.That(Texts(card, StyleNames.PurseGold), Is.EqualTo(new[] { "200" }), "the player's gold");
            Assert.That(Shows(card, StyleNames.RescueDull), Is.False, "whether anything is dull");
        }

        [Test]
        public void Taking_the_spare_closes_the_card_and_the_level_goes_on_with_one_more_bay()
        {
            (ScreenHost host, Navigator navigator, MemorySaves saves) = LostFromLevel12(gold: 200);
            string freeBefore = Texts(host.Play, StyleNames.FreeLine)[0];

            Click(simulate, host, host.Play, StyleNames.RescueBay);

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether the fail card still shows");
            Assert.That(Playing(navigator).Session.Outcome, Is.EqualTo(new Outcome.InPlay()), "the level's outcome");
            Assert.That(freeBefore, Is.EqualTo("0 BAYS FREE"), "the bays free at the fail");
            Assert.That(Texts(host.Play, StyleNames.FreeLine), Is.EqualTo(new[] { "1 BAY FREE" }), "the bays free after the spare");
            Assert.That(GoldKept(saves), Is.EqualTo("gold 50"), "the gold the save keeps after the spare");
        }

        [Test]
        public void A_rewind_s_length_takes_that_many_vehicles_back_into_the_lot()
        {
            (ScreenHost host, _, MemorySaves saves) = LostFromLevel12(gold: 200);
            int inTheLot = Tiles(host).Count;

            ClickReading(simulate, host, host.Play, "2");

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether the fail card still shows");
            Assert.That(Tiles(host).Count, Is.EqualTo(inTheLot + 2), "the pieces in the lot after a rewind of two");
            Assert.That(GoldKept(saves), Is.EqualTo("gold 150"), "the gold the save keeps after the rewind");
        }

        [Test]
        public void The_ad_covers_the_game_and_grants_the_spare_once_it_has_played_long_enough_and_is_closed()
        {
            var ads = new TestAds();
            (ScreenHost host, Navigator navigator, MemorySaves saves) = LostFromLevel12(gold: 0, ads);
            host.ShowAdsOf(ads);

            simulate.Click(Plates(host.Play, StyleNames.RescueAd)[0]);
            string atFirst = WordsOfTheAd(host);
            bool offersUnderIt = Shows(host.Play, StyleNames.RescueCard);
            Settle(simulate, host);
            string onceItHasPlayed = WordsOfTheAd(host);
            bool grantedBeforeTheClose = Playing(navigator).Session.SpareUsed;
            ClickReading(simulate, host, AdOver(host), "CLOSE");

            Assert.That(atFirst, Is.EqualTo("TEST AD An ad would play here. Its reward comes after 5 seconds. CLOSE"), "the ad at first");
            Assert.That(offersUnderIt, Is.False, "whether the offers showed under the ad");
            Assert.That(onceItHasPlayed, Is.EqualTo("TEST AD An ad would play here. The reward is yours. CLOSE"), "the ad once it has played long enough");
            Assert.That(grantedBeforeTheClose, Is.False, "whether the spare came before the ad was closed");
            Assert.That(WordsOfTheAd(host), Is.Empty, "what still shows of the ad");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether the fail card still shows");
            Assert.That(Playing(navigator).Session.SpareUsed, Is.True, "whether the ad granted the spare");
            Assert.That(saves.Written, Is.Empty, "the saves written: an ad costs no gold");
        }

        [Test]
        public void An_ad_closed_sooner_brings_nothing_and_the_card_comes_again()
        {
            var ads = new TestAds();
            (ScreenHost host, Navigator navigator, _) = LostFromLevel12(gold: 0, ads);
            host.ShowAdsOf(ads);
            List<string> offered = ShownElements.LabelTexts(host.Play.Q(className: StyleNames.RescueCard));

            simulate.Click(Plates(host.Play, StyleNames.RescueAd)[0]);
            LayTheAdOut(simulate);
            simulate.Click(PlateReading(AdOver(host), "CLOSE"));
            Settle(simulate, host);

            Assert.That(ads.IsShowing, Is.False, "whether an ad shows, also after the seconds of the one that was closed");
            Assert.That(Shows(host.Play, StyleNames.RescueCard), Is.True, "whether the card shows again");
            Assert.That(ShownElements.LabelTexts(host.Play.Q(className: StyleNames.RescueCard)), Is.EqualTo(offered), "what it offers");
            Assert.That(Playing(navigator).Session.SpareUsed, Is.False, "whether the ad granted the spare");
        }

        [Test]
        public void An_ad_closed_sooner_leaves_the_card_when_no_other_is_loaded()
        {
            (ScreenHost host, _, _) = LostFromLevel12(gold: 200, new OneAdClosedAtOnce());
            bool offeredOne = Shows(host.Play, StyleNames.RescueAd);

            Click(simulate, host, host.Play, StyleNames.RescueAd);

            Assert.That(offeredOne, Is.True, "the premise: whether the card offered an ad");
            Assert.That(Shows(host.Play, StyleNames.RescueCard), Is.True, "whether the card shows again");
            Assert.That(Shows(host.Play, StyleNames.RescueAd), Is.False, "whether it still offers an ad");
            Assert.That(Shows(host.Play, StyleNames.RescueBay) && Shows(host.Play, StyleNames.RescueRewind), Is.True, "whether the rest stands on it");
        }

        [Test]
        public void An_ad_that_brings_a_rewind_has_the_card_come_again_for_its_length()
        {
            var rewindAlone = new FixedAnalyst(new OfferFacts(new NearMiss.No(), RewindReach.Winnable, new MoveCount(3)));
            (ScreenHost host, Navigator navigator, MemorySaves saves) = LostFromLevel12(gold: 0, rewindAlone);
            int inTheLot = Tiles(host).Count;

            Click(simulate, host, host.Play, StyleNames.RescueAd);
            bool stillLost = Playing(navigator).Session.Outcome is Outcome.Failed;
            List<string> rewind = ShownElements.LabelTexts(host.Play.Q(className: StyleNames.RescueRewind));
            ClickReading(simulate, host, host.Play, "3");

            Assert.That(stillLost, Is.True, "whether the level stayed lost until the length was chosen");
            Assert.That(rewind, Is.EqualTo(new[] { "REWIND", "MOVES BACK", "1", "2", "3", "FREE" }), "the rewind on the card once the ad has played");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether the fail card still shows");
            Assert.That(Tiles(host).Count, Is.EqualTo(inTheLot + 3), "the pieces in the lot after it");
            Assert.That(saves.Written, Is.Empty, "the saves written: an ad costs no gold");
        }

        [Test]
        public void What_the_gold_does_not_pay_for_is_dull_and_takes_no_press_while_the_rest_does()
        {
            (ScreenHost host, Navigator navigator, MemorySaves saves) = LostFromLevel12(gold: 100);
            PlateButton spare = Plates(host.Play, StyleNames.RescueBay)[0];

            simulate.Click(spare);
            Settle(simulate, host);
            bool stillShows = Shows(host.Play, StyleNames.RescueCard);
            int written = saves.Written.Count;
            ClickReading(simulate, host, host.Play, "1");

            Assert.That(spare.ClassListContains(StyleNames.RescueDull), Is.True, "whether one more bay is dull");
            Assert.That(stillShows, Is.True, "whether the card still shows after a press on it");
            Assert.That(Playing(navigator).Session.SpareUsed, Is.False, "whether the spare was taken");
            Assert.That(written, Is.Zero, "the saves written by that press");
            Assert.That(GoldKept(saves), Is.EqualTo("gold 50"), "the gold the save keeps after the rewind, which it did pay for");
        }

        [Test]
        public void The_Example_s_fail_shows_no_offer_and_no_gold()
        {
            var navigator = new Navigator(Saves(500), Catalogue, TestOwner, StoppedClock.Instance, NoAttemptLog.Instance, NoOfferBook.Instance, new FixedAnalyst(NearMissAndRewind));
            navigator.Open(0);
            ScreenHost host = Shown(navigator);

            SlideAll(simulate, host, 0, 3, 1, 8);

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "whether the fail card shows");
            Assert.That(Shows(host.Play, StyleNames.RescueCard), Is.False, "whether it is the one with the rescues");
        }

        [Test]
        public void The_card_waits_for_the_fail_s_facts_and_then_shows_its_offers()
        {
            var analyst = new LaterAnalyst();
            (ScreenHost host, _, _) = LostFromLevel12(gold: 200, analyst);
            bool cardBeforeTheFacts = Shows(host.Play, StyleNames.FailCard);

            analyst.Finish(NearMissAndRewind);
            Settle(simulate, host);

            Assert.That(cardBeforeTheFacts, Is.False, "whether the fail card showed before the facts were in");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "whether the fail card shows once they are");
            Assert.That(Plates(host.Play, StyleNames.RescueChoice).Count, Is.EqualTo(3), "the card's plates: the retry, one more bay and the ad");
        }

        [Test]
        public void A_broken_analysis_shows_the_card_with_the_free_retry_and_no_offer()
        {
            var analyst = new LaterAnalyst();
            (ScreenHost host, Navigator navigator, _) = LostFromLevel12(gold: 200, analyst);

            analyst.Break();
            Settle(simulate, host);

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "whether the fail card shows");
            Assert.That(Shows(host.Play, StyleNames.RescueCard), Is.False, "whether it is the one with the rescues");
            Assert.That(navigator.FailShown.TryGet(out FailChoices? choices) ? choices : null, Is.InstanceOf<FailChoices.RetryOnly>(), "the fail's choices");
        }

        [Test]
        public void An_option_taken_as_the_card_comes_in_leaves_no_dim_over_the_level()
        {
            (ScreenHost host, Navigator navigator) = LostUntilTheCardShows(gold: 200);

            simulate.Click(Plates(host.Play, StyleNames.RescueBay)[0]);
            Settle(simulate, host);

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether the fail card still shows");
            Assert.That(Playing(navigator).Session.Outcome, Is.EqualTo(new Outcome.InPlay()), "the level's outcome");
            Assert.That(host.Play.Q(className: StyleNames.Dim).resolvedStyle.opacity, Is.EqualTo(0f), "the dim's opacity over the level in play");
        }

        /// <summary>Form A's first plain level from Level 12, lost by the owner with this gold and the first game over.</summary>
        private (ScreenHost Host, Navigator Navigator, MemorySaves Saves) LostFromLevel12(int gold) =>
            LostFromLevel12(gold, new FixedAnalyst(NearMissAndRewind));

        /// <summary>The same with these ads to choose for a reward.</summary>
        private (ScreenHost Host, Navigator Navigator, MemorySaves Saves) LostFromLevel12(int gold, IRewardedAds ads) =>
            LostFromLevel12(gold, new FixedAnalyst(NearMissAndRewind), ads);

        /// <summary>The same with the fail's facts worked out by the analyst.</summary>
        private (ScreenHost Host, Navigator Navigator, MemorySaves Saves) LostFromLevel12(int gold, IFailAnalyst analyst) =>
            LostFromLevel12(gold, analyst, new AdsWatchedAtOnce());

        private (ScreenHost Host, Navigator Navigator, MemorySaves Saves) LostFromLevel12(int gold, IFailAnalyst analyst, IRewardedAds ads)
        {
            (CatalogueEntry entry, int index) = FirstPlainFromLevel12();
            MemorySaves saves = Saves(gold);
            var navigator = new Navigator(
                saves, Catalogue, TestOwner, StoppedClock.Instance, NoAttemptLog.Instance, NoOfferBook.Instance, analyst, Desks.None, Option.Some(ads));
            navigator.Open(index);
            ScreenHost host = Shown(navigator);
            SlideAll(simulate, host, LosingTaps.For(entry));
            Assert.That(Playing(navigator).Session.Outcome, Is.InstanceOf<Outcome.Failed>(), "the premise: the level is lost");
            return (host, navigator, saves);
        }

        /// <summary>
        /// Form A's first plain level from Level 12, lost by the owner with this gold and the first game over: the clocks run
        /// after the last vehicle's slide only until the fail card shows, its motions still to play.
        /// </summary>
        private (ScreenHost Host, Navigator Navigator) LostUntilTheCardShows(int gold)
        {
            (CatalogueEntry entry, int index) = FirstPlainFromLevel12();
            var navigator = new Navigator(Saves(gold), Catalogue, TestOwner, StoppedClock.Instance, NoAttemptLog.Instance, NoOfferBook.Instance, new FixedAnalyst(NearMissAndRewind));
            navigator.Open(index);
            ScreenHost host = Shown(navigator);
            int[] taps = LosingTaps.For(entry);
            SlideAll(simulate, host, taps.Take(taps.Length - 1).ToArray());
            host.Play.Scene.ScriptSlide(new PieceId((byte)taps[taps.Length - 1]));
            for (int frame = 0; frame < 500 && !Shows(host.Play, StyleNames.FailCard); frame++)
            {
                host.Advance(20f);
                simulate.FrameUpdate();
            }

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "the premise: the fail card shows");
            return (host, navigator);
        }

        /// <summary>Form A's first plain level from Level 12, and its index in the catalogue.</summary>
        private static (CatalogueEntry Entry, int Index) FirstPlainFromLevel12()
        {
            ReadOnlyArray<CatalogueEntry> entries = Catalogue(ShippedPack.FormA) is CatalogueResult.Ready ready ? ready.Entries : throw new AssertionException("Form A did not load.");
            int index = Enumerable.Range(12, entries.Count - 12).First(at => !entries[at].Level.Vehicles.Any(vehicle => vehicle.StartsCovered));
            return (entries[index], index);
        }

        private static SlipView AdOver(ScreenHost host) => host.Children().OfType<SlipView>().Single();

        /// <summary>What the test ad over the game says; nothing while none covers it.</summary>
        private static string WordsOfTheAd(ScreenHost host) => string.Join(" ", ShownElements.LabelTexts(AdOver(host)));

        private ScreenHost Shown(Navigator navigator)
        {
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }

        /// <summary>The owner's save of form A at Level 1, with this gold and the first game over, read from its text.</summary>
        private static MemorySaves Saves(int gold)
        {
            string text = "covered-lot-greybox-save 2\nowner A\npack greybox-jam-1-a\nnext 1\ngold "
                + gold.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\nfirst-game completed\nfree-spares 0\n";
            return new MemorySaves(TestSaveText.Read(text).TryGet(out TestSave? save) ? save : throw new AssertionException("The save's text does not read."));
        }

        /// <summary>The gold line of the last save written: "gold 50".</summary>
        private static string GoldKept(MemorySaves saves)
        {
            Assert.That(saves.Written, Is.Not.Empty, "the saves written");
            return TestSaveText.Write(saves.Written[saves.Written.Count - 1]).Split('\n')[4];
        }

        private static CatalogueResult Catalogue(ShippedPack pack) => LevelCatalogue.Load(new ResourcesLevelTexts(), pack);

        private static AppScreen.Playing Playing(Navigator navigator) =>
            navigator.Screen as AppScreen.Playing ?? throw new AssertionException("No level is in play.");

        /// <summary>A single ad, which the player closes before its reward is due.</summary>
        private sealed class OneAdClosedAtOnce : IRewardedAds
        {
            public bool IsLoaded { get; private set; } = true;

            public void LoadOne()
            {
            }

            public void Show(Action<RewardedAdEnd> ended)
            {
                IsLoaded = false;
                ended(RewardedAdEnd.NotEarned);
            }
        }
    }
}
