using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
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
    /// The fail screen's offers on the play screen (P12 item 5), built from the design's parts (Q128), driven as a player
    /// drives them in a 360 x 800 panel with the game's theme: the owner's save holds the gold and the first game, the
    /// fail's facts are given (a near miss, a rewind that can win, two moves of reach), and form A's first plain level from
    /// Level 12 is lost along a losing order. The card shows a plate for the spare and for the ad, the rewind's caption and
    /// a plate for each length, and the player's gold; a plate the gold does not pay for is dimmed and takes no press;
    /// taking an option closes the card and the level goes on, with one more bay or the vehicles a rewind took back, and
    /// no dim over it, even when taken as the card comes in; the ad shows its card counting down before it grants. The
    /// card waits for the fail's facts, and a broken analysis shows it with the free retry alone. The Example's fail shows
    /// no offer.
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

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "whether the fail card shows");
            Assert.That(Plates(host.Play, StyleNames.Offer).Select(plate => Texts(plate, StyleNames.ButtonLabel)[0]), Is.EqualTo(new[] { "+1 BAY", "WATCH AN AD: +1 BAY" }), "the spares' plates");
            Assert.That(Texts(host.Play.Q(className: StyleNames.FailCard), StyleNames.OfferPrice), Is.EqualTo(new[] { "150 GOLD", "REWIND", "UP TO 2 MOVES", "50 GOLD" }), "the prices and the rewind's caption");
            Assert.That(Plates(host.Play, StyleNames.OfferLength).Select(plate => Texts(plate, StyleNames.ButtonLabel)[0]), Is.EqualTo(new[] { "1", "2" }), "the rewind's lengths");
            Assert.That(Texts(host.Play, StyleNames.FailGold), Is.EqualTo(new[] { "YOUR GOLD: 200" }), "the gold line");
            Assert.That(Plates(host.Play, StyleNames.Offer).All(plate => plate.enabledSelf), Is.True, "whether every spare's plate takes a press");
        }

        [Test]
        public void Taking_the_spare_closes_the_card_and_the_level_goes_on_with_one_more_bay()
        {
            (ScreenHost host, Navigator navigator, MemorySaves saves) = LostFromLevel12(gold: 200);
            string freeBefore = Texts(host.Play, StyleNames.FreeLine)[0];

            ClickReading(simulate, host, host.Play, "+1 BAY");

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
        public void The_ad_shows_its_card_counting_down_then_grants_the_spare()
        {
            (ScreenHost host, Navigator navigator, MemorySaves saves) = LostFromLevel12(gold: 0);

            simulate.Click(PlateReading(host.Play, "WATCH AN AD: +1 BAY"));
            host.Advance(1500f);
            simulate.FrameUpdate();
            bool adShown = Shows(host.Play, StyleNames.AdCard);
            bool cardShown = Shows(host.Play, StyleNames.Offers);
            string countdown = Texts(host.Play, StyleNames.AdCountdown)[0];
            Settle(simulate, host);

            Assert.That(adShown, Is.True, "whether the ad's card showed");
            Assert.That(cardShown, Is.False, "whether the offers showed under the ad");
            Assert.That(countdown, Is.EqualTo("4"), "the ad's seconds left after one and a half");
            Assert.That(Shows(host.Play, StyleNames.AdCard), Is.False, "whether the ad's card still shows");
            Assert.That(Playing(navigator).Session.SpareUsed, Is.True, "whether the ad granted the spare");
            Assert.That(saves.Written, Is.Empty, "the saves written: an ad costs no gold");
        }

        [Test]
        public void A_plate_the_gold_does_not_pay_for_is_dimmed_and_takes_no_press()
        {
            (ScreenHost host, Navigator navigator, MemorySaves saves) = LostFromLevel12(gold: 100);
            PlateButton spare = PlateReading(host.Play, "+1 BAY");

            simulate.Click(spare);
            Settle(simulate, host);

            Assert.That(spare.enabledSelf, Is.False, "whether the spare's plate takes a press");
            Assert.That(Texts(spare, StyleNames.OfferPrice), Is.EqualTo(new[] { "NOT ENOUGH GOLD" }), "the spare's price line");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "whether the fail card still shows");
            Assert.That(Playing(navigator).Session.SpareUsed, Is.False, "whether the spare was taken");
            Assert.That(saves.Written, Is.Empty, "the saves written");
        }

        /// <summary>
        /// The rewind's caption keeps its words inside the card at 360 units, where Q156's phone check saw "NOT ENOUGH GOLD"
        /// cut at the card's edge: with the gold short, the price goes on to a second line, which starts where the first does,
        /// its dot hidden; with gold enough, the caption keeps one line and both its dots.
        /// </summary>
        [TestCase(20, new[] { "REWIND", "UP TO 2 MOVES", "NOT ENOUGH GOLD" }, 2)]
        [TestCase(200, new[] { "REWIND", "UP TO 2 MOVES", "50 GOLD" }, 1)]
        public void The_rewind_s_caption_keeps_its_words_inside_the_card(int gold, string[] words, int lines)
        {
            (ScreenHost host, _, _) = LostFromLevel12(gold);
            Settle(simulate, host);

            VisualElement card = host.Play.Q(className: StyleNames.FailCard);
            VisualElement caption = card.Q(className: StyleNames.OfferCaption);
            var labels = caption.Query<Label>().ToList();
            Visibility[] dotsShown = lines == 1 ? new[] { Visibility.Visible, Visibility.Visible } : new[] { Visibility.Visible, Visibility.Hidden };
            Assert.That(labels.Select(label => label.text), Is.EqualTo(words), "the caption's words");
            Assert.That(labels.Select(label => label.worldBound.yMin).Distinct().Count(), Is.EqualTo(lines), "the lines the caption takes");
            Assert.That(labels.GroupBy(label => label.worldBound.yMin).Select(line => line.Min(label => label.worldBound.xMin)), Is.All.EqualTo(labels[0].worldBound.xMin).Within(0.5f), "where each line's words start");
            Assert.That(labels.Max(label => label.worldBound.xMax), Is.LessThanOrEqualTo(caption.worldBound.xMax + 0.5f), "the right edge of the caption's words, inside the caption");
            Assert.That(caption.worldBound.xMax, Is.LessThanOrEqualTo(card.worldBound.xMax - card.resolvedStyle.paddingRight + 0.5f), "the caption's right edge, inside the card");
            Assert.That(SqueezedLabels(caption), Is.Empty, "the words with less room than they need");
            Assert.That(caption.Query<SeparatorFigure>().ToList().Select(dot => dot.resolvedStyle.visibility), Is.EqualTo(dotsShown), "whether each dot shows");
        }

        [Test]
        public void The_Example_s_fail_shows_no_offer_and_no_gold()
        {
            var navigator = new Navigator(Saves(500), Catalogue, TestOwner, StoppedClock.Instance, NoAttemptLog.Instance, NoOfferBook.Instance, new FixedAnalyst(NearMissAndRewind));
            navigator.Open(0);
            ScreenHost host = Shown(navigator);

            SlideAll(simulate, host, 0, 3, 1, 8);

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "whether the fail card shows");
            Assert.That(Shows(host.Play, StyleNames.Offers), Is.False, "whether offers show");
            Assert.That(Shows(host.Play, StyleNames.FailGold), Is.False, "whether the gold shows");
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
            Assert.That(Plates(host.Play, StyleNames.Offer).Count, Is.EqualTo(2), "the spares' plates");
        }

        [Test]
        public void A_broken_analysis_shows_the_card_with_the_free_retry_and_no_offer()
        {
            var analyst = new LaterAnalyst();
            (ScreenHost host, Navigator navigator, _) = LostFromLevel12(gold: 200, analyst);

            analyst.Break();
            Settle(simulate, host);

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "whether the fail card shows");
            Assert.That(Shows(host.Play, StyleNames.Offers), Is.False, "whether offers show");
            Assert.That(Shows(host.Play, StyleNames.FailGold), Is.False, "whether the gold shows");
            Assert.That(navigator.FailShown.TryGet(out FailChoices? choices) ? choices : null, Is.InstanceOf<FailChoices.RetryOnly>(), "the fail's choices");
        }

        [Test]
        public void An_option_taken_as_the_card_comes_in_leaves_no_dim_over_the_level()
        {
            (ScreenHost host, Navigator navigator) = LostUntilTheCardShows(gold: 200);

            simulate.Click(PlateReading(host.Play, "+1 BAY"));
            Settle(simulate, host);

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether the fail card still shows");
            Assert.That(Playing(navigator).Session.Outcome, Is.EqualTo(new Outcome.InPlay()), "the level's outcome");
            Assert.That(host.Play.Q(className: StyleNames.Dim).resolvedStyle.opacity, Is.EqualTo(0f), "the dim's opacity over the level in play");
        }

        /// <summary>Form A's first plain level from Level 12, lost by the owner with this gold and the first game over.</summary>
        private (ScreenHost Host, Navigator Navigator, MemorySaves Saves) LostFromLevel12(int gold) =>
            LostFromLevel12(gold, new FixedAnalyst(NearMissAndRewind));

        /// <summary>Form A's first plain level from Level 12, lost by the owner with this gold and the first game over, its fail's facts worked out by the analyst.</summary>
        private (ScreenHost Host, Navigator Navigator, MemorySaves Saves) LostFromLevel12(int gold, IFailAnalyst analyst)
        {
            (CatalogueEntry entry, int index) = FirstPlainFromLevel12();
            MemorySaves saves = Saves(gold);
            var navigator = new Navigator(saves, Catalogue, TestOwner, StoppedClock.Instance, NoAttemptLog.Instance, NoOfferBook.Instance, analyst);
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
            ReadOnlyArray<CatalogueEntry> entries = Catalogue(TestForm.A) is CatalogueResult.Ready ready ? ready.Entries : throw new AssertionException("Form A did not load.");
            int index = Enumerable.Range(12, entries.Count - 12).First(at => !entries[at].Level.Vehicles.Any(vehicle => vehicle.StartsCovered));
            return (entries[index], index);
        }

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

        private static CatalogueResult Catalogue(TestForm form) => LevelCatalogue.Load(new ResourcesLevelTexts(), form);

        private static AppScreen.Playing Playing(Navigator navigator) =>
            navigator.Screen as AppScreen.Playing ?? throw new AssertionException("No level is in play.");
    }
}
