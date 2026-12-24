using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core;
using CoveredLot.Core.Development;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The choice of the language (Q117, Q234) in a game that speaks all of them (<see cref="LanguageSamples"/>): the settings'
    /// way to the page, each language by its own name with the spoken one marked, the choice, which counts at once and leaves the
    /// page open, and the ways back. The page and the settings' foot with its plate lie whole in every window, with nothing to
    /// press on a fold. A game that speaks English alone has neither.
    /// </summary>
    [HostileCulture]
    public sealed class LanguageScreensTests : PaperScreensFixture
    {
        private static readonly string[] Names =
        {
            "English", "Fran\u00E7ais", "Deutsch", "Italiano", "Espa\u00F1ol", "Portugu\u00EAs (Brasil)", "\u65E5\u672C\u8A9E", "\uD55C\uAD6D\uC5B4",
        };

        private static readonly PaperWindow[] Windows = PaperWindow.Every.Append(PaperWindow.PhoneBetweenBars).ToArray();

        [TearDown]
        public void SpeakEnglish() => Copy.Speak(EnglishWords.Instance);

        [Test]
        public void A_game_that_speaks_English_alone_has_no_way_to_the_languages()
        {
            ScreenHost host = OpenTheSettings(PlayerOver(DailySamples.Save, Desks.None), PaperWindow.Phone);

            Assert.That(Shows(host.SettingsView, StyleNames.SettingsOpening), Is.False);
        }

        [Test]
        public void The_settings_open_the_languages_with_the_spoken_one_marked()
        {
            ScreenHost host = OpenTheLanguages(PaperWindow.Phone);

            Assert.That(Texts(host.Languages, StyleNames.LanguageName), Is.EqualTo(Names));
            Assert.That(Marked(host), Is.EqualTo(new[] { "English" }));
            Assert.That(Texts(host.Languages, StyleNames.RulesTitle), Is.EqualTo(new[] { "LANGUAGE" }));
        }

        [Test]
        public void Both_ways_back_lead_to_the_settings_again()
        {
            ScreenHost host = OpenTheLanguages(PaperWindow.Phone);
            Click(simulate, host, host.Languages, StyleNames.Press4);
            bool backByThePlate = Shows(host, StyleNames.Settings) && !Shows(host, StyleNames.Languages);
            Click(simulate, host, host.SettingsView, StyleNames.SettingsOpening);
            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(backByThePlate, Is.True, "whether the page's plate led to the settings");
            Assert.That(taken, Is.True, "whether the screens took Android's Back");
            Assert.That(Shows(host, StyleNames.Settings) && !Shows(host, StyleNames.Languages), Is.True, "whether Back led to the settings");
        }

        [Test]
        public void A_choice_counts_at_once_and_leaves_the_page_open()
        {
            ScreenHost host = OpenTheLanguages(PaperWindow.Phone);
            int told = 0;
            host.LanguageChanged += () => told++;

            Press(host, PlateOf(host, "Deutsch"));
            List<string> marked = Marked(host);
            string title = Texts(host.Languages, StyleNames.RulesTitle).Single();
            Press(host, PlateOf(host, "Deutsch"));

            Assert.That(marked, Is.EqualTo(new[] { "Deutsch" }));
            Assert.That(title, Is.EqualTo(LongerWords.Instance.TextOf(string.Empty, "LANGUAGE")), "the page's title in the language chosen");
            Assert.That(Copy.Language, Is.EqualTo(Language.German), "what the copy speaks");
            Assert.That(told, Is.EqualTo(1), "how often the screens said so, with a press on the language already spoken after it");
        }

        [Test]
        public void The_page_and_the_settings_foot_lie_whole_in_every_window()
        {
            var faults = new List<string>();
            foreach (PaperWindow window in Windows)
            {
                ScreenHost host = OpenTheSettings(InEveryLanguage(), window);
                ScrollTo(host, ScrollOf(host), ScrollOf(host).verticalScroller.highValue);
                VisualElement foot = host.SettingsView.Q(className: StyleNames.SettingsFoot);
                faults.AddRange(FaultsOf(foot, window).Select(fault => "the foot at " + window + " " + fault));
                faults.AddRange(PlatesOnTheFold(foot, window).Select(fault => "the foot at " + window + " " + fault));
                Click(simulate, host, host.SettingsView, StyleNames.SettingsOpening);
                faults.AddRange(FaultsOf(host.Languages, window).Select(fault => "the page at " + window + " " + fault));
                faults.AddRange(PlatesOnTheFold(host.Languages, window).Select(fault => "the page at " + window + " " + fault));
                faults.AddRange(ShownElements.WithClass(host.Languages, StyleNames.LanguagePlate).Where(plate => !window.Holds(plate.worldBound))
                    .Select(plate => "the page at " + window + " has a plate to scroll to: " + plate.worldBound));
                host.RemoveFromHierarchy();
            }

            Assert.That(string.Join("\n", faults), Is.Empty);
        }

        private static IEnumerable<string> PlatesOnTheFold(VisualElement within, PaperWindow window) =>
            !window.Shape.FoldsDownTheMiddle && within.ClassListContains(StyleNames.SettingsFoot)
                ? Enumerable.Empty<string>()
                : ShownElements.OfType<PlateButton>(within).Where(plate => window.FoldsThrough(plate.worldBound)).Select(plate => "has a plate on the fold: " + plate.worldBound);

        private static Navigator InEveryLanguage() =>
            PlayerOver(DailySamples.Save, Desks.None.With(AccountSamples.DeskOver(new SampleAccountServer())).With(LanguageSamples.Desk()));

        private ScreenHost OpenTheSettings(Navigator navigator, PaperWindow window)
        {
            ScreenHost host = Show(new ScreenHost(navigator, BuildKind.Release, TesterIdentity.Hidden, Option.Some("https://example.com/privacy"), _ => { }), window);
            Click(simulate, host, host.Home, StyleNames.HomeSettings);

            return host;
        }

        private ScreenHost OpenTheLanguages(PaperWindow window)
        {
            ScreenHost host = OpenTheSettings(InEveryLanguage(), window);
            Click(simulate, host, host.SettingsView, StyleNames.SettingsOpening);

            return host;
        }

        private static ScrollView ScrollOf(ScreenHost host) =>
            host.SettingsView.Q<ScrollView>(className: StyleNames.SettingsScroll) ?? throw new AssertionException("The settings have no scroll.");

        private static VisualElement PlateOf(ScreenHost host, string name) =>
            ShownElements.WithClass(host.Languages, StyleNames.LanguagePlate).Single(plate => ShownElements.LabelTexts(plate).Contains(name));

        /// <summary>The languages whose plates are cream with a tick.</summary>
        private static List<string> Marked(ScreenHost host) => ShownElements.WithClass(host.Languages, StyleNames.LanguagePlate)
            .Where(plate => plate.ClassListContains(StyleNames.ToneOn) && plate.Q<IconFigure>() is not null)
            .Select(plate => ShownElements.LabelTexts(plate).Single())
            .ToList();
    }
}
