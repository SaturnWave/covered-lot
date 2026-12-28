using System;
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
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The fail survey on the play screen (P12 item 8, Q98), built from the design's parts (Q128), driven as a player
    /// drives it in a 360 x 800 panel with the game's theme: the owner, whose play data a book logs, loses form A's
    /// first plain level from Level 12, the fail's facts given. RETRY, the spare, a rewind's length and the leave
    /// card's LEVELS bring the survey in the fail card's place, its question over MY MISTAKE, UNFAIR and I DIDN'T KNOW
    /// and a smaller SKIP under them, inside the panel, the dim taking the top bar's presses and staying under it when
    /// the choice comes as the fail card comes in; the answer goes to the book after the choice's own events, and the
    /// choice is made, LEVELS leaving the level with the fail card hidden. SKIP (Q98) makes the choice as an answer
    /// does, RETRY, the spare, the ad's spare, LEVELS or the free spare of Levels 5 to 11, the book and the attempt log
    /// hearing only the choice's own events from the card on, and the fail asked no more. A plate let go in the frame
    /// the first choice hid the card makes no choice, while the survey asks or the ad plays, and nor does an answer
    /// let go in the frame SKIP closed the survey. Give up and the top bar's Restart ask nothing, and neither does a
    /// fail of a player whose play data is not logged.
    /// </summary>
    [HostileCulture]
    public sealed class SurveyScreenTests : UITestFixture
    {
        private static readonly Vector2 PhonePanel = new(360, 800);
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));
        private static readonly OfferFacts NearMissAndRewind = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(2));

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void RETRY_on_a_fail_asks_whose_fault_it_was_and_the_answer_retries()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 0);
            GameSession failed = Playing(navigator).Session;

            ClickReading(simulate, host, host.Play, "RETRY");
            bool waited = Playing(navigator).Session == failed;
            List<string> headings = Texts(host.Play, StyleNames.CardTitle);
            List<string> plates = Texts(host.Play, StyleNames.ButtonLabel);
            ClickReading(simulate, host, host.Play, "UNFAIR");

            Assert.That(waited, Is.True, "whether the level waited for the answer");
            Assert.That(headings, Is.EqualTo(new[] { Copy.WhoseFault }), "the headings shown after RETRY");
            Assert.That(plates, Is.EqualTo(new[] { "MY MISTAKE", "UNFAIR", "I DIDN'T KNOW", "SKIP" }), "the plates shown after RETRY");
            Assert.That(Playing(navigator).Session, Is.Not.SameAs(failed), "the session in play after the answer: the retry's");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether a card still shows over the retry");
            Assert.That(From(told, "answered"), Is.EqualTo(new[] { "answered none", "end slots_full", "fault unfair", "start" }), "what the book and the attempt log heard from the declined offers on");
        }

        [Test]
        public void An_option_chosen_on_a_fail_asks_first_and_the_answer_takes_it()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 200);

            Click(simulate, host, host.Play, StyleNames.RescueBay);
            bool asked = Shows(host.Play, StyleNames.SurveyCard);
            bool sparedBeforeTheAnswer = Playing(navigator).Session.SpareUsed;
            ClickReading(simulate, host, host.Play, "MY MISTAKE");

            Assert.That(asked, Is.True, "whether the survey showed after +1 BAY");
            Assert.That(sparedBeforeTheAnswer, Is.False, "whether the spare was taken before the answer");
            Assert.That(Playing(navigator).Session.SpareUsed, Is.True, "whether the spare was taken after the answer");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether a card still shows over the level in play");
            Assert.That(host.Play.Q(className: StyleNames.Dim).resolvedStyle.opacity, Is.EqualTo(0f), "the dim's opacity over the level in play");
            Assert.That(From(told, "gold"), Is.EqualTo(new[] { "gold Spare", "answered SpareForGold", "fault my_mistake" }), "what the book heard from the gold on");
        }

        [Test]
        public void A_rewind_s_length_chosen_on_a_fail_asks_first_and_the_answer_takes_it()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 200);

            ClickReading(simulate, host, host.Play, "2");
            bool asked = Shows(host.Play, StyleNames.SurveyCard);
            bool lostBeforeTheAnswer = Playing(navigator).Session.Outcome is Outcome.Failed;
            ClickReading(simulate, host, host.Play, "UNFAIR");

            Assert.That(asked, Is.True, "whether the survey showed after the rewind's length");
            Assert.That(lostBeforeTheAnswer, Is.True, "whether the level stayed lost until the answer");
            Assert.That(Playing(navigator).Session.Outcome, Is.InstanceOf<Outcome.InPlay>(), "the level's outcome after the answer");
            Assert.That(From(told, "gold"), Is.EqualTo(new[] { "gold Rewind", "answered RewindForGold", "fault unfair" }), "what the book heard from the gold on");
        }

        [Test]
        public void LEVELS_on_a_fail_s_leave_card_asks_and_the_answer_leaves_the_level()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 0);
            ClickReading(simulate, host, host.Play, "LEVELS");

            ClickReading(simulate, host, LeaveCard(host), "LEVELS");
            bool asked = Shows(host.Play, StyleNames.SurveyCard);
            bool waited = navigator.Screen is AppScreen.Playing;
            simulate.Click(PlateReading(host.Play, "I DIDN'T KNOW"));
            simulate.FrameUpdate();
            bool cardsAsTheLevelIsLeft = Shows(host.Play, StyleNames.FailCard);
            Settle(simulate, host);

            Assert.That(asked, Is.True, "whether the survey showed after the leave card's LEVELS");
            Assert.That(waited, Is.True, "whether the level waited for the answer");
            Assert.That(cardsAsTheLevelIsLeft, Is.False, "whether the fail card or the survey's showed as the level was left");
            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.LevelList>(), "the screen after the answer");
            Assert.That(From(told, "answered"), Is.EqualTo(new[] { "answered none", "end slots_full", "fault didnt_know" }), "what the book and the attempt log heard from the declined offers on");
        }

        [Test]
        public void SKIP_retries_and_tells_only_the_retry_s_events()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 0);
            GameSession failed = Playing(navigator).Session;
            int toldOnTheCard = told.Count;

            ClickReading(simulate, host, host.Play, "RETRY");
            ClickReading(simulate, host, host.Play, "SKIP");

            Assert.That(Playing(navigator).Session, Is.Not.SameAs(failed), "the session in play after SKIP: the retry's");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether a card still shows over the retry");
            Assert.That(told.Skip(toldOnTheCard), Is.EqualTo(new[] { "answered none", "end slots_full", "start" }), "what the book and the attempt log heard from the card on");
        }

        [Test]
        public void SKIP_takes_the_option_chosen_and_tells_only_its_events()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 200);
            int toldOnTheCard = told.Count;

            Click(simulate, host, host.Play, StyleNames.RescueBay);
            ClickReading(simulate, host, host.Play, "SKIP");

            Assert.That(Playing(navigator).Session.SpareUsed, Is.True, "whether the spare was taken after SKIP");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether a card still shows over the level in play");
            Assert.That(host.Play.Q(className: StyleNames.Dim).resolvedStyle.opacity, Is.EqualTo(0f), "the dim's opacity over the level in play");
            Assert.That(told.Skip(toldOnTheCard), Is.EqualTo(new[] { "gold Spare", "answered SpareForGold" }), "what the book and the attempt log heard from the card on");
        }

        [Test]
        public void SKIP_plays_the_ad_chosen_asks_no_more_and_tells_only_the_ad_s_events()
        {
            var ads = new TestAds();
            (ScreenHost host, Navigator navigator, List<string> told) = LostFrom(new LevelNumber(12), gold: 0, logsPlay: true, ads);
            GameSession failed = Playing(navigator).Session;
            int toldOnTheCard = told.Count;
            Click(simulate, host, host.Play, StyleNames.RescueAd);

            ClickReading(simulate, host, host.Play, "SKIP");
            bool adPlays = ads.IsShowing;
            bool askedWhileTheAdPlays = navigator.AsksWhoseFault;
            ads.RewardIsDue();
            ads.Close();
            Settle(simulate, host);

            Assert.That(adPlays, Is.True, "whether the ad played after SKIP");
            Assert.That(askedWhileTheAdPlays, Is.False, "whether the navigator asked again while the ad played, the fail still on screen");
            Assert.That(Playing(navigator).Session, Is.SameAs(failed), "the session in play once the ad has played: the lost one, gone on");
            Assert.That(failed.SpareUsed, Is.True, "whether the ad granted the spare");
            Assert.That(told.Skip(toldOnTheCard), Is.EqualTo(new[] { "ad Spare", "answered AdForSpare" }), "what the book and the attempt log heard from the card on");
        }

        [Test]
        public void SKIP_takes_the_free_spare_chosen_and_tells_nothing()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFrom(Onboarding.FirstFreeSpareLevel, gold: 0);
            int toldOnTheCard = told.Count;

            Click(simulate, host, host.Play, StyleNames.RescueBay);
            bool asked = Shows(host.Play, StyleNames.SurveyCard);
            ClickReading(simulate, host, host.Play, "SKIP");

            Assert.That(asked, Is.True, "whether the survey showed after the free bay");
            Assert.That(Playing(navigator).Session.SpareUsed, Is.True, "whether the free spare was taken after SKIP");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether a card still shows over the level in play");
            Assert.That(told.Skip(toldOnTheCard), Is.Empty, "what the book and the attempt log heard from the card on");
        }

        [Test]
        public void SKIP_after_the_leave_card_s_LEVELS_leaves_the_level_and_tells_only_the_leaving_s_events()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 0);
            int toldOnTheCard = told.Count;
            ClickReading(simulate, host, host.Play, "LEVELS");
            ClickReading(simulate, host, LeaveCard(host), "LEVELS");

            ClickReading(simulate, host, host.Play, "SKIP");

            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.LevelList>(), "the screen after SKIP");
            Assert.That(told.Skip(toldOnTheCard), Is.EqualTo(new[] { "answered none", "end slots_full" }), "what the book and the attempt log heard from the card on");
        }

        [Test]
        public void SKIP_and_an_answer_let_go_in_one_frame_make_one_choice_and_tell_no_answer()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 0);
            ClickReading(simulate, host, host.Play, "RETRY");
            int toldOnTheSurvey = told.Count;
            PlateButton unfair = PlateReading(host.Play, "UNFAIR");

            simulate.Click(PlateReading(host.Play, "SKIP"));
            unfair.ScriptPress(); // a second finger's release: the answer fires though SKIP has closed its card
            Settle(simulate, host);

            Assert.That(told.Skip(toldOnTheSurvey), Is.EqualTo(new[] { "answered none", "end slots_full", "start" }), "what the book and the attempt log heard from the survey on: one retry, and no answer");
        }

        [Test]
        public void Give_up_on_a_fail_s_leave_card_asks_nothing()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 0);
            ClickReading(simulate, host, host.Play, "LEVELS");

            ClickReading(simulate, host, LeaveCard(host), "GIVE UP");

            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.LevelList>(), "the screen after GIVE UP");
            Assert.That(told.Where(line => line.StartsWith("fault", StringComparison.Ordinal)), Is.Empty, "the answers the book heard");
        }

        [Test]
        public void The_top_bar_s_Restart_on_a_fail_asks_nothing()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 0);
            GameSession failed = Playing(navigator).Session;

            Click(simulate, host, TopBar(host), StyleNames.Press4, 2);

            Assert.That(Playing(navigator).Session, Is.Not.SameAs(failed), "the session in play after Restart: a new one, at once");
            Assert.That(Shows(host.Play, StyleNames.SurveyCard), Is.False, "whether the survey shows");
            Assert.That(told.Where(line => line.StartsWith("fault", StringComparison.Ordinal)), Is.Empty, "the answers the book heard");
        }

        [Test]
        public void While_the_survey_asks_the_dim_takes_the_top_bar_s_presses()
        {
            (ScreenHost host, Navigator navigator, _) = LostFromLevel12(gold: 0);
            GameSession failed = Playing(navigator).Session;
            ClickReading(simulate, host, host.Play, "RETRY");

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);
            Click(simulate, host, TopBar(host), StyleNames.Press4, 1);
            Click(simulate, host, TopBar(host), StyleNames.Press4, 2);

            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.False, "whether Home showed the leave card under the survey");
            Assert.That(Shows(host, StyleNames.Rules), Is.False, "whether Rules opened the rules under the survey");
            Assert.That(Playing(navigator).Session, Is.SameAs(failed), "the session in play after Restart under the survey");
            Assert.That(Shows(host.Play, StyleNames.SurveyCard), Is.True, "whether the survey still shows");
        }

        [Test]
        public void RETRY_pressed_as_the_card_comes_in_keeps_the_dim_under_the_survey()
        {
            (ScreenHost host, _) = LostUntilTheCardShows(gold: 0);

            simulate.Click(PlateReading(host.Play, "RETRY"));
            Settle(simulate, host);

            Assert.That(Shows(host.Play, StyleNames.SurveyCard), Is.True, "whether the survey shows");
            Assert.That(host.Play.Q(className: StyleNames.Dim).resolvedStyle.opacity, Is.EqualTo(1f), "the dim's opacity under the survey");
        }

        [Test]
        public void A_plate_let_go_in_the_frame_RETRY_brought_the_survey_in_makes_no_choice()
        {
            (ScreenHost host, Navigator navigator, List<string> told) = LostFromLevel12(gold: 200);
            GameSession failed = Playing(navigator).Session;
            PlateButton spare = Plates(host.Play, StyleNames.RescueBay)[0];

            simulate.Click(PlateReading(host.Play, "RETRY"));
            spare.ScriptPress(); // a second finger's release: the plate fires though the survey has hidden its card
            Settle(simulate, host);
            bool sparedUnderTheSurvey = failed.SpareUsed;
            ClickReading(simulate, host, host.Play, "UNFAIR");

            Assert.That(sparedUnderTheSurvey, Is.False, "whether +1 BAY took the spare under the survey");
            Assert.That(Playing(navigator).Session, Is.Not.SameAs(failed), "the session in play after the answer: RETRY's");
            Assert.That(From(told, "answered"), Is.EqualTo(new[] { "answered none", "end slots_full", "fault unfair", "start" }), "what the book and the attempt log heard from the declined offers on");
        }

        [Test]
        public void RETRY_let_go_in_the_frame_the_ad_began_makes_no_choice()
        {
            var ads = new TestAds();
            (ScreenHost host, Navigator navigator, _) = LostFrom(new LevelNumber(12), gold: 0, logsPlay: false, ads);
            GameSession failed = Playing(navigator).Session;
            PlateButton retry = PlateReading(host.Play, "RETRY");

            simulate.Click(Plates(host.Play, StyleNames.RescueAd)[0]);
            bool adPlays = ads.IsShowing;
            retry.ScriptPress(); // a second finger's release: the plate fires though the ad has hidden its card
            ads.RewardIsDue();
            ads.Close();
            Settle(simulate, host);

            Assert.That(adPlays, Is.True, "the premise: the ad plays");
            Assert.That(Playing(navigator).Session, Is.SameAs(failed), "the session in play once the ad has played: the lost one, gone on");
            Assert.That(failed.SpareUsed, Is.True, "whether the ad granted the spare");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether a card shows over the level in play");
        }

        [Test]
        public void A_fail_of_a_player_whose_play_data_is_not_logged_asks_nothing()
        {
            (ScreenHost host, Navigator navigator, _) = LostFromLevel12(gold: 0, logsPlay: false);
            GameSession failed = Playing(navigator).Session;

            ClickReading(simulate, host, host.Play, "RETRY");

            Assert.That(Shows(host.Play, StyleNames.SurveyCard), Is.False, "whether the survey shows");
            Assert.That(Playing(navigator).Session, Is.Not.SameAs(failed), "the session in play after RETRY: the retry's, at once");
        }

        [Test]
        public void The_survey_card_and_its_plates_fit_a_phone_s_panel()
        {
            (ScreenHost host, _, _) = LostFromLevel12(gold: 0);

            ClickReading(simulate, host, host.Play, "RETRY");

            List<PlateButton> cards = Plates(host.Play, StyleNames.SurveyCard);
            Assert.That(cards.Count, Is.EqualTo(1), "the survey cards shown");
            List<PlateButton> plates = Plates(cards[0], StyleNames.Press5);
            Assert.That(plates.Count, Is.EqualTo(3), "the survey's plates");
            Assert.That(Inside(cards[0].worldBound, host.worldBound), Is.True, "whether the card lies inside the panel: " + cards[0].worldBound + " in " + host.worldBound);
            foreach (PlateButton plate in plates)
            {
                Label label = plate.Q<Label>(className: StyleNames.ButtonLabel) ?? throw new AssertionException("A plate of the survey has no label.");
                Assert.That(Inside(plate.worldBound, cards[0].worldBound), Is.True, "whether " + label.text + " lies inside the card: " + plate.worldBound + " in " + cards[0].worldBound);
                Assert.That(Inside(label.worldBound, plate.worldBound), Is.True, "whether " + label.text + "'s label lies inside its plate: " + label.worldBound + " in " + plate.worldBound);
            }
        }

        [Test]
        public void SKIP_lies_inside_the_card_under_the_answers_and_smaller_than_they_are()
        {
            (ScreenHost host, _, _) = LostFromLevel12(gold: 0);

            ClickReading(simulate, host, host.Play, "RETRY");

            List<PlateButton> cards = Plates(host.Play, StyleNames.SurveyCard);
            Assert.That(cards.Count, Is.EqualTo(1), "the survey cards shown");
            List<PlateButton> answers = Plates(cards[0], StyleNames.Press5);
            Assert.That(answers.Count, Is.EqualTo(3), "the survey's answers");
            PlateButton skip = PlateReading(cards[0], "SKIP");
            Label label = skip.Q<Label>(className: StyleNames.ButtonLabel) ?? throw new AssertionException("SKIP has no label.");
            Rect last = answers[answers.Count - 1].worldBound;
            Assert.That(Inside(skip.worldBound, cards[0].worldBound), Is.True, "whether SKIP lies inside the card: " + skip.worldBound + " in " + cards[0].worldBound);
            Assert.That(Inside(label.worldBound, skip.worldBound), Is.True, "whether SKIP's label lies inside its plate: " + label.worldBound + " in " + skip.worldBound);
            Assert.That(skip.worldBound.yMin, Is.GreaterThan(last.yMax), "whether SKIP lies under the answers: " + skip.worldBound + " under " + last);
            Assert.That(skip.worldBound.height, Is.LessThan(last.height), "whether SKIP is lower than an answer: " + skip.worldBound + " and " + last);
            Assert.That(skip.worldBound.width, Is.LessThan(last.width), "whether SKIP is narrower than an answer: " + skip.worldBound + " and " + last);
        }

        /// <summary>As <see cref="LostFrom"/>, from Level 12, where the fail offer starts.</summary>
        private (ScreenHost Host, Navigator Navigator, List<string> Told) LostFromLevel12(int gold, bool logsPlay = true) =>
            LostFrom(new LevelNumber(12), gold, logsPlay);

        /// <summary>
        /// Form A's first plain level from this one, lost by the owner with this gold and the first game over, the fail's facts
        /// given; the book logs play unless told otherwise, and it and the attempt log write into one list.
        /// </summary>
        private (ScreenHost Host, Navigator Navigator, List<string> Told) LostFrom(LevelNumber level, int gold, bool logsPlay = true) =>
            LostFrom(level, gold, logsPlay, new AdsWatchedAtOnce());

        private (ScreenHost Host, Navigator Navigator, List<string> Told) LostFrom(LevelNumber level, int gold, bool logsPlay, IRewardedAds ads)
        {
            (CatalogueEntry entry, int index) = FirstPlainFrom(level);
            var told = new List<string>();
            var navigator = new Navigator(Saves(gold), Catalogue, TestOwner, StoppedClock.Instance, new TellingLog(told), new TellingBook(told, logsPlay), new FixedAnalyst(NearMissAndRewind), Desks.None, Option.Some(ads));
            navigator.Open(index);
            ScreenHost host = Shown(navigator);
            SlideAll(simulate, host, LosingTaps.For(entry));
            Assert.That(Playing(navigator).Session.Outcome, Is.InstanceOf<Outcome.Failed>(), "the premise: the level is lost");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "the premise: the fail card shows");
            return (host, navigator, told);
        }

        /// <summary>As <see cref="LostFromLevel12"/>, the clocks running after the last vehicle's slide only until the fail card shows, its motions still to play.</summary>
        private (ScreenHost Host, Navigator Navigator) LostUntilTheCardShows(int gold)
        {
            (CatalogueEntry entry, int index) = FirstPlainFrom(new LevelNumber(12));
            var told = new List<string>();
            var navigator = new Navigator(Saves(gold), Catalogue, TestOwner, StoppedClock.Instance, new TellingLog(told), new TellingBook(told, logsPlay: true), new FixedAnalyst(NearMissAndRewind));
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

        /// <summary>Form A's first plain level from this one, and its index in the catalogue, where Level n is at n, the Example first.</summary>
        private static (CatalogueEntry Entry, int Index) FirstPlainFrom(LevelNumber level)
        {
            ReadOnlyArray<CatalogueEntry> entries = Catalogue(ShippedPack.FormA) is CatalogueResult.Ready ready ? ready.Entries : throw new AssertionException("Form A did not load.");
            int index = Enumerable.Range(level.Value, entries.Count - level.Value).First(at => !entries[at].Level.Vehicles.Any(vehicle => vehicle.StartsCovered));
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

        private static CatalogueResult Catalogue(ShippedPack pack) => LevelCatalogue.Load(new ResourcesLevelTexts(), pack);

        private static AppScreen.Playing Playing(Navigator navigator) =>
            navigator.Screen as AppScreen.Playing ?? throw new AssertionException("No level is in play.");

        private static VisualElement TopBar(ScreenHost host) => host.Play.Q(className: StyleNames.TopBar) ?? throw new AssertionException("The play screen has no top bar.");

        /// <summary>The lines told from the first that starts with this word on.</summary>
        private static List<string> From(List<string> told, string word) =>
            told.SkipWhile(line => !line.StartsWith(word, StringComparison.Ordinal)).ToList();

        /// <summary>Whether the inner rectangle lies inside the outer one, to half a unit.</summary>
        private static bool Inside(Rect inner, Rect outer) =>
            inner.xMin >= outer.xMin - 0.5f && inner.xMax <= outer.xMax + 0.5f && inner.yMin >= outer.yMin - 0.5f && inner.yMax <= outer.yMax + 0.5f;

        /// <summary>An attempt log that writes down the attempts' starts and ends, an end by how it ended.</summary>
        private sealed class TellingLog : IAttemptLog
        {
            private readonly List<string> _told;

            public TellingLog(List<string> told) => _told = told;

            public void Started(GameSession session) => _told.Add("start");

            public void Won(WonAttempt won) => _told.Add("end won");

            public void Ended(GameSession session, EndedBy endedBy) => _told.Add("end " + EventWords.Of(endedBy));

            public void FailShown(GameSession session, OfferFacts facts) => _told.Add("fail shown");
        }

        /// <summary>A book that writes down what it hears of the fail screen and the survey, and logs play or not as told.</summary>
        private sealed class TellingBook : IOfferBook
        {
            private readonly List<string> _told;

            public TellingBook(List<string> told, bool logsPlay)
            {
                _told = told;
                LogsPlay = logsPlay;
            }

            public bool LogsPlay { get; }

            public OfferCount FailScreensThisSession { get; private set; } = new OfferCount(0);

            public RewardedAdCapState AdCap(FirstGame firstGame, AdCount thisAttempt) =>
                new(firstGame, thisAttempt, ThisSession: new AdCount(0), ThisUtcDay: new AdCount(0));

            public void ScreenShown(FailChoices.Screen screen, OfferPrices prices, Gold balance)
            {
                FailScreensThisSession = new OfferCount(FailScreensThisSession.Value + 1);
                _told.Add("shown");
            }

            public void ScreenAnswered(FailChoices.Screen screen, OfferPrices prices, Gold balance, OfferCount screensThisSession, OfferAnswer answer) =>
                _told.Add("answered " + (answer.Taken.TryGet(out PaidOption option) ? option.ToString() : "none"));

            public void GoldChanged(GoldSource source, Gold amount, Gold balance) => _told.Add("gold " + source);

            public void Purchased(StoreProduct product) => _told.Add("bought " + product);

            public void AdWatched(AdGrant grant, FirstGame firstGame, AdCount thisAttempt) => _told.Add("ad " + grant);

            public void AdShownAfter(LevelId won, InterstitialCapState caps, UtcInstant at) => _told.Add("ad between levels");

            public void FaultTold(SelfBlameAnswer answer, PerMille surveyRate) => _told.Add("fault " + EventWords.Of(answer));
        }
    }
}
