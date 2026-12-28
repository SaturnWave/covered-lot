using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Development;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The settings' foot (Q234), for a player with an account online (<see cref="AccountSamples"/>) in a build whose privacy
    /// policy has an address: what its plates open, among them the ad network's form where it has one for the player (K24), and
    /// the way back from there; the last line with the version and the player's
    /// code; and the deletion of the player's online data (Q115), whose slip asks, waits for the servers with every plate held,
    /// and says that all is gone or that no answer came. A player with nothing online has neither the deletion nor a code. The
    /// foot, the slips and the credits lie whole in every window, with nothing to press on a fold, and an inner screen's fold
    /// runs along the credits' tear lines. What the display takes at a side, as a camera hole does on a tablet held sideways,
    /// narrows the settings and the rules only where it reaches their column.
    /// </summary>
    [HostileCulture]
    public sealed class SettingsFootTests : PaperScreensFixture
    {
        private const string Policy = "https://example.com/privacy";

        /// <summary>How far two things may lie from where they belong: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        /// <summary>Longer than the slip waits before it says that the servers are being asked, in seconds; and shorter than that.</summary>
        private const double LongWait = 1.2;
        private const double ShortWait = 0.1;

        /// <summary>What a click takes between its events here, in seconds; the simulator's own 0.2 would use up most of that wait.</summary>
        private const double Moment = 0.01;

        private static readonly PaperWindow[] Windows = PaperWindow.Every.Append(PaperWindow.PhoneBetweenBars).ToArray();

        private readonly List<string> _opened = new();
        private SampleAccountServer _servers = new();
        private SampleAdConsent _adConsent = new();

        [SetUp]
        public void StartWithNothingAsked()
        {
            _opened.Clear();
            _servers = new SampleAccountServer();
            _adConsent = new SampleAdConsent();
        }

        [Test]
        public void The_foot_has_the_ways_out_and_a_last_line_with_the_version_and_the_player_s_code()
        {
            ScreenHost host = OpenTheSettings(PlayerOnline(), PaperWindow.Phone);

            Assert.That(ShownElements.LabelTexts(FootOf(host)), Is.EqualTo(new[]
            {
                "PRIVACY", "PRIVACY POLICY", "YOUR ONLINE DATA", "DELETE IT", "ABOUT", "HELP", "CREDITS",
                "VERSION " + Application.version, "PLAYER CODE", AccountSamples.ShownCode,
            }));
        }

        [Test]
        public void A_player_with_nothing_online_is_offered_no_deletion_and_has_no_code()
        {
            ScreenHost host = OpenTheSettings(PlayerOver(DailySamples.Save, Desks.None), PaperWindow.Phone);

            Assert.That(ShownElements.LabelTexts(FootOf(host)), Is.EqualTo(new[]
            {
                "PRIVACY", "PRIVACY POLICY", "ABOUT", "HELP", "CREDITS", "VERSION " + Application.version,
            }));
        }

        [Test]
        public void PRIVACY_OPTIONS_opens_the_ad_network_s_form_and_is_there_only_while_there_is_one()
        {
            ScreenHost host = OpenTheSettings(PlayerOnline(), PaperWindow.Phone);
            List<string> withoutAny = PlatesAboutPrivacy(host);
            host.Back();
            Settle(simulate, host);
            _adConsent.HasOptions = true;
            Click(simulate, host, host.Home, StyleNames.HomeSettings);

            PressInTheFoot(host, "PRIVACY OPTIONS");

            Assert.That(withoutAny, Is.EqualTo(new[] { "PRIVACY POLICY" }), "the plates while the network has none");
            Assert.That(PlatesAboutPrivacy(host), Is.EqualTo(new[] { "PRIVACY OPTIONS", "PRIVACY POLICY" }), "the plates once it has");
            Assert.That(_adConsent.OptionsShown, Is.EqualTo(1), "how often its form was opened");
            Assert.That(_opened, Is.Empty, "the addresses opened");
        }

        [Test]
        public void PRIVACY_POLICY_opens_the_policy_s_address()
        {
            ScreenHost host = OpenTheSettings(PlayerOnline(), PaperWindow.Phone);

            PressInTheFoot(host, "PRIVACY POLICY");

            Assert.That(_opened, Is.EqualTo(new[] { Policy }));
        }

        [Test]
        public void HELP_opens_the_rules_and_both_ways_back_lead_to_the_settings()
        {
            ScreenHost host = OpenTheSettings(PlayerOnline(), PaperWindow.Phone);

            CheckThatItOpens(host, "HELP", StyleNames.Rules);
        }

        [Test]
        public void CREDITS_opens_the_credits_and_both_ways_back_lead_to_the_settings()
        {
            ScreenHost host = OpenTheSettings(PlayerOnline(), PaperWindow.Phone);

            CheckThatItOpens(host, "CREDITS", StyleNames.Credits);
        }

        [Test]
        public void A_camera_hole_at_the_side_narrows_the_settings_and_the_rules_only_where_it_reaches_their_column()
        {
            const int hole = 52;
            foreach ((PaperWindow window, float reachesIn) in new[] { (PaperWindow.TabletSide, 0f), (PaperWindow.InnerSide, 0f), (PaperWindow.Phone, hole) })
            {
                ScreenHost host = OpenTheSettings(PlayerOnline(), window);
                host.Pad(WithAHoleAtTheLeft(window, hole));
                Settle(simulate, host);
                Rect settings = TheOne(TheOne(host, StyleNames.Settings), StyleNames.Column).contentRect;
                PressInTheFoot(host, "HELP");
                Rect rules = TheOne(TheOne(host, StyleNames.Rules), StyleNames.Column).contentRect;

                foreach ((string page, Rect content) in new[] { ("the settings", settings), ("the rules", rules) })
                {
                    Assert.That(content.xMin, Is.EqualTo(reachesIn).Within(Rounding), "how far the hole reaches into the column of " + page + " in " + window);
                    Assert.That(content.width, Is.EqualTo(ScreenColumns.Width - reachesIn).Within(Rounding), "how wide " + page + " are in " + window);
                }

                host.RemoveFromHierarchy();
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        [LongerInSwedish]
        public void The_foot_lies_whole_in_every_window_once_scrolled_to(bool hasAdOptions)
        {
            _adConsent.HasOptions = hasAdOptions;
            var faults = new List<string>();
            foreach (PaperWindow window in Windows)
            {
                ScreenHost host = OpenTheSettings(PlayerOnline(), window);
                ScrollToTheFoot(host);

                VisualElement foot = FootOf(host);
                Rect view = ScrollOf(host).contentViewport.worldBound;
                List<Rect> lastLine = foot.Query<Label>(className: StyleNames.SettingsLastWords).ToList().Select(label => label.worldBound).ToList();
                faults.AddRange(FaultsOf(foot, window).Select(fault => "at " + window + " " + fault));
                if (foot.worldBound.yMin < view.yMin - Rounding || foot.worldBound.yMax > view.yMax + Rounding)
                {
                    faults.Add("at " + window + " the foot " + foot.worldBound + " lies past the view " + view);
                }

                if (lastLine[0].xMax >= lastLine[1].xMin)
                {
                    faults.Add("at " + window + " the version runs into the player's code");
                }

                if (window.Shape.FoldsDownTheMiddle)
                {
                    faults.AddRange(ShownElements.OfType<PlateButton>(foot).Where(plate => window.FoldsThrough(plate.worldBound))
                        .Select(plate => "at " + window + " a plate lies on the fold: " + plate.worldBound));
                }

                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [Test]
        [LongerInSwedish]
        public void Each_slip_lies_whole_in_every_window_and_so_does_a_plate_that_waits()
        {
            var faults = new List<string>();
            foreach (PaperWindow window in Windows)
            {
                ScreenHost host = AskAboutTheDeletion(window);
                faults.AddRange(FaultsOfTheSlip(host, window, "asking"));
                PressOnTheSlip(host, "DELETE IT");
                simulate.FrameUpdate(LongWait);
                Settle(simulate, host);
                faults.AddRange(FaultsOfTheSlip(host, window, "deleting"));
                Answer(host, isGone: false);
                faults.AddRange(FaultsOfTheSlip(host, window, "with no answer"));
                PressOnTheSlip(host, "TRY AGAIN");
                simulate.FrameUpdate(LongWait);
                Settle(simulate, host);
                faults.AddRange(FaultsOfTheSlip(host, window, "trying again"));
                Answer(host, isGone: true);
                faults.AddRange(FaultsOfTheSlip(host, window, "done"));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [Test]
        public void The_slip_asks_first_and_names_what_goes_and_what_stays()
        {
            ScreenHost host = AskAboutTheDeletion(PaperWindow.Phone);

            List<string> print = ShownElements.LabelTexts(CardOver(host));
            List<string> said = Texts(CardOver(host), StyleNames.DataSay);
            int asked = _servers.TimesAsked;
            PressOnTheSlip(host, "KEEP IT");

            Assert.That(print, Is.SupersetOf(new[] { "YOUR ONLINE DATA", "Delete it", "for good?", "TOP 20", "33", "KEEP IT", "DELETE IT" }), "the slip's words");
            Assert.That(said, Is.EqualTo(new[] { "Your league, duels and daily results go.", "Your levels and gold stay on this phone." }), "what goes and what stays");
            Assert.That(asked, Is.EqualTo(0), "how often the servers were asked before a plate was pressed");
            Assert.That(_servers.TimesAsked, Is.EqualTo(0), "how often they were asked after KEEP IT");
            Assert.That(ShowsASlip(host), Is.False, "whether the slip shows after KEEP IT");
            Assert.That(Texts(FootOf(host), StyleNames.SettingsCode), Is.EqualTo(new[] { AccountSamples.ShownCode }), "the player's code after KEEP IT");
        }

        [Test]
        public void Until_the_servers_answer_nothing_takes_a_press_and_the_plate_says_that_they_are_asked()
        {
            ScreenHost host = AskAboutTheDeletion(PaperWindow.Phone);
            PlateButton keep = PlateReading(CardOver(host), "KEEP IT");
            PressOnTheSlip(host, "DELETE IT");

            ClickInAMoment(keep);
            bool taken = host.Back();
            simulate.FrameUpdate(ShortWait);
            bool stillAsks = PlatesOf(host).SequenceEqual(new[] { "KEEP IT", "DELETE IT" });
            simulate.FrameUpdate(LongWait);
            Settle(simulate, host);
            List<string> waiting = PlatesOf(host);
            simulate.Click(PlateReading(CardOver(host), "ONE MOMENT"));

            Assert.That(taken, Is.True, "whether the screens took Android's Back");
            Assert.That(stillAsks, Is.True, "whether the slip stays as it is after KEEP IT and Back");
            Assert.That(waiting, Is.EqualTo(new[] { "KEEP IT", "ONE MOMENT" }), "the plates once the answer takes a while");
            Assert.That(_servers.TimesAsked, Is.EqualTo(1), "how often the servers were asked");
        }

        [Test]
        public void Once_all_is_deleted_the_slip_says_so_and_the_foot_has_no_code_and_no_deletion_any_more()
        {
            ScreenHost host = AskAboutTheDeletion(PaperWindow.Phone);
            PressOnTheSlip(host, "DELETE IT");

            Answer(host, isGone: true);
            List<string> print = ShownElements.LabelTexts(CardOver(host));
            List<string> plates = PlatesOf(host);
            PressOnTheSlip(host, "OK");

            Assert.That(print, Has.Member("It is deleted."), "the slip's words");
            Assert.That(plates, Is.EqualTo(new[] { "OK" }), "the slip's plates");
            Assert.That(ShowsASlip(host), Is.False, "whether a slip shows after OK");
            Assert.That(ShownElements.LabelTexts(FootOf(host)), Has.None.EqualTo("DELETE IT").And.None.EqualTo(AccountSamples.ShownCode), "the foot's words");
            Assert.That(Shows(host, StyleNames.Settings), Is.True, "whether the settings still show");
        }

        [Test]
        public void Without_an_answer_the_slip_says_so_and_TRY_AGAIN_asks_the_servers_again()
        {
            ScreenHost host = AskAboutTheDeletion(PaperWindow.Phone);
            PressOnTheSlip(host, "DELETE IT");

            Answer(host, isGone: false);
            List<string> print = ShownElements.LabelTexts(CardOver(host));
            List<string> plates = PlatesOf(host);
            PressOnTheSlip(host, "TRY AGAIN");
            int asked = _servers.TimesAsked;
            Answer(host, isGone: false);
            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(print, Is.SupersetOf(new[] { "Not deleted yet.", "The server did not answer.", "Try again when you are online." }), "the slip's words");
            Assert.That(plates, Is.EqualTo(new[] { "TRY AGAIN", "BACK" }), "the slip's plates");
            Assert.That(asked, Is.EqualTo(2), "how often the servers were asked");
            Assert.That(taken, Is.True, "whether the screens took Android's Back over the slip");
            Assert.That(ShowsASlip(host), Is.False, "whether a slip shows after Back");
            Assert.That(Shows(host, StyleNames.Settings), Is.True, "whether the settings still show");
            Assert.That(Texts(FootOf(host), StyleNames.SettingsCode), Is.EqualTo(new[] { AccountSamples.ShownCode }), "the player's code");
        }

        [Test]
        [LongerInSwedish]
        public void The_credits_lie_whole_in_every_window_with_the_lot_clear_of_the_words()
        {
            var faults = new List<string>();
            foreach (PaperWindow window in Windows)
            {
                ScreenHost host = OpenTheCredits(window);
                VisualElement lot = TheOne(host.Credits, StyleNames.CreditsLot);
                faults.AddRange(FaultsOf(host.Credits, window).Select(fault => "at " + window + " " + fault));
                if (!window.HoldsClear(lot.worldBound))
                {
                    faults.Add("at " + window + " the lot runs off the window: " + lot.worldBound);
                }

                faults.AddRange(ShownElements.OfType<Label>(host.Credits)
                    .Where(label => !lot.Contains(label) && label.text.Length > 0 && label.worldBound.Overlaps(lot.worldBound))
                    .Select(label => "at " + window + " the lot " + lot.worldBound + " covers " + label.text + " at " + label.worldBound));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [Test]
        public void An_inner_screen_s_fold_runs_along_a_tear_line_of_the_credits()
        {
            ScreenHost sideways = OpenTheCredits(PaperWindow.InnerSide);
            Rect thanks = BoundOf(sideways.Credits, StyleNames.CreditsThanks);
            sideways.RemoveFromHierarchy();
            Assert.That(thanks.yMin, Is.EqualTo(PaperWindow.InnerSide.Size.y / 2f).Within(Rounding), "the top of the thanks held sideways");

            foreach (PaperWindow window in PaperWindow.Every.Where(each => each.Shape.FoldsDownTheMiddle))
            {
                ScreenHost upright = OpenTheCredits(window);
                Rect words = BoundOf(upright.Credits, StyleNames.CreditsWords);
                upright.RemoveFromHierarchy();
                Assert.That(words.xMax, Is.EqualTo(window.Size.x / 2f).Within(Rounding), "the right end of the words at " + window);
            }
        }

        [Test]
        public void The_credits_name_who_made_the_game_and_whose_type_and_icons_it_has()
        {
            ScreenHost host = OpenTheCredits(PaperWindow.Phone);

            Assert.That(ShownElements.LabelTexts(host.Credits), Is.EqualTo(new[]
            {
                "COVERED", "A GAME BY", "SATURNWAVE", "TYPE", "Archivo, by the", "Archivo Project Authors", "SIL Open Font License 1.1",
                "ICONS", "Lucide", "ISC License", "MADE WITH UNITY", "1", "CREDITS",
            }));
        }

        /// <summary>What a display takes of the window when a camera hole lies at its left edge.</summary>
        private static SafeInsets WithAHoleAtTheLeft(PaperWindow window, int hole)
        {
            var width = (int)window.Size.x;
            var height = (int)window.Size.y;
            return SafeInsets.ToPanel(
                new PixelSize(new HorizontalPixels(width), new VerticalPixels(height)),
                new PixelRect(new HorizontalPixels(hole), new VerticalPixels(0), new PixelSize(new HorizontalPixels(width - hole), new VerticalPixels(height))),
                new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(height)));
        }

        private Navigator PlayerOnline() =>
            PlayerOver(DailySamples.Save, Desks.None.With(AccountSamples.DeskOver(_servers)).With(AdSamples.DeskAsking(_adConsent)));

        private ScreenHost OpenTheSettings(Navigator navigator, PaperWindow window)
        {
            ScreenHost host = Show(new ScreenHost(navigator, BuildKind.Release, TesterIdentity.Hidden, Option.Some(Policy), _opened.Add), window);
            Click(simulate, host, host.Home, StyleNames.HomeSettings);

            return host;
        }

        private ScreenHost OpenTheCredits(PaperWindow window)
        {
            ScreenHost host = OpenTheSettings(PlayerOnline(), window);
            PressInTheFoot(host, "CREDITS");

            return host;
        }

        private ScreenHost AskAboutTheDeletion(PaperWindow window)
        {
            ScreenHost host = OpenTheSettings(PlayerOnline(), window);
            PressInTheFoot(host, "DELETE IT");

            return host;
        }

        private void PressInTheFoot(ScreenHost host, string words)
        {
            ScrollToTheFoot(host);
            ClickReading(simulate, host, FootOf(host), LongerInSwedishAttribute.Spoken(words));
        }

        private void ScrollToTheFoot(ScreenHost host) => ScrollTo(host, ScrollOf(host), ScrollOf(host).verticalScroller.highValue);

        /// <summary>Presses a plate of the slip, and lets less time go by than a wait for the servers needs to be named.</summary>
        private void PressOnTheSlip(ScreenHost host, string words)
        {
            ClickInAMoment(PlateReading(CardOver(host), LongerInSwedishAttribute.Spoken(words)));
            simulate.FrameUpdate(ShortWait);
        }

        private void ClickInAMoment(VisualElement plate)
        {
            simulate.timePerSimulatedFrame = Moment;
            simulate.Click(plate);
            simulate.ResetTimePerSimulatedFrameToDefault();
        }

        private void Answer(ScreenHost host, bool isGone)
        {
            _servers.Answer(isGone);
            Settle(simulate, host);
        }

        private void CheckThatItOpens(ScreenHost host, string words, string className)
        {
            PressInTheFoot(host, words);
            VisualElement page = TheOne(host, className);
            bool covers = !Shows(host, StyleNames.Settings);
            Click(simulate, host, page, StyleNames.Press4);
            bool backByThePlate = Shows(host, StyleNames.Settings) && !Shows(host, className);
            PressInTheFoot(host, words);
            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(covers, Is.True, "whether the page covered the settings");
            Assert.That(backByThePlate, Is.True, "whether the page's plate led to the settings again");
            Assert.That(taken, Is.True, "whether the screens took Android's Back");
            Assert.That(Shows(host, StyleNames.Settings), Is.True, "whether Back led to the settings again");
            Assert.That(Shows(host, className), Is.False, "whether the page shows after Back");
        }

        /// <summary>The slip's faults, and the words of its ticket that its plates lie on.</summary>
        private IEnumerable<string> FaultsOfTheSlip(ScreenHost host, PaperWindow window, string state)
        {
            VisualElement card = CardOver(host);
            List<PlateButton> plates = TheOne(card, StyleNames.DataPlates).Query<PlateButton>().ToList();
            IEnumerable<string> covered = ShownElements.OfType<Label>(TheOne(card, StyleNames.DataTicket))
                .Where(label => label.text.Length > 0 && plates.Any(plate => plate.worldBound.Overlaps(label.worldBound)))
                .Select(label => "a plate lies on: " + label.text + " at " + label.worldBound);

            return FaultsOf(card, window).Concat(covered).Select(fault => "at " + window + " " + state + ": " + fault).ToList();
        }

        private static ScrollView ScrollOf(ScreenHost host) =>
            host.SettingsView.Q<ScrollView>(className: StyleNames.SettingsScroll) ?? throw new AssertionException("The settings have no scroll.");

        private static VisualElement FootOf(ScreenHost host) =>
            host.SettingsView.Q(className: StyleNames.SettingsFoot) ?? throw new AssertionException("The settings have no foot.");

        private static VisualElement CardOver(ScreenHost host) => TheOne(host.SettingsView, StyleNames.DataCard);

        /// <summary>The words of the plates about privacy, from the left.</summary>
        private static List<string> PlatesAboutPrivacy(ScreenHost host) =>
            ShownElements.OfType<PlateButton>(FootOf(host)).Where(plate => plate.ClassListContains(StyleNames.SettingsOptions) || plate.ClassListContains(StyleNames.SettingsPolicy))
                .SelectMany(ShownElements.LabelTexts).ToList();

        private static bool ShowsASlip(ScreenHost host) => Shows(host.SettingsView, StyleNames.DataSlip);

        /// <summary>The words of the slip's plates, in their order.</summary>
        private static List<string> PlatesOf(ScreenHost host) => Texts(TheOne(CardOver(host), StyleNames.DataPlates), StyleNames.ButtonLabel);
    }
}
