using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core;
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
using PuzzleCore.Records;
using PuzzleCore.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The leave card on the play screen (P12 item 6), built from the design's parts (Q128), driven as a player drives it in
    /// a 360 x 800 panel with the game's theme. Home over a level the player can still give up, on the top bar or the fail
    /// card, shows the card in the fail card's place, closing an open mark sheet and letting go of a press another finger
    /// holds: its heading, on a tester's next level a line that tells what Give up does, open the level after it or on
    /// the last end the test (Q88), and GIVE UP, BACK and HOME (LEVELS for the owner), which fit the phone's panel. GIVE UP ends the attempt as a concede: a tester goes
    /// home to the next level, which the save keeps, and the owner back to the list, with nothing kept. BACK returns to the
    /// level as it was, under its fail card again on a fail, or under the fail card of a fail whose motion played, or whose
    /// choices came in, under the card, the dim staying laid; HOME leaves the level as it stands. While the card shows,
    /// the dim takes the presses above the bays and the play clock stands still, to run again as the card goes. Over a
    /// level won Home leaves at once; while an ad plays it does nothing, nor do Restart and Rules beside it, and
    /// once the ad has played it shows the card again.
    /// </summary>
    [HostileCulture]
    public sealed class LeaveCardScreenTests : UITestFixture
    {
        /// <summary>The levels engine-sync.txt records for each form, listed after the Example; a sync that changes the count changes this.</summary>
        private const int ListedLevelCount = 91;

        private static readonly Vector2 PhonePanel = new(360, 800);
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));
        private static readonly OfferFacts NearMissAndRewind = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(2));

        /// <summary>
        /// A losing order of Level 1 (the warm-up's first, the same in both forms; five bays): the blue 0, the reds 5 and 6,
        /// the yellow 8, then the yellow 3, which the two before it have freed, fill the five bays with no three of a colour.
        /// </summary>
        private static readonly int[] LevelOneLosingOrder = { 0, 5, 6, 8, 3 };

        /// <summary>The Example's winning order.</summary>
        private static readonly int[] ExampleWinningLine = { 0, 3, 4, 2, 8, 5, 1, 6, 7 };

        private long _steadyMs;

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanelAndAStoppedSteadyClock()
        {
            panelSize = PhonePanel;
            _steadyMs = 0;
        }

        [Test]
        public void Home_over_a_tester_s_level_shows_the_leave_card_with_the_next_level_s_line()
        {
            ScreenHost host = TesterPlaying(5, out Navigator navigator, out _);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            PlateButton card = LeaveCard(host);
            Assert.That(Texts(card, StyleNames.CardTitle), Is.EqualTo(new[] { Copy.LeaveHeading }), "the card's heading");
            Assert.That(Texts(card, StyleNames.CardLine), Is.EqualTo(new[] { Copy.GiveUpLine }), "the card's line");
            Assert.That(Texts(card, StyleNames.ButtonLabel), Is.EqualTo(new[] { "GIVE UP", "BACK", "HOME" }), "the card's plates");
            Assert.That(Dim(host).resolvedStyle.opacity, Is.EqualTo(1f), "the dim's opacity under the card");
            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.Playing>(), "the screen under the card");
        }

        [Test]
        public void The_owner_s_leave_card_reads_LEVELS_and_has_no_line()
        {
            ScreenHost host = OwnerPlaying(3, out _, out _);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            PlateButton card = LeaveCard(host);
            Assert.That(Texts(card, StyleNames.CardTitle), Is.EqualTo(new[] { Copy.LeaveHeading }), "the card's heading");
            Assert.That(Texts(card, StyleNames.CardLine), Is.Empty, "the card's line");
            Assert.That(Texts(card, StyleNames.ButtonLabel), Is.EqualTo(new[] { "GIVE UP", "BACK", "LEVELS" }), "the card's plates");
        }

        [Test]
        public void A_tester_s_leave_card_on_the_last_level_says_giving_up_ends_the_test_and_fits_a_phone_s_panel()
        {
            ScreenHost host = TesterPlaying(ListedLevelCount, out _, out _);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            Assert.That(Texts(LeaveCard(host), StyleNames.CardLine), Is.EqualTo(new[] { Copy.GiveUpLastLine }), "the card's line, with no level after this one");
            AssertTheCardFits(host);
        }

        [Test]
        public void The_tester_s_card_and_its_plates_fit_a_phone_s_panel()
        {
            ScreenHost host = TesterPlaying(5, out _, out _);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            AssertTheCardFits(host);
        }

        [Test]
        public void The_owner_s_card_and_its_plates_fit_a_phone_s_panel()
        {
            ScreenHost host = OwnerPlaying(3, out _, out _);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            AssertTheCardFits(host);
        }

        [Test]
        public void Give_up_takes_a_tester_home_to_the_next_level_which_the_save_keeps()
        {
            ScreenHost host = TesterPlaying(5, out Navigator navigator, out MemorySaves saves);
            GameSession session = Playing(navigator).Session;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            ClickReading(simulate, host, LeaveCard(host), "GIVE UP");

            Assert.That(session.Conceded, Is.True, "whether the level was given up");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows");
            Assert.That(Shows(host, StyleNames.Play), Is.False, "whether the play screen shows");
            Assert.That(HomeNext(navigator), Is.EqualTo(Option.Some(new LevelNumber(6))), "the home screen's next level");
            Assert.That(saves.Written.Select(save => save.Next.Value), Is.EqualTo(new[] { 6 }), "the next level of each save written");
        }

        [Test]
        public void Give_up_takes_the_owner_back_to_the_list_with_nothing_kept()
        {
            ScreenHost host = OwnerPlaying(3, out Navigator navigator, out MemorySaves saves);
            GameSession session = Playing(navigator).Session;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            ClickReading(simulate, host, LeaveCard(host), "GIVE UP");

            Assert.That(session.Conceded, Is.True, "whether the level was given up");
            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows");
            Assert.That(saves.Written, Is.Empty, "the saves written");
        }

        [Test]
        public void Back_returns_to_the_level_as_it_was_and_the_top_bar_takes_presses_again()
        {
            ScreenHost host = OwnerPlaying(3, out Navigator navigator, out _);
            GameSession session = Playing(navigator).Session;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            ClickReading(simulate, host, LeaveCard(host), "BACK");
            bool cardShown = Shows(host.Play, StyleNames.LeaveCard);
            float dim = Dim(host).resolvedStyle.opacity;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 1);

            Assert.That(cardShown, Is.False, "whether the card still shows after BACK");
            Assert.That(dim, Is.EqualTo(0f), "the dim's opacity over the level after BACK");
            Assert.That(session.Conceded, Is.False, "whether the level was given up");
            Assert.That(Playing(navigator).Session, Is.SameAs(session), "the session in play after BACK");
            Assert.That(Shows(host, StyleNames.Rules), Is.True, "whether Rules on the top bar opens the rules after BACK");
        }

        [Test]
        public void Home_on_the_card_leaves_a_tester_s_level_as_it_stands()
        {
            ScreenHost host = TesterPlaying(5, out Navigator navigator, out MemorySaves saves);
            GameSession session = Playing(navigator).Session;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            ClickReading(simulate, host, LeaveCard(host), "HOME");

            Assert.That(session.Conceded, Is.False, "whether the level was given up");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows");
            Assert.That(HomeNext(navigator), Is.EqualTo(Option.Some(new LevelNumber(5))), "the home screen's next level: the same");
            Assert.That(saves.Written, Is.Empty, "the saves written");
        }

        [Test]
        public void While_the_card_shows_the_dim_takes_the_top_bar_s_presses()
        {
            ScreenHost host = OwnerPlaying(3, out Navigator navigator, out _);
            GameSession session = Playing(navigator).Session;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 1);
            Click(simulate, host, TopBar(host), StyleNames.Press4, 2);

            Assert.That(Shows(host, StyleNames.Rules), Is.False, "whether Rules opened the rules under the card");
            Assert.That(Playing(navigator).Session, Is.SameAs(session), "the session in play after Restart under the card");
            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.True, "whether the card still shows");
        }

        [Test]
        public void Home_on_the_fail_card_shows_the_leave_card_and_Back_shows_the_fail_card_again()
        {
            ScreenHost host = TesterPlaying(1, out _, out _);
            SlideAll(simulate, host, LevelOneLosingOrder);
            List<string> atTheFail = Texts(host.Play, StyleNames.CardTitle);

            ClickReading(simulate, host, host.Play, "HOME");
            List<string> onLeaving = Texts(host.Play, StyleNames.CardTitle);
            ClickReading(simulate, host, host.Play, "BACK");

            Assert.That(atTheFail.Count, Is.EqualTo(1), "the premise: one card's heading shows at the fail");
            Assert.That(atTheFail, Does.Not.Contain(Copy.LeaveHeading), "the premise: the heading at the fail is the fail card's");
            Assert.That(onLeaving, Is.EqualTo(new[] { Copy.LeaveHeading }), "the headings shown after the fail card's HOME");
            Assert.That(Texts(host.Play, StyleNames.CardTitle), Is.EqualTo(atTheFail), "the headings shown after BACK");
            Assert.That(Texts(host.Play, StyleNames.ButtonLabel), Is.EqualTo(new[] { "RETRY", "HOME" }), "the plates shown after BACK");
        }

        [Test]
        public void A_fail_whose_motion_plays_under_the_card_shows_its_card_after_Back()
        {
            ScreenHost host = TesterPlaying(1, out Navigator navigator, out _);
            SlideAll(simulate, host, LevelOneLosingOrder.Take(LevelOneLosingOrder.Length - 1).ToArray());
            host.Play.Scene.ScriptSlide(new PieceId((byte)LevelOneLosingOrder[LevelOneLosingOrder.Length - 1]));
            bool lostBeforeHome = Playing(navigator).Session.Outcome is Outcome.Failed;

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);
            List<string> underTheCard = Texts(host.Play, StyleNames.CardTitle);
            float dimAtBack = BackAndTheDimAtOnce(host);

            Assert.That(lostBeforeHome, Is.True, "the premise: the last slide lost the level before Home, its motion still to play");
            Assert.That(underTheCard, Is.EqualTo(new[] { Copy.LeaveHeading }), "the headings shown once the fail's motion played under the card");
            Assert.That(dimAtBack, Is.EqualTo(1f), "the dim's opacity as BACK shows the fail card: the level never shows undimmed");
            Assert.That(Texts(host.Play, StyleNames.ButtonLabel), Is.EqualTo(new[] { "RETRY", "HOME" }), "the plates shown after BACK: the fail card's");
            Assert.That(Dim(host).resolvedStyle.opacity, Is.EqualTo(1f), "the dim's opacity under the fail card");
        }

        [Test]
        public void Choices_that_come_in_under_the_card_show_their_fail_card_after_Back_under_the_dim()
        {
            var analyst = new LaterAnalyst();
            (ScreenHost host, _) = OwnerLostWithNoGold(analyst);
            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            analyst.Finish(NearMissAndRewind);
            Settle(simulate, host);
            List<string> underTheCard = Texts(host.Play, StyleNames.CardTitle);
            float dimAtBack = BackAndTheDimAtOnce(host);

            Assert.That(underTheCard, Is.EqualTo(new[] { Copy.LeaveHeading }), "the headings shown once the choices came in under the card");
            Assert.That(dimAtBack, Is.EqualTo(1f), "the dim's opacity as BACK shows the fail card: the level never shows undimmed");
            Assert.That(Texts(host.Play, StyleNames.CardTitle), Does.Not.Contain(Copy.LeaveHeading), "the headings shown after BACK");
            Assert.That(Plates(host.Play, StyleNames.RescueChoice).Count, Is.EqualTo(3), "the plates on the fail card after BACK: the retry, one more bay and the ad");
        }

        [Test]
        public void Give_up_on_a_fail_s_leave_card_ends_it_as_a_concede_and_opens_the_next_level()
        {
            ScreenHost host = TesterPlaying(1, out Navigator navigator, out MemorySaves saves);
            GameSession session = Playing(navigator).Session;
            SlideAll(simulate, host, LevelOneLosingOrder);
            ClickReading(simulate, host, host.Play, "HOME");

            ClickReading(simulate, host, LeaveCard(host), "GIVE UP");

            Assert.That(session.Outcome, Is.InstanceOf<Outcome.Failed>(), "the premise: the level was lost");
            Assert.That(session.Conceded, Is.True, "whether the lost level was given up");
            Assert.That(HomeNext(navigator), Is.EqualTo(Option.Some(new LevelNumber(2))), "the home screen's next level");
            Assert.That(saves.Written.Last().Next.Value, Is.EqualTo(2), "the next level the last save keeps");
        }

        [Test]
        public void The_card_holds_the_play_clock_while_it_shows()
        {
            ScreenHost host = OwnerPlayingOnAPlayClock(3, out FrontPlayClock clock);

            _steadyMs = 2_000;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);
            ElapsedMs touchedAsItCame = Session(host).LastTouch;
            _steadyMs = 9_000;
            ElapsedMs whileShown = clock.Elapsed;
            ClickReading(simulate, host, LeaveCard(host), "BACK");
            _steadyMs = 10_000;

            Assert.That(touchedAsItCame, Is.EqualTo(new ElapsedMs(2_000)), "the last touch as the card came");
            Assert.That(whileShown, Is.EqualTo(new ElapsedMs(2_000)), "the play time while the card covered the level");
            Assert.That(clock.Elapsed, Is.EqualTo(new ElapsedMs(3_000)), "the play time a second after BACK");
        }

        [Test]
        public void A_level_given_up_on_the_card_counts_none_of_the_card_s_time_as_play()
        {
            ScreenHost host = OwnerPlayingOnAPlayClock(3, out _);
            GameSession session = Session(host);

            _steadyMs = 2_000;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);
            _steadyMs = 9_000;
            ClickReading(simulate, host, LeaveCard(host), "GIVE UP");

            Assert.That(session.Conceded, Is.True, "whether the level was given up");
            Assert.That(session.PlayTime, Is.EqualTo(new ElapsedMs(2_000)), "the play time of the level given up, which the card's seven seconds are not");
        }

        [TestCase("GIVE UP")]
        [TestCase("LEVELS")]
        public void Leaving_by_the_card_lets_the_play_clock_run_again(string plate)
        {
            ScreenHost host = OwnerPlayingOnAPlayClock(3, out FrontPlayClock clock);

            _steadyMs = 2_000;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);
            _steadyMs = 9_000;
            ClickReading(simulate, host, LeaveCard(host), plate);
            _steadyMs = 10_000;

            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "the premise: whether the level list shows after " + plate);
            Assert.That(clock.Elapsed, Is.EqualTo(new ElapsedMs(3_000)), "the play time a second after " + plate);
        }

        [Test]
        public void Over_a_level_won_Home_leaves_at_once()
        {
            var navigator = new Navigator(Catalogue(ShippedPack.FormA));
            navigator.Open(0);
            ScreenHost host = Shown(navigator);
            SlideAll(simulate, host, ExampleWinningLine);
            Outcome won = Playing(navigator).Session.Outcome;

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            Assert.That(won, Is.EqualTo(new Outcome.Won()), "the premise: the Example is won");
            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows after Home over the level won");
            Assert.That(Shows(host, StyleNames.Play), Is.False, "whether the play screen shows after it");
        }

        [Test]
        public void While_the_ad_plays_Home_shows_no_leave_card()
        {
            var ads = new TestAds();
            (ScreenHost host, Navigator navigator) = OwnerLostWithNoGold(ads);
            simulate.Click(Plates(host.Play, StyleNames.RescueAd)[0]);
            bool adPlays = ads.IsShowing;

            simulate.Click(Plates(TopBar(host), StyleNames.Press4)[0]);
            simulate.FrameUpdate();
            bool cardOverTheAd = Shows(host.Play, StyleNames.LeaveCard);
            WatchToTheEnd(ads);
            Settle(simulate, host);

            Assert.That(adPlays, Is.True, "the premise: the ad plays");
            Assert.That(cardOverTheAd, Is.False, "whether the leave card came over the ad");
            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.False, "whether the leave card shows once the ad is over");
            Assert.That(Playing(navigator).Session.SpareUsed, Is.True, "whether the ad granted the spare");
            Assert.That(Playing(navigator).Session.Outcome, Is.EqualTo(new Outcome.InPlay()), "the level's outcome after the ad");
        }

        [Test]
        public void Once_the_ad_has_played_Home_shows_the_leave_card()
        {
            (ScreenHost host, Navigator navigator) = OwnerLostWithNoGold();
            simulate.Click(Plates(host.Play, StyleNames.RescueAd)[0]);
            Settle(simulate, host);
            bool granted = Playing(navigator).Session.SpareUsed;

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            Assert.That(granted, Is.True, "the premise: whether the ad played and granted the spare");
            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.True, "whether Home shows the leave card once the ad has played");
        }

        [Test]
        public void While_the_ad_plays_Restart_and_Rules_do_nothing_as_Home_does()
        {
            var ads = new TestAds();
            (ScreenHost host, Navigator navigator) = OwnerLostWithNoGold(ads);
            GameSession lost = Playing(navigator).Session;
            simulate.Click(Plates(host.Play, StyleNames.RescueAd)[0]);
            bool adPlays = ads.IsShowing;

            simulate.Click(Plates(TopBar(host), StyleNames.Press4)[2]);
            simulate.FrameUpdate();
            simulate.Click(Plates(TopBar(host), StyleNames.Press4)[1]);
            simulate.FrameUpdate();
            GameSession duringTheAd = Playing(navigator).Session;
            bool rulesOverTheAd = Shows(host, StyleNames.Rules);
            WatchToTheEnd(ads);
            Settle(simulate, host);

            Assert.That(adPlays, Is.True, "the premise: the ad plays");
            Assert.That(duringTheAd, Is.SameAs(lost), "the attempt once Restart was pressed during the ad");
            Assert.That(rulesOverTheAd, Is.False, "whether Rules showed the rules over the ad");
            Assert.That(lost.SpareUsed, Is.True, "whether the ad granted the spare");
            Assert.That(lost.Outcome, Is.EqualTo(new Outcome.InPlay()), "the level's outcome after the ad");
        }

        [Test]
        public void Home_closes_an_open_mark_sheet_as_the_card_comes()
        {
            var navigator = new Navigator(Catalogue(ShippedPack.FormA));
            navigator.Open(0);
            ScreenHost host = Shown(navigator);
            Hold(simulate, host, 3);
            bool open = Shows(host.Play, StyleNames.Sheet);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            Assert.That(open, Is.True, "the premise: whether the mark sheet opened");
            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.True, "whether the card shows");
            Assert.That(Shows(host.Play, StyleNames.Sheet), Is.False, "whether the mark sheet still shows under the card");
        }

        [Test]
        public void A_press_a_finger_holds_as_the_card_comes_is_let_go_and_opens_no_mark_sheet()
        {
            var navigator = new Navigator(Catalogue(ShippedPack.FormA));
            navigator.Open(0);
            ScreenHost host = Shown(navigator);
            host.Play.Scene.ScriptDown(new PieceId(3));

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);
            for (int step = 0; step < 12; step++)
            {
                simulate.FrameUpdate(0.05);
            }

            host.Play.Scene.ScriptUp();
            Settle(simulate, host);

            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.True, "whether the card shows");
            Assert.That(Shows(host.Play, StyleNames.Sheet), Is.False, "whether the held piece's long press opened the mark sheet under the card");
        }

        [Test]
        public void A_slide_a_finger_holds_as_the_card_comes_makes_no_move()
        {
            var navigator = new Navigator(Catalogue(ShippedPack.FormA));
            navigator.Open(0);
            ScreenHost host = Shown(navigator);
            GameSession session = Playing(navigator).Session;
            host.Play.Scene.ScriptArm(new PieceId((byte)ExampleWinningLine[0]));

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);
            host.Play.Scene.ScriptUp();
            Settle(simulate, host);

            Assert.That(session.MovesMade.Value, Is.EqualTo(0), "the moves made once the held slide was let go");
            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.True, "whether the card still shows");
        }

        /// <summary>Presses the leave card's BACK and reads the dim's opacity at the next frame; then every motion plays out.</summary>
        private float BackAndTheDimAtOnce(ScreenHost host)
        {
            simulate.Click(PlateReading(LeaveCard(host), "BACK"));
            simulate.FrameUpdate();
            float dim = Dim(host).resolvedStyle.opacity;
            Settle(simulate, host);
            return dim;
        }

        /// <summary>The leave card and each of its plates lie inside the panel, each plate's label inside its plate, and BACK ends before the plate beside it starts.</summary>
        private static void AssertTheCardFits(ScreenHost host)
        {
            PlateButton card = LeaveCard(host);
            List<PlateButton> plates = Plates(card, StyleNames.Press5);
            Assert.That(plates.Count, Is.EqualTo(3), "the card's plates");
            Assert.That(Inside(card.worldBound, host.worldBound), Is.True, "whether the card lies inside the panel: " + card.worldBound + " in " + host.worldBound);
            foreach (PlateButton plate in plates)
            {
                Label label = plate.Q<Label>(className: StyleNames.ButtonLabel) ?? throw new AssertionException("A plate of the card has no label.");
                Assert.That(Inside(plate.worldBound, card.worldBound), Is.True, "whether " + label.text + " lies inside the card: " + plate.worldBound + " in " + card.worldBound);
                Assert.That(Inside(label.worldBound, plate.worldBound), Is.True, "whether " + label.text + "'s label lies inside its plate: " + label.worldBound + " in " + plate.worldBound);
            }

            Assert.That(plates[1].worldBound.xMax, Is.LessThanOrEqualTo(plates[2].worldBound.xMin + 0.5f), "where BACK ends, against where the plate beside it starts");
        }

        /// <summary>Whether the inner rectangle lies inside the outer one, to half a unit.</summary>
        private static bool Inside(Rect inner, Rect outer) =>
            inner.xMin >= outer.xMin - 0.5f && inner.xMax <= outer.xMax + 0.5f && inner.yMin >= outer.yMin - 0.5f && inner.yMax <= outer.yMax + 0.5f;

        /// <summary>A tester's screens on form B with Level <paramref name="next"/> next, played from the home screen.</summary>
        private ScreenHost TesterPlaying(int next, out Navigator navigator, out MemorySaves saves)
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new AssertionException("K7Q2MU does not parse as a tester's code.");
            saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(next)));
            navigator = new Navigator(saves, Catalogue, TestOwner);
            ScreenHost host = Shown(navigator);
            Click(simulate, host, host.Home, StyleNames.PlayButton);
            return host;
        }

        /// <summary>The owner's screens on form A with the entry at this index open: the Example at 0, Level n at n.</summary>
        private ScreenHost OwnerPlaying(int index, out Navigator navigator, out MemorySaves saves)
        {
            saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            navigator = new Navigator(saves, Catalogue, TestOwner);
            navigator.Open(index);
            return Shown(navigator);
        }

        /// <summary>
        /// The owner's screens on form A over a play clock on the test's steady clock, with the stall hooks connected as
        /// GameRoot connects them, the entry at this index open.
        /// </summary>
        private ScreenHost OwnerPlayingOnAPlayClock(int index, out FrontPlayClock clock)
        {
            var playClock = new FrontPlayClock(() => _steadyMs);
            var navigator = new Navigator(new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A))), Catalogue, TestOwner, playClock, NoAttemptLog.Instance);
            navigator.Open(index);
            var host = new ScreenHost(navigator, BuildKind.Development);
            StallHooks.Connect(host, playClock);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            clock = playClock;
            return host;
        }

        /// <summary>Form A's first plain level from Level 12, lost by the owner with no gold and the first game over, the fail's facts given.</summary>
        private (ScreenHost Host, Navigator Navigator) OwnerLostWithNoGold() => OwnerLostWithNoGold(new FixedAnalyst(NearMissAndRewind));

        /// <summary>The same with these ads to choose for a reward. No slip covers the game while one plays, as in the moment before a real one does.</summary>
        private (ScreenHost Host, Navigator Navigator) OwnerLostWithNoGold(IRewardedAds ads) => OwnerLostWithNoGold(new FixedAnalyst(NearMissAndRewind), ads);

        /// <summary>The same with the fail's facts worked out by the analyst.</summary>
        private (ScreenHost Host, Navigator Navigator) OwnerLostWithNoGold(IFailAnalyst analyst) => OwnerLostWithNoGold(analyst, new AdsWatchedAtOnce());

        /// <summary>Form A's first plain level from Level 12, lost by the owner with no gold and the first game over, its fail analysed by this analyst.</summary>
        private (ScreenHost Host, Navigator Navigator) OwnerLostWithNoGold(IFailAnalyst analyst, IRewardedAds ads)
        {
            ReadOnlyArray<CatalogueEntry> entries = Catalogue(ShippedPack.FormA) is CatalogueResult.Ready ready ? ready.Entries : throw new AssertionException("Form A did not load.");
            int index = Enumerable.Range(12, entries.Count - 12).First(at => !entries[at].Level.Vehicles.Any(vehicle => vehicle.StartsCovered));
            string text = "covered-lot-greybox-save 2\nowner A\npack greybox-jam-1-a\nnext 1\ngold 0\nfirst-game completed\nfree-spares 0\n";
            var saves = new MemorySaves(TestSaveText.Read(text).TryGet(out TestSave? save) ? save : throw new AssertionException("The save's text does not read."));
            var navigator = new Navigator(
                saves, Catalogue, TestOwner, StoppedClock.Instance, NoAttemptLog.Instance, NoOfferBook.Instance, analyst, Desks.None, Option.Some(ads));
            navigator.Open(index);
            ScreenHost host = Shown(navigator);
            SlideAll(simulate, host, LosingTaps.For(entries[index]));
            Assert.That(Playing(navigator).Session.Outcome, Is.InstanceOf<Outcome.Failed>(), "the premise: the level is lost");
            return (host, navigator);
        }

        private static void WatchToTheEnd(TestAds ads)
        {
            ads.RewardIsDue();
            ads.Close();
        }

        private ScreenHost Shown(Navigator navigator)
        {
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }

        private static CatalogueResult Catalogue(ShippedPack pack) => LevelCatalogue.Load(new ResourcesLevelTexts(), pack);

        private static AppScreen.Playing Playing(Navigator navigator) =>
            navigator.Screen as AppScreen.Playing ?? throw new AssertionException("No level is in play.");

        private static GameSession Session(ScreenHost host) => Playing(host.Navigator).Session;

        /// <summary>The home screen's next level, or None when no home screen shows.</summary>
        private static Option<LevelNumber> HomeNext(Navigator navigator) =>
            navigator.Screen is AppScreen.Home home ? home.Next : Option.None<LevelNumber>();

        private static VisualElement TopBar(ScreenHost host) => host.Play.Q(className: StyleNames.TopBar) ?? throw new AssertionException("The play screen has no top bar.");

        private static VisualElement Dim(ScreenHost host) => host.Play.Q(className: StyleNames.Dim) ?? throw new AssertionException("The play screen has no dim.");
    }
}
