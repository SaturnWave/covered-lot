using System.Collections.Generic;
using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The Insight button on the play screen (P12 item 4), clicked as a player clicks it, in a 360 x 800 panel with the
    /// game's theme. On the Example of form A, as the owner plays it: Insight turns picking on, with "Pick a cover to
    /// lift." in the status line and Cancel, which turns it off again, so a click on the blue 3 drives it out as usual;
    /// while picking, a click on an open tile drives nothing out, and a click on the covered blue 3 shows it open as Bv,
    /// ends picking and greys the button, which stays in view; Restart keeps the cover shown, and stops picking when it is
    /// on. Level 1, which has no covers, shows no Insight button, nor does a tester's covered level.
    /// </summary>
    [HostileCulture]
    public sealed class InsightScreenTests : UITestFixture
    {
        /// <summary>The panel updates a click needs: the repaint's styles, the layout, and the layout a geometry change makes.</summary>
        private const int UpdatesToSettle = 3;

        /// <summary>The Example's vehicles, ids 0 to 8.</summary>
        private const int ExampleVehicles = 9;

        private static readonly Vector2 PhonePanel = new Vector2(360, 800);

        private static readonly OwnerCode TestOwner = new OwnerCode(OwnerCode.Sha256Of("TESTOWNER2345678"));

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void Insight_picks_a_cover_which_shows_open_and_the_button_greys_and_stays()
        {
            ScreenHost host = ShowEntry(0);
            Button insight = TheInsightButton(host);
            Assert.That((insight.text, insight.enabledSelf), Is.EqualTo((Copy.InsightButton, true)), "the Insight button at the start");

            ClickButton(host, Copy.InsightButton);
            Assert.That(ShownTexts(host, StyleNames.Status), Is.EqualTo(new[] { Copy.PickACover }), "the status line while picking");
            Assert.That(TheInsightButton(host).text, Is.EqualTo(Copy.Cancel), "the Insight button while picking");
            ClickTile(host, 0);
            Assert.That(ShownElements.WithClass(host, StyleNames.Tile).Count, Is.EqualTo(ExampleVehicles), "the tiles shown after a click on an open tile while picking");
            ClickTile(host, 3);

            Assert.That(TileLabels(host)[3], Is.EqualTo("Bv"), "tile 3's label once Insight has shown it");
            Assert.That(TileLabels(host)[7], Is.EqualTo("?<"), "tile 7's label, still covered");
            insight = TheInsightButton(host);
            Assert.That((insight.text, insight.enabledSelf), Is.EqualTo((Copy.InsightButton, false)), "the Insight button once spent");
            Assert.That(ShownTexts(host, StyleNames.Status), Is.EqualTo(new[] { string.Empty }), "the status line once picked");

            ClickButton(host, Copy.Restart);
            Assert.That(TileLabels(host)[3], Is.EqualTo("Bv"), "tile 3's label after Restart, as the level's Insight carries over");
            Assert.That(TheInsightButton(host).enabledSelf, Is.False, "whether the Insight button can be clicked after Restart");
        }

        [Test]
        public void Cancel_stops_picking_so_a_click_on_a_cover_drives_it_out_and_Insight_stays_unspent()
        {
            ScreenHost host = ShowEntry(0);

            ClickButton(host, Copy.InsightButton);
            ClickButton(host, Copy.Cancel);
            Assert.That(ShownTexts(host, StyleNames.Status), Is.EqualTo(new[] { string.Empty }), "the status line after Cancel");
            ClickTile(host, 3);

            Assert.That(ShownElements.WithClass(host, StyleNames.Tile).Count, Is.EqualTo(ExampleVehicles - 1), "the tiles shown once the blue 3 has driven out");
            Assert.That(ShownTexts(host, StyleNames.Status), Is.EqualTo(new[] { "Cover lifted: blue." }), "the status line");
            Assert.That(TheInsightButton(host).enabledSelf, Is.True, "whether Insight can still be used, on the covered red 7");
        }

        [Test]
        public void Restart_stops_picking()
        {
            ScreenHost host = ShowEntry(0);
            ClickButton(host, Copy.InsightButton);

            ClickButton(host, Copy.Restart);

            Assert.That(ShownTexts(host, StyleNames.Status), Is.EqualTo(new[] { string.Empty }), "the status line after Restart");
            Assert.That(TheInsightButton(host).text, Is.EqualTo(Copy.InsightButton), "the Insight button after Restart");
        }

        [Test]
        public void A_level_without_covers_and_a_tester_s_covered_level_show_no_Insight_button()
        {
            ScreenHost owner = ShowEntry(1);
            Assert.That(ShownButtonTexts(owner), Does.Not.Contain(Copy.InsightButton), "the buttons on Level 1, which has no covers");

            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new AssertionException("no code");
            var navigator = new Navigator(new MemorySaves(TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(13))), form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var tester = new ScreenHost(navigator, BuildKind.Release);
            rootVisualElement.Clear();
            rootVisualElement.Add(tester);
            Settle();
            ClickButton(tester, Copy.Play);

            Assert.That(ShownTexts(tester, StyleNames.Title), Is.EqualTo(new[] { "Level 13" }), "the tester's level");
            Assert.That(ShownElements.WithClass(tester, StyleNames.Ledger).Count, Is.EqualTo(1), "the ledgers shown: Level 13 of form B is covered");
            Assert.That(ShownButtonTexts(tester), Does.Not.Contain(Copy.InsightButton), "the tester's buttons");
        }

        /// <summary>The screens of a release build over form A's catalogue, as the owner plays it, with the entry at the index open.</summary>
        private ScreenHost ShowEntry(int index)
        {
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(index);
            var host = new ScreenHost(navigator, BuildKind.Release);
            rootVisualElement.Add(host);
            Settle();
            return host;
        }

        private void ClickTile(ScreenHost host, int piece)
        {
            VisualElement tile = host.Query(className: StyleNames.Tile).ToList()[piece];
            Assert.That(ShownElements.IsShown(tile), Is.True, "whether the tile is shown to be clicked");
            simulate.Click(tile);
            Settle();
        }

        private void ClickButton(VisualElement root, string text)
        {
            foreach (Button button in ShownElements.OfType<Button>(root))
            {
                if (button.text == text)
                {
                    simulate.Click(button);
                    Settle();
                    return;
                }
            }

            throw new AssertionException("No shown button reads " + text + ".");
        }

        private void Settle()
        {
            for (int update = 0; update < UpdatesToSettle; update++)
            {
                simulate.FrameUpdate();
            }
        }

        private static Button TheInsightButton(VisualElement root)
        {
            List<VisualElement> buttons = ShownElements.WithClass(root, StyleNames.Insight);
            Assert.That(buttons.Count, Is.EqualTo(1), "the Insight buttons shown");
            return (Button)buttons[0];
        }

        /// <summary>Each tile's label, in PieceId order, shown or not.</summary>
        private static List<string> TileLabels(VisualElement root)
        {
            var labels = new List<string>();
            foreach (VisualElement tile in root.Query(className: StyleNames.Tile).ToList())
            {
                labels.Add(tile.Q<Label>(className: StyleNames.TileLabel).text);
            }

            return labels;
        }

        private static List<string> ShownButtonTexts(VisualElement root)
        {
            var texts = new List<string>();
            foreach (Button button in ShownElements.OfType<Button>(root))
            {
                texts.Add(button.text);
            }

            return texts;
        }

        private static List<string> ShownTexts(VisualElement root, string className)
        {
            var texts = new List<string>();
            foreach (Label label in ShownElements.OfType<Label>(root))
            {
                if (label.ClassListContains(className))
                {
                    texts.Add(label.text);
                }
            }

            return texts;
        }
    }
}
