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
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The ad between a win and its card as the screens play it (P15 item 5; K24, Q32), with a development build's ads, which
    /// only say that one would play. Once the lot is cleared it stands still for a second of the device's time, whatever the
    /// motion speed, and no press and no Back does anything; then the ad covers the game; and once it is closed, the card
    /// comes and the lot plays on. Without an ad the card comes as it always did: when none is loaded, when the rules of
    /// <see cref="AdDesk"/> let none come, and while the rules of the game lie over the level.
    /// </summary>
    [HostileCulture]
    public sealed class AdScreensTests : PaperScreensFixture
    {
        /// <summary>One step of the clocks, in milliseconds.</summary>
        private const float Frame = 50f;

        /// <summary>The longest a test waits for a moment to come, in milliseconds.</summary>
        private const float Longest = 10_000f;

        private const long OneDay = 86_400L;

        [TestCase(Motion.Full, MotionSpeed.SlowestPercent)]
        [TestCase(Motion.Full, MotionSpeed.FastestPercent)]
        [TestCase(Motion.Reduced, MotionSpeed.FastestPercent)]
        public void The_lot_stands_still_for_a_second_at_any_speed_and_then_the_ad_shows(Motion motion, int speed)
        {
            var ads = new TestAds();
            Navigator navigator = PlayerWith(ads, DaysAgo(4));
            navigator.ChangeSettings(navigator.Settings.WithMotion(motion).WithSpeed(MotionSpeed.FromPercent(speed).Or(MotionSpeed.Normal)));
            ScreenHost host = AtTheLastPiece(navigator, ads, out int last);

            host.Play.Scene.ScriptSlide(new PieceId((byte)last));
            PlayUntil(() => host.Play.Scene.StandsStill);
            bool isEarly = ads.IsShowing || Shows(host.Play, StyleNames.WinCard);
            float stood = PlayUntil(() => ads.IsShowing);

            Assert.That(isEarly, Is.False, "whether the ad or the card came with the win");
            Assert.That(stood, Is.EqualTo(1000f).Within(Frame), "how long the lot stood still before the ad");
            Assert.That(Shows(host.Play, StyleNames.WinCard), Is.False, "whether the win's card shows while the ad does");
            Assert.That(string.Join(" ", ShownElements.LabelTexts(AdSlipOf(host))), Is.EqualTo("TEST AD An ad would play here. A test build has no real ads. CLOSE"), "the ad");
        }

        [Test]
        public void Once_the_ad_is_closed_the_win_s_card_comes_and_the_lot_plays_on()
        {
            var ads = new TestAds();
            ScreenHost host = AfterTheWin(ads, DaysAgo(4));
            bool shows = ads.IsShowing;

            ClickReading(simulate, host, AdSlipOf(host), "CLOSE");

            Assert.That(shows, Is.True, "the premise: whether the ad showed");
            Assert.That(ShownElements.LabelTexts(AdSlipOf(host)), Is.Empty, "what still shows of the ad");
            Assert.That(Shows(host.Play, StyleNames.WinCard), Is.True, "whether the win's card shows");
            Assert.That(host.Play.Scene.StandsStill, Is.False, "whether the lot still stands still");
            Assert.That(host.Play.Scene.Finished, Is.True, "whether the lot has played its win to the end");
        }

        [Test]
        public void Back_closes_the_ad_as_its_plate_does()
        {
            var ads = new TestAds();
            ScreenHost host = AfterTheWin(ads, DaysAgo(4));

            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(taken, Is.True, "whether the screens took Back over the ad");
            Assert.That(ads.IsShowing, Is.False, "whether the ad still shows");
            Assert.That(Shows(host.Play, StyleNames.WinCard), Is.True, "whether the win's card shows");
        }

        [Test]
        public void In_the_second_before_the_ad_no_press_and_no_Back_does_anything()
        {
            var ads = new TestAds();
            ScreenHost host = AtTheLastPiece(PlayerWith(ads, DaysAgo(4)), ads, out int last);
            GameSession won = SessionOf(host);
            host.Play.Scene.ScriptSlide(new PieceId((byte)last));
            PlayUntil(() => host.Play.Scene.StandsStill);

            List<PlateButton> plates = ShownElements.OfType<PlateButton>(host.Play);
            foreach (PlateButton plate in plates)
            {
                simulate.Click(plate);
            }

            bool taken = host.Back();
            simulate.FrameUpdate();
            bool isStill = host.Play.Scene.StandsStill && ReferenceEquals(SessionOf(host), won);
            bool isCovered = Shows(host, StyleNames.Rules) || Shows(host.Play, StyleNames.LeaveCard);
            PlayUntil(() => ads.IsShowing);

            Assert.That(plates, Is.Not.Empty, "the premise: the plates in view");
            Assert.That(taken, Is.True, "whether the screens took Back");
            Assert.That(isStill, Is.True, "whether the won level still stands there");
            Assert.That(isCovered, Is.False, "whether the rules or the leave card came");
        }

        [Test]
        public void With_no_ad_loaded_the_card_comes_as_it_always_did()
        {
            ScreenHost host = AtTheLastPiece(PlayerWith(new NoneLoaded(), DaysAgo(4)), new TestAds(), out int last);

            Slide(simulate, host, last);

            Assert.That(Shows(host.Play, StyleNames.WinCard), Is.True, "whether the win's card shows");
            Assert.That(host.Play.Scene.Finished, Is.True, "whether the lot has played its win to the end");
        }

        [Test]
        public void In_the_first_three_days_the_card_comes_as_it_always_did()
        {
            var ads = new TestAds();

            ScreenHost host = AfterTheWin(ads, DaysAgo(2));

            Assert.That(ads.IsShowing, Is.False, "whether an ad shows");
            Assert.That(Shows(host.Play, StyleNames.WinCard), Is.True, "whether the win's card shows");
        }

        [Test]
        public void No_ad_comes_over_the_rules()
        {
            var ads = new TestAds();
            ScreenHost host = AtTheLastPiece(PlayerWith(ads, DaysAgo(4)), ads, out int last);

            host.Play.Scene.ScriptSlide(new PieceId((byte)last));
            host.ScriptShowRules();
            Settle(simulate, host);
            bool showed = ads.IsShowing;
            host.Back();
            Settle(simulate, host);

            Assert.That(showed, Is.False, "whether an ad showed over the rules");
            Assert.That(ads.IsShowing, Is.False, "whether an ad shows once they are closed");
            Assert.That(Shows(host.Play, StyleNames.WinCard), Is.True, "whether the win's card shows");
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void The_test_ad_lies_whole_over_the_level(PaperWindow window)
        {
            var ads = new TestAds();
            ScreenHost host = Show(PlayerWith(ads, DaysAgo(4)), window);
            host.ShowAdsOf(ads);

            ads.Show(opened: () => { }, closed: () => { });
            AssertTheAdLiesWhole(host, window, TestAd.BetweenLevels);
            ads.Close();
            ads.Show(ended: _ => { });
            AssertTheAdLiesWhole(host, window, TestAd.BeforeItsReward);
            ads.RewardIsDue();
            AssertTheAdLiesWhole(host, window, TestAd.RewardDue);

            void AssertTheAdLiesWhole(ScreenHost shown, PaperWindow within, TestAd ad)
            {
                LayTheAdOut(simulate);
                VisualElement slip = AdSlipOf(shown);
                PlateButton plate = ShownElements.OfType<PlateButton>(slip).Single();

                Assert.That(ads.Showing, Is.EqualTo(Option.Some(ad)), "the premise: the ad that covers the game");
                Assert.That(within.HoldsClear(BoundOf(slip, StyleNames.SlipSheet)), Is.True, ad + ": whether its paper lies whole in the window");
                Assert.That(within.HoldsClear(plate.worldBound) && !within.FoldsThrough(plate.worldBound), Is.True, ad + ": whether its plate lies clear in the window");
                Assert.That(SqueezedLabels(slip), Is.Empty, ad + ": its words with less room than they need");
            }
        }

        [Test]
        public void The_network_s_form_comes_over_the_home_page_once_nothing_lies_over_it()
        {
            var consent = new SampleAdConsent();
            Navigator navigator = PlayerOver(DailySamples.Save, Desks.None.With(AdSamples.DeskAsking(consent)));
            ScreenHost host = ShowOnAPhone(navigator);
            host.EachFrame();
            int beforeItIsDue = consent.FormsShown;
            Click(simulate, host, host.Home, StyleNames.HomeSettings);
            consent.FormIsDue = true;
            host.EachFrame();
            int overTheSettings = consent.FormsShown;
            host.Back();
            Settle(simulate, host);

            host.EachFrame();
            host.EachFrame();

            Assert.That(beforeItIsDue, Is.EqualTo(0), "the forms shown before one was due");
            Assert.That(overTheSettings, Is.EqualTo(0), "those shown while the settings were open");
            Assert.That(consent.FormsShown, Is.EqualTo(1), "those shown over the open home page");
        }

        /// <summary>The version the store gives everyone never says that an ad would play: only the owner's build and the trial's have the ads that are none.</summary>
        [Test]
        public void A_release_build_has_no_test_ads()
        {
            Assert.That(GameRoot.TestAdsFor(BuildKind.Release).HasValue, Is.False, "whether a release build has them");
            Assert.That(GameRoot.TestAdsFor(BuildKind.Trial).HasValue, Is.True, "whether a trial build has them");
            Assert.That(GameRoot.TestAdsFor(BuildKind.Development).HasValue, Is.True, "whether a development build has them");
        }

        private static VisualElement AdSlipOf(ScreenHost host) => host.Children().OfType<SlipView>().Single();

        private static GameSession SessionOf(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Playing playing ? playing.Session : throw new AssertionException("No level is on screen.");

        private static UtcInstant DaysAgo(int days) => new(DailySamples.Noon.UnixSeconds - (days * OneDay));

        /// <summary>The owner, past level 20 and in Level 1, on a phone whose game was first started then.</summary>
        private static Navigator PlayerWith(IAdsBetweenLevels ads, UtcInstant firstLaunch)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three);
            Navigator navigator = PlayerOver(save, Desks.None.With(new AdDesk(new BookFrom(firstLaunch), ads, new NoAdConsent(), () => DailySamples.Noon)));
            navigator.Open(1);

            return navigator;
        }

        /// <summary>The level with all its pieces out but this last one, whose way out wins it.</summary>
        private ScreenHost AtTheLastPiece(Navigator navigator, TestAds shown, out int last)
        {
            ScreenHost host = ShowOnAPhone(navigator);
            host.ShowAdsOf(shown);
            int[] path = ParPathOf(SessionOf(host).Entry.Level);
            SlideAll(simulate, host, path.Take(path.Length - 1).ToArray());
            last = path[path.Length - 1];

            return host;
        }

        /// <summary>The level won, once everything has played that plays by itself.</summary>
        private ScreenHost AfterTheWin(TestAds ads, UtcInstant firstLaunch)
        {
            ScreenHost host = AtTheLastPiece(PlayerWith(ads, firstLaunch), ads, out int last);
            Slide(simulate, host, last);

            return host;
        }

        /// <summary>
        /// Lets the screens play on until this is so and returns the milliseconds that took: each frame of the panel steps the
        /// screens' clocks by its own time, as a device's frame does.
        /// </summary>
        private float PlayUntil(Func<bool> isSo)
        {
            float played = 0f;
            while (!isSo() && played < Longest)
            {
                simulate.FrameUpdate(Frame / 1000.0);
                played += Frame;
            }

            Assert.That(isSo(), Is.True, "whether the moment came at all");
            return played;
        }

        /// <summary>The phone's book of a game first started then, with no ad in it.</summary>
        private sealed class BookFrom : IAdBooks
        {
            private Option<AdBook> _kept;

            public BookFrom(UtcInstant firstLaunch)
            {
                var text = JsonWriter.Canonical(new JsonObject(new[]
                {
                    new JsonMember("format", new JsonString(AdBookJson.Format)),
                    new JsonMember("formatVersion", new JsonInteger(AdBookJson.FormatVersion)),
                    new JsonMember("firstLaunch", new JsonInteger(firstLaunch.UnixSeconds)),
                }));
                _kept = AdBookJson.Read(text) is FileLoadResult<AdBook>.Loaded loaded ? Option.Some(loaded.Value) : throw new AssertionException("The book does not read.");
            }

            public Option<AdBook> Read() => _kept;

            public void Write(AdBook book) => _kept = Option.Some(book);
        }

        /// <summary>Ads of which none is loaded.</summary>
        private sealed class NoneLoaded : IAdsBetweenLevels
        {
            public bool IsLoaded => false;

            public void LoadOne()
            {
            }

            public void Show(Action opened, Action closed) => throw new AssertionException("No ad was loaded.");
        }
    }
}
