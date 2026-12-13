using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using SharedClient;
using SharedClient.Analytics;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The play data's two screens (P12 item 8), over a consent the tests keep and read back, in a 360 x 800 panel with
    /// the game's theme. With no answer kept, the consent screen covers the owner's home and a tester's (Q179): its
    /// text, then its two answers, of the same tone; each answer goes to the play data, and the screen under it shows.
    /// Test data opens from the settings (Q170), which the owner's list's and each home's plates open: while the game
    /// sends, its withdrawal asks once to confirm, Cancel goes back, and "Stop and delete" withdraws and tells what
    /// follows; while it does not send, it offers nothing to withdraw; once withdrawn, it tells what followed; Back
    /// closes it onto the settings. Without play data, neither screen nor plate shows, on the list or in the settings.
    /// While the notice's address is a blank, no card of the text takes a press; a card whose line links to an address
    /// opens it.
    /// </summary>
    [HostileCulture]
    public sealed class PlayDataViewTests : UITestFixture
    {
        private static readonly Vector2 PhonePanel = new(360, 800);
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));
        private static readonly TestPlayer Owner = new TestPlayer.Owner(TestForm.A);

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void With_no_answer_kept_the_consent_screen_covers_the_owner_s_home_and_its_first_answer_sends()
        {
            var choice = new KeptChoice();
            ScreenHost host = Show(Owner, choice);
            PlayDataView view = DataViewOf(host);

            bool homeCovered = !Shows(host, StyleNames.Home);
            List<string> texts = Texts(view, StyleNames.RuleText);
            List<string> answers = Texts(view, StyleNames.ChoiceText);
            List<bool> raised = Plates(view, StyleNames.Choice).Select(plate => plate.ClassListContains(StyleNames.ToneRaised)).ToList();
            bool backShown = Plates(view, StyleNames.Press4).Any(plate => !plate.ClassListContains(StyleNames.Choice));
            Click(simulate, host, view, StyleNames.Choice, 0);

            Assert.That(homeCovered, Is.True, "whether the consent screen covered the owner's home screen");
            Assert.That(texts, Is.EqualTo(Copy.ConsentLines), "the consent screen's text");
            Assert.That(answers, Is.EqualTo(new[] { "SEND MY PLAY DATA", "PLAY WITHOUT SENDING" }), "its answers");
            Assert.That(raised, Is.EqualTo(new[] { true, true }), "whether each answer has the raised tone: neither is the main one");
            Assert.That(backShown, Is.False, "whether a Back plate showed: no way past it but an answer");
            Assert.That(choice.Answers, Is.EqualTo(new[] { "send" }), "the answers given");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows after the answer");
            Assert.That(Shows(host, StyleNames.PlayData), Is.False, "whether a play data screen shows after it");
        }

        [Test]
        public void A_tester_who_plays_without_sending_sees_home_and_Test_data_offers_nothing_to_withdraw()
        {
            var choice = new KeptChoice();
            ScreenHost host = Show(new TestPlayer.Tester(Parsed(TesterCode.Parse("K7Q2MU"))), choice);
            PlayDataView view = DataViewOf(host);

            bool homeCovered = !Shows(host, StyleNames.Home);
            Click(simulate, host, view, StyleNames.Choice, 1);
            bool homeAfter = Shows(host, StyleNames.Home);
            OpenTestData(host, host.Home);
            List<string> texts = Texts(view, StyleNames.RuleText);
            int answersOffered = Plates(view, StyleNames.Choice).Count;
            Click(simulate, host, view, StyleNames.Press4);
            bool settingsAfterBack = Shows(host, StyleNames.Settings);
            Click(simulate, host, host.SettingsView, StyleNames.Press4);

            Assert.That(homeCovered, Is.True, "whether the consent screen covered the home screen");
            Assert.That(choice.Answers, Is.EqualTo(new[] { "not-sending" }), "the answers given");
            Assert.That(homeAfter, Is.True, "whether the home screen shows after the answer");
            Assert.That(texts, Is.EqualTo(Copy.NotSendingLines(Parsed(TesterId.Parse("K7Q2MU")))), "Test data's text while the game does not send");
            Assert.That(answersOffered, Is.EqualTo(0), "the plates Test data offers while the game does not send");
            Assert.That(settingsAfterBack, Is.True, "whether the settings show after Test data's Back");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows after the settings' Back");
        }

        [Test]
        public void While_the_game_sends_Test_data_s_withdrawal_asks_once_and_Stop_and_delete_withdraws()
        {
            var choice = new KeptChoice();
            choice.SendMyPlayData();
            ScreenHost host = Show(Owner, choice);
            PlayDataView view = DataViewOf(host);

            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            OpenTestData(host, ListOf(host));
            List<string> sending = Texts(view, StyleNames.RuleText);
            Click(simulate, host, view, StyleNames.Choice, 0);
            List<string> confirming = Texts(view, StyleNames.RuleText);
            List<string> confirmAnswers = Texts(view, StyleNames.ChoiceText);
            Click(simulate, host, view, StyleNames.Choice, 1);
            List<string> cancelled = Texts(view, StyleNames.RuleText);
            Click(simulate, host, view, StyleNames.Choice, 0);
            Click(simulate, host, view, StyleNames.Choice, 0);
            List<string> deleted = Texts(view, StyleNames.RuleText);
            Click(simulate, host, view, StyleNames.Press4);
            bool settingsAfterBack = Shows(host, StyleNames.Settings);
            Click(simulate, host, host.SettingsView, StyleNames.Press4);

            Assert.That(sending, Is.EqualTo(Copy.SendingLines(Parsed(TesterId.Parse("owner")))), "Test data's text while the game sends");
            Assert.That(confirming, Is.EqualTo(Copy.ConfirmLines), "the confirmation's text");
            Assert.That(confirmAnswers, Is.EqualTo(new[] { "STOP AND DELETE", "CANCEL" }), "the confirmation's answers");
            Assert.That(cancelled, Is.EqualTo(sending), "Test data's text after Cancel");
            Assert.That(choice.Answers, Is.EqualTo(new[] { "send", "withdrawn" }), "the answers given");
            Assert.That(deleted, Is.EqualTo(Copy.DeletedLines), "Test data's text after Stop and delete");
            Assert.That(settingsAfterBack, Is.True, "whether the settings show after Test data's Back");
            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows after the settings' Back");
        }

        [Test]
        public void Back_from_the_confirmation_closes_Test_data_which_opens_again_on_its_text()
        {
            var choice = new KeptChoice();
            choice.SendMyPlayData();
            ScreenHost host = Show(Owner, choice);
            PlayDataView view = DataViewOf(host);

            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            OpenTestData(host, ListOf(host));
            Click(simulate, host, view, StyleNames.Choice, 0);
            Click(simulate, host, view, StyleNames.Press4);
            bool settingsAfterBack = Shows(host, StyleNames.Settings);
            ClickReading(simulate, host, host.SettingsView, Copy.Caps(Copy.TestData));

            Assert.That(settingsAfterBack, Is.True, "whether the settings show after Back from the confirmation");
            Assert.That(Texts(view, StyleNames.RuleText), Is.EqualTo(Copy.SendingLines(Parsed(TesterId.Parse("owner")))), "Test data's text when it opens again");
            Assert.That(choice.Answers, Is.EqualTo(new[] { "send" }), "the answers given");
        }

        [Test]
        public void The_code_screen_s_START_takes_a_new_tester_to_the_consent_screen()
        {
            var navigator = new Navigator(new MemorySaves(), form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, BuildKind.Release, Option.Some<IPlayDataChoice>(new KeptChoice()));
            rootVisualElement.Add(host);
            Settle(simulate, host);

            host.FirstLaunch.Code.value = "K7Q2MU";
            Click(simulate, host, host.FirstLaunch, StyleNames.PlayButton);

            Assert.That(Shows(host, StyleNames.PlayData), Is.True, "whether the consent screen shows after START");
            Assert.That(Texts(DataViewOf(host), StyleNames.ChoiceText), Is.EqualTo(new[] { "SEND MY PLAY DATA", "PLAY WITHOUT SENDING" }), "its answers");
            Assert.That(Shows(host, StyleNames.Home), Is.False, "whether the home screen shows under it");
        }

        [Test]
        public void Once_withdrawn_no_consent_screen_shows_and_Test_data_tells_what_followed()
        {
            var choice = new KeptChoice();
            choice.StopAndDelete();
            ScreenHost host = Show(Owner, choice);
            PlayDataView view = DataViewOf(host);

            bool homeShown = Shows(host, StyleNames.Home);
            OpenTestData(host, host.Home);

            Assert.That(homeShown, Is.True, "whether the owner's home screen shows at the start");
            Assert.That(Texts(view, StyleNames.RuleText), Is.EqualTo(Copy.DeletedLines), "Test data's text once withdrawn");
            Assert.That(Plates(view, StyleNames.Choice), Is.Empty, "the plates Test data offers once withdrawn");
        }

        [Test]
        public void Without_play_data_neither_screen_nor_plate_shows()
        {
            var navigator = new Navigator(new MemorySaves(TestSave.Start(Owner)), form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, BuildKind.Release);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            bool listShown = Shows(host, StyleNames.LevelList);
            List<string> listLabels = Texts(ListOf(host), StyleNames.ButtonLabel);
            ClickReading(simulate, host, ListOf(host), Copy.Caps(Copy.SettingsHeading));

            Assert.That(host.DataView.HasValue, Is.False, "whether the host has the play data's screens");
            Assert.That(listShown, Is.True, "whether the level list shows");
            Assert.That(listLabels, Has.No.Member(Copy.Caps(Copy.TestData)), "the list's plates' labels");
            Assert.That(Shows(host, StyleNames.Settings), Is.True, "whether the settings show");
            Assert.That(Texts(host.SettingsView, StyleNames.ButtonLabel), Has.No.Member(Copy.Caps(Copy.TestData)), "the settings' plates' labels");
        }

        [Test]
        public void While_the_notice_s_address_is_a_blank_no_card_of_the_consent_screen_takes_a_press()
        {
            ScreenHost host = Show(Owner, new KeptChoice());
            List<PlateButton> cards = Plates(DataViewOf(host), StyleNames.RuleCard);

            Assert.That(Copy.NoticeLink.HasValue, Is.False, "whether the notice's address is filled: only a release build fills it");
            Assert.That(cards.Count, Is.EqualTo(Copy.ConsentLines.Count), "the consent screen's cards");
            Assert.That(cards.Where(TakesAPress), Is.Empty, "the cards that take a press");
        }

        [Test]
        public void A_card_whose_line_links_to_an_address_opens_it_when_pressed_and_answers_nothing()
        {
            const string Address = "https://example.org/notice";
            string notice = Copy.ConsentLines.Single(line => line.StartsWith("Read the full notice", StringComparison.Ordinal));
            var choice = new KeptChoice();
            var opened = new List<string>();
            var navigator = new Navigator(new MemorySaves(TestSave.Start(Owner)), form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var view = new PlayDataView(navigator, new Ink(), choice, () => { }, () => { }, line => line == notice ? Option.Some(Address) : Option.None<string>(), opened.Add);
            rootVisualElement.Add(view);
            view.ShowConsent();
            LayOut();

            List<PlateButton> cards = Plates(view, StyleNames.RuleCard);
            int linkedAt = Copy.ConsentLines.ToList().IndexOf(notice);
            List<bool> pressable = cards.Select(TakesAPress).ToList();
            bool linkedShown = PressInView(view, cards[linkedAt]);
            List<string> openedByTheLink = opened.ToList();
            bool aboveShown = PressInView(view, cards[linkedAt - 1]);

            Assert.That((linkedShown, aboveShown), Is.EqualTo((true, true)), "whether each pressed card's centre showed in the text's view");
            Assert.That(pressable, Is.EqualTo(Copy.ConsentLines.Select(line => line == notice)), "which cards take a press: the linked line's alone");
            Assert.That(openedByTheLink, Is.EqualTo(new[] { Address }), "the addresses a press on the linked card opened");
            Assert.That(opened, Is.EqualTo(new[] { Address }), "the addresses opened after a press on the card above it");
            Assert.That(choice.Answers, Is.Empty, "the answers given: a press on the text answers nothing");
            Assert.That(Texts(view, StyleNames.RuleText), Is.EqualTo(Copy.ConsentLines), "the consent screen's text, the linked line's included");
        }

        /// <summary>Whether a card of the text takes a press: one that does is pickable and drawn as pressable.</summary>
        private static bool TakesAPress(PlateButton card) =>
            card.pickingMode == PickingMode.Position || card.ClassListContains(StyleNames.Pressable);

        /// <summary>
        /// Scrolls the text to the card and presses it at its centre, as a finger would; whether that centre showed in the
        /// text's view, where a press reaches the card.
        /// </summary>
        private bool PressInView(PlayDataView view, PlateButton card)
        {
            ScrollView text = view.Q<ScrollView>();
            text.ScrollTo(card);
            LayOut();
            bool shown = text.contentViewport.worldBound.Contains(card.worldBound.center);
            simulate.Click(card);
            return shown;
        }

        /// <summary>
        /// Lets the panel lay a screen out: a paragraph breaks its lines on the update after its first layout, which lays
        /// the text out anew, so a scroll knows how far it reaches a few updates after the screen shows.
        /// </summary>
        private void LayOut()
        {
            for (int update = 0; update < 10; update++)
            {
                simulate.FrameUpdate();
            }
        }

        /// <summary>
        /// Opens Test data as a player does since Q170: SETTINGS on the screen, the home's icon since Q174's design A or the
        /// level list's plate, then TEST DATA under the settings.
        /// </summary>
        private void OpenTestData(ScreenHost host, VisualElement screen)
        {
            if (screen == host.Home)
            {
                Click(simulate, host, host.Home, StyleNames.HomeSettings);
            }
            else
            {
                ClickReading(simulate, host, screen, Copy.Caps(Copy.SettingsHeading));
            }

            ClickReading(simulate, host, host.SettingsView, Copy.Caps(Copy.TestData));
        }

        private static PlayDataView DataViewOf(ScreenHost host) =>
            host.DataView.TryGet(out PlayDataView? view) ? view : throw new AssertionException("The host has no play data's screens.");

        private static VisualElement ListOf(ScreenHost host) =>
            host.Q(className: StyleNames.LevelList) ?? throw new AssertionException("The host has no level list.");

        private static T Parsed<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new AssertionException("Did not parse.");

        private ScreenHost Show(TestPlayer player, IPlayDataChoice choice)
        {
            var navigator = new Navigator(new MemorySaves(TestSave.Start(player)), form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, BuildKind.Release, Option.Some(choice));
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }

        /// <summary>A consent kept in memory, which keeps each answer as the play data would and writes down its kind.</summary>
        private sealed class KeptChoice : IPlayDataChoice
        {
            private static readonly UtcInstant At = new(1_796_000_000);

            public Option<PlayDataConsent> Consent { get; private set; }

            public List<string> Answers { get; } = new List<string>();

            public void SendMyPlayData() => Keep("send", new PlayDataConsent.Sending(PlayDataConsent.CurrentNotice, At));

            public void PlayWithoutSending() => Keep("not-sending", new PlayDataConsent.NotSending(PlayDataConsent.CurrentNotice, At));

            public void StopAndDelete() => Keep("withdrawn", new PlayDataConsent.Withdrawn(At));

            private void Keep(string kind, PlayDataConsent answer)
            {
                Answers.Add(kind);
                Consent = Option.Some(answer);
            }
        }
    }
}
