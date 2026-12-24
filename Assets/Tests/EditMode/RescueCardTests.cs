using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Development;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The card of a fail that something can still save (Q234; docs/design-q198/pick/fail.html), driven as a player drives it, for
    /// the fails the design draws (<see cref="FailSamples"/>), in the windows it was drawn in and in three others. It lies whole,
    /// clear of the bays and of PAR's flag, which alone stay lit, with nothing to press on a fold. Its choices are of one size,
    /// the free retry first and the only red one; what the player's gold does not reach takes no press. In a phone's window and a
    /// tall one INSIGHT and MARK are away while it stands. A window that opens or turns under the card lays it out anew.
    /// </summary>
    [HostileCulture]
    public sealed class RescueCardTests : PaperScreensFixture
    {
        /// <summary>How far two things may lie into each other: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        [Test]
        public void The_card_lies_whole_in_every_window_clear_of_the_bays([Values] FailSample sample)
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = LostAt(sample, window);
                faults.AddRange(FaultsAt(host, window));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [Test]
        public void The_card_says_what_the_design_s_says()
        {
            ScreenHost host = LostAt(FailSample.EveryRescue, PaperWindow.Phone);

            Assert.That(ShownElements.LabelTexts(CardOver(host)), Is.EqualTo(new[]
            {
                "All bays are full.", "One more bay or a rewind can still win.", "RETRY", "FREE", "+1", "BAY", "150 GOLD", "WORTH $0.50",
                "REWIND", "MOVES BACK", "1", "2", "3", "50 GOLD", "WORTH $0.17", "WATCH", "AN AD", "+1 BAY", "230", "HOME",
            }));
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void The_choices_are_of_one_size_with_the_free_retry_first_and_alone_in_red(PaperWindow window)
        {
            ScreenHost host = LostAt(FailSample.EveryRescue, window);
            VisualElement[] choices = ShownElements.WithClass(CardOver(host), StyleNames.RescueRow).SelectMany(row => row.Children()).ToArray();

            Assert.That(choices.Length, Is.EqualTo(4), "the choices");
            Assert.That(choices[0].ClassListContains(StyleNames.RescueAgain), Is.True, "whether the free retry comes first");
            Assert.That(ShownElements.WithClass(CardOver(host), StyleNames.ToneAccent), Is.EqualTo(new[] { choices[0] }), "the red plates");
            Assert.That(choices.Select(choice => choice.layout.width), Is.All.EqualTo(choices[0].layout.width).Within(Rounding), "their widths");
            Assert.That(choices.Select(choice => choice.layout.height), Is.All.EqualTo(choices[0].layout.height).Within(Rounding), "their heights");
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void Under_the_card_the_bays_and_par_s_flag_alone_stay_lit(PaperWindow window)
        {
            ScreenHost host = LostAt(FailSample.EveryRescue, window);
            Rect bays = BaysWithTheFlag(host);
            Dim dim = host.Play.Q<Dim>();

            PanelRect lit = dim.Lit.TryGet(out PanelRect part) ? part : throw new AssertionException("The dim leaves nothing lit.");
            Rect shown = dim.LocalToWorld(new Rect(lit.X.Value, lit.Y.Value, lit.Size.Width.Value, lit.Size.Height.Value));
            Assert.That(dim.resolvedStyle.opacity, Is.EqualTo(1f), "the dim's opacity");
            Assert.That((shown.xMin, shown.xMax, shown.yMin), Is.EqualTo((bays.xMin, bays.xMax, bays.yMin)), "the lit part's sides and its top, against the bays' with the flag");
            Assert.That(shown.yMax - bays.yMax, Is.InRange(0f, 8f), "how far under the bays it goes: over their front");
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void Insight_and_mark_are_away_where_the_card_covers_them_until_the_level_goes_on(PaperWindow window)
        {
            ScreenHost host = LostAt(FailSample.EveryRescue, window);
            VisualElement boosters = host.Play.Q(className: StyleNames.Boosters);
            Visibility underTheCard = boosters.resolvedStyle.visibility;

            Click(simulate, host, CardOver(host), StyleNames.RescueBay);

            Assert.That(underTheCard, Is.EqualTo(window.Shape.Layout == ScreenLayout.Column ? Visibility.Hidden : Visibility.Visible), "under the card");
            Assert.That(SessionOf(host).Outcome, Is.EqualTo(new Outcome.InPlay()), "the premise: the level goes on");
            Assert.That(boosters.resolvedStyle.visibility, Is.EqualTo(Visibility.Visible), "once the level goes on");
        }

        [Test]
        public void What_the_gold_does_not_reach_is_dull_and_takes_no_press()
        {
            ScreenHost host = LostAt(FailSample.TooLittleGold, PaperWindow.Phone);

            Click(simulate, host, CardOver(host), StyleNames.RescueBay);
            ClickReading(simulate, host, CardOver(host), "1");

            Assert.That(ShownElements.WithClass(CardOver(host), StyleNames.RescueDull).Count, Is.EqualTo(2), "the dull choices: one more bay and the rewind");
            Assert.That(SessionOf(host).Outcome, Is.InstanceOf<Outcome.Failed>(), "the level's outcome after a press on each");
            Assert.That(host.Navigator.Gold.Value, Is.EqualTo(40), "the player's gold");
        }

        [Test]
        public void The_rewind_an_ad_brought_costs_nothing_and_goes_back_as_far_as_is_pressed()
        {
            ScreenHost host = LostAt(FailSample.EarnedRewind, PaperWindow.Phone);
            List<string> print = ShownElements.LabelTexts(CardOver(host));
            int inTheLot = Tiles(host).Count;

            ClickReading(simulate, host, CardOver(host), "2");

            Assert.That(print, Is.EqualTo(new[] { "All bays are full.", "A rewind of up to 2 moves can still win.", "RETRY", "FREE", "REWIND", "MOVES BACK", "1", "2", "FREE", "HOME" }));
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether a card shows over the level in play");
            Assert.That(Tiles(host).Count, Is.EqualTo(inTheLot + 2), "the pieces in the lot");
            Assert.That(host.Navigator.Gold.Value, Is.EqualTo(230), "the player's gold");
        }

        [Test]
        public void A_window_that_opens_or_turns_lays_the_card_out_anew_and_its_choices_still_take_their_press()
        {
            ScreenHost host = LostAt(FailSample.EveryRescue, PaperWindow.Phone);
            foreach (PaperWindow window in new[] { PaperWindow.InnerSide, PaperWindow.TabletSide, PaperWindow.Phone, PaperWindow.InnerSide })
            {
                pixelsPerPoint = window.PixelsPerUnit;
                panelSize = window.Size;
                host.Pad(window.Insets);
                Settle(simulate, host);

                Assert.That(FaultsAt(host, window), Is.Empty);
            }

            Click(simulate, host, CardOver(host), StyleNames.RescueBay);

            Assert.That(SessionOf(host).SpareUsed, Is.True, "whether the bay was added");
        }

        /// <summary>
        /// Sizes are rounded to the display's pixels, so a part that takes its room from another's size may rest at one density
        /// and go back and forth for ever at the next. The panel then logs an error, which fails the test.
        /// </summary>
        [Test]
        public void The_card_comes_to_rest_at_other_densities_too([Values(2f, 2.3f, 2.56f, 3.2f, 3.6f)] float pixelsPerUnit)
        {
            foreach (PaperWindow window in PaperWindow.All.Where(each => each.Size.x <= 500f).Append(PaperWindow.InnerSide))
            {
                ScreenHost host = LostAt(FailSample.EveryRescue, window.At(pixelsPerUnit));
                Assert.That(FaultsAt(host, window), Is.Empty);
                host.RemoveFromHierarchy();
            }
        }

        /// <summary>The design's player with the sample's fail on the screen and its card come in; where an ad brings the rewind, with that ad played.</summary>
        private ScreenHost LostAt(FailSample sample, PaperWindow window)
        {
            Navigator navigator = PlayerOver(FailSamples.SaveOf(sample), Desks.None.With(ShopSamples.DeskOf(ShopSample.Page)));
            PieceId last = FailSamples.PlayUpToTheLastMove(sample, navigator);
            ScreenHost host = Show(navigator, window);
            host.Play.Scene.ScriptSlide(last);
            Settle(simulate, host);
            if (sample == FailSample.EarnedRewind)
            {
                Click(simulate, host, CardOver(host), StyleNames.RescueAd);
            }

            return host;
        }

        /// <summary>What of the card does not lie as it must in this window, and whether it lies over the bays or their flag.</summary>
        private IEnumerable<string> FaultsAt(ScreenHost host, PaperWindow window)
        {
            Rect card = CardOver(host).worldBound;
            Rect bays = BaysWithTheFlag(host);
            IEnumerable<string> over = card.Overlaps(bays) ? new[] { "lies over the bays: the card at " + card + ", the bays at " + bays } : Enumerable.Empty<string>();

            return FaultsOf(CardOver(host), window).Concat(over).Select(fault => "at " + window + " " + fault);
        }

        /// <summary>The bays on the screen, with the room over them that PAR's flag takes.</summary>
        private static Rect BaysWithTheFlag(ScreenHost host)
        {
            PanelRect bays = host.Play.Scene.Rail.TryGet(out BayRailGeometry? rail) ? rail.Rail : throw new AssertionException("The bays are not laid out.");
            return host.Play.Q<Dim>().LocalToWorld(new Rect(bays.X.Value, bays.Y.Value - ParFlag.Rise, bays.Size.Width.Value, bays.Size.Height.Value + ParFlag.Rise));
        }

        private static VisualElement CardOver(ScreenHost host) => TheOne(host.Play, StyleNames.RescueCard);

        private static GameSession SessionOf(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Playing playing ? playing.Session : throw new AssertionException("No level is in play.");
    }
}
