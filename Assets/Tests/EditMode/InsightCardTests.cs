using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The player's Insight on the play screen (Q105, Q124, drawn as Q229 approved), driven as a player drives it, for the picked
    /// design's own player on Level 28 (<see cref="InsightSamples"/>), in the windows the design was drawn in. The card that teaches
    /// it comes once the lot lies still with nothing open over it. It lies whole in every window, with what is pressed clear of a
    /// fold and INSIGHT itself lit beside it. TRY IT and that INSIGHT go on to picking a cover; NOT NOW and Android's Back put the
    /// card away for good. INSIGHT says why it can lift no cover, and a win's card has a ticket with what the win gave.
    /// </summary>
    [HostileCulture]
    public sealed class InsightCardTests : PaperScreensFixture
    {
        /// <summary>How far two things may lie into each other: layouts round to whole pixels.</summary>
        private const float Rounding = 0.5f;

        [Test]
        [LongerInSwedish]
        public void The_card_lies_whole_in_every_window()
        {
            var faults = new List<string>();
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = OnTheLevel(InsightSample.Due, window);
                faults.AddRange(FaultsOf(CardOver(host), window).Select(fault => "at " + window + " " + fault));
                host.RemoveFromHierarchy();
            }

            Assert.That(faults, Is.Empty);
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void Insight_is_lit_where_the_screen_has_it_and_the_card_lies_beside_it(PaperWindow window)
        {
            ScreenHost host = OnTheLevel(InsightSample.Due, window);
            InsightColumn[] insights = host.Play.Query<InsightColumn>().ToList().ToArray();
            Rect own = insights[0].Plate.worldBound;
            Rect lit = TheOne(CardOver(host), StyleNames.InsightLit).Q<PlateButton>().worldBound;

            Assert.That(insights.Length, Is.EqualTo(2), "the INSIGHTs: the screen's own and the lit one");
            Assert.That(lit.position.x, Is.EqualTo(own.position.x).Within(Rounding), "the lit plate's left side");
            Assert.That(lit.position.y, Is.EqualTo(own.position.y).Within(Rounding), "its head");
            Assert.That(lit.width, Is.EqualTo(own.width).Within(Rounding), "its width");
            Assert.That(lit.height, Is.EqualTo(own.height).Within(Rounding), "its height");
            Rect whole = Around(TheOne(CardOver(host), StyleNames.InsightLit).worldBound, TheOne(CardOver(host), StyleNames.BoosterCount).worldBound);
            foreach (string part in new[] { StyleNames.SlipSheet, StyleNames.SlipPlates, StyleNames.HalfCovered })
            {
                Rect bound = BoundOf(CardOver(host), part);
                Assert.That(bound.Overlaps(whole), Is.False, "whether " + part + " at " + bound + " lies on INSIGHT at " + whole);
            }
        }

        [Test]
        public void The_card_says_what_insight_does_and_what_the_player_holds()
        {
            ScreenHost host = OnTheLevel(InsightSample.Due, PaperWindow.Phone);

            Assert.That(ShownElements.LabelTexts(TheOne(CardOver(host), StyleNames.SlipCard)), Is.EqualTo(new[]
            {
                "INSIGHT", "Look under", "one cover.", "Once a level. You have 3.", "Win covered levels to earn more.", "TRY IT", "NOT NOW",
            }));
            Assert.That(ShownElements.LabelTexts(TheOne(CardOver(host), StyleNames.InsightLit)), Is.EqualTo(new[] { "3", "INSIGHT" }));
        }

        [Test]
        public void A_large_window_breaks_the_last_sentence_beside_the_picture()
        {
            ScreenHost host = OnTheLevel(InsightSample.Due, PaperWindow.TabletSide);
            Rect picture = BoundOf(CardOver(host), StyleNames.HalfCovered);

            Assert.That(ShownElements.LabelTexts(TheOne(CardOver(host), StyleNames.SlipCard)).Skip(3).Take(3), Is.EqualTo(new[]
            {
                "Once a level. You have 3.", "Win covered levels", "to earn more.",
            }));
            foreach (Label line in ShownElements.OfType<Label>(TheOne(CardOver(host), StyleNames.InsightPart)))
            {
                Assert.That(line.worldBound.xMin + WidthAsDrawn(line), Is.LessThan(picture.xMin), "the right end of: " + line.text);
            }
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
                ScreenHost host = OnTheLevel(InsightSample.Due, window.At(pixelsPerUnit));
                Assert.That(BoundOf(CardOver(host), StyleNames.HalfCovered).height, Is.GreaterThan(0f), "the picture's height at " + window);
                host.RemoveFromHierarchy();
            }
        }

        [Test]
        public void Try_it_goes_on_to_picking_a_cover_which_a_tap_then_lifts()
        {
            ScreenHost host = OnTheLevel(InsightSample.Due, PaperWindow.Phone);

            ClickReading(simulate, host, CardOver(host), "TRY IT");
            bool stays = Shows(host, StyleNames.InsightCard);
            List<string> captions = Texts(host.Play, StyleNames.BoosterCaption);
            string toast = Toast(host);
            int covered = CoveredPieceOf(host);
            Tap(simulate, host, covered);

            Assert.That(stays, Is.False, "whether the card shows after TRY IT");
            Assert.That(captions, Is.EqualTo(new[] { "CANCEL", "MARK" }), "the boosters' captions: Insight picks");
            Assert.That(toast, Is.EqualTo("Pick a cover to lift."));
            Assert.That(TileOf(host, covered).Colour.HasValue, Is.True, "whether the picked piece shows its colour");
            Assert.That(Texts(host.Play, StyleNames.BoosterCount), Is.EqualTo(new[] { "2" }), "the charges left");
        }

        [Test]
        public void The_lit_insight_does_what_try_it_does()
        {
            ScreenHost host = OnTheLevel(InsightSample.Due, PaperWindow.InnerSide);

            Click(simulate, host, CardOver(host), StyleNames.Booster);

            Assert.That(Shows(host, StyleNames.InsightCard), Is.False, "whether the card shows");
            Assert.That(Texts(host.Play, StyleNames.BoosterCaption), Is.EqualTo(new[] { "CANCEL", "MARK" }));
        }

        [Test]
        public void Not_now_and_android_s_back_put_the_card_away_for_good([Values(true, false)] bool byThePlate)
        {
            ScreenHost host = OnTheLevel(InsightSample.Due, PaperWindow.Phone);

            if (byThePlate)
            {
                ClickReading(simulate, host, CardOver(host), "NOT NOW");
            }
            else
            {
                Assert.That(host.Back(), Is.True, "whether Back was taken");
            }

            bool stays = Shows(host, StyleNames.InsightCard);
            NextFrame(host);

            Assert.That(stays, Is.False, "whether the card shows");
            Assert.That(Shows(host, StyleNames.InsightCard), Is.False, "whether it shows again in the next frame");
            Assert.That(host.Navigator.Screen, Is.InstanceOf<AppScreen.Playing>(), "the screen after it");
            Assert.That(Texts(host.Play, StyleNames.BoosterCaption), Is.EqualTo(new[] { "INSIGHT", "MARK" }));
            Assert.That(Texts(host.Play, StyleNames.BoosterCount), Is.EqualTo(new[] { "3" }), "the charges held");
        }

        /// <summary>The play clock stands still under the card: the hooks hold it while the board is told covered (<see cref="StallHooks"/>).</summary>
        [Test]
        public void The_board_counts_as_covered_while_the_card_shows()
        {
            ScreenHost host = BeforeTheCard(PaperWindow.Phone);
            var told = new List<bool>();
            host.PlayCovered += told.Add;

            NextFrame(host);
            ClickReading(simulate, host, CardOver(host), "NOT NOW");

            Assert.That(told, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void The_card_waits_until_the_lot_lies_still()
        {
            ScreenHost host = BeforeTheCard(PaperWindow.Phone);
            host.Play.Scene.ScriptSlide(InsightSamples.WinningOrder(SessionOf(host))[0]);

            host.EachFrame();
            bool overAMovingLot = Shows(host, StyleNames.InsightCard);
            Settle(simulate, host);
            NextFrame(host);

            Assert.That(overAMovingLot, Is.False, "whether the card came while a piece was leaving");
            Assert.That(Shows(host, StyleNames.InsightCard), Is.True, "whether it came after that");
        }

        [Test]
        public void The_card_waits_while_something_else_is_open_over_the_lot()
        {
            ScreenHost host = BeforeTheCard(PaperWindow.Phone);

            Click(simulate, host, TopBar(host), StyleNames.Press4);
            NextFrame(host);
            bool overTheLeaveCard = Shows(host, StyleNames.InsightCard);
            Assert.That(host.Back(), Is.True, "the premise: whether the leave card takes Back");
            Settle(simulate, host);
            Hold(simulate, host, CoveredPieceOf(host));
            NextFrame(host);
            bool overTheMarks = Shows(host, StyleNames.InsightCard);
            ClickReading(simulate, host, host.Play, "DONE");
            host.ScriptShowRules();
            NextFrame(host);
            host.ScriptHideRules();
            Settle(simulate, host);
            bool afterTheRules = Shows(host, StyleNames.InsightCard);
            NextFrame(host);

            Assert.That(overTheLeaveCard, Is.False, "whether it came over the leave card");
            Assert.That(overTheMarks, Is.False, "whether it came over the mark sheet");
            Assert.That(afterTheRules, Is.False, "whether it came under the rules");
            Assert.That(Shows(host, StyleNames.InsightCard), Is.True, "whether it came once nothing was open");
        }

        [TestCase(InsightSample.UsedHere, "2", "One cover a level.")]
        [TestCase(InsightSample.NoCharge, "0", "Win covered levels to earn more.")]
        public void Insight_answers_why_it_can_lift_no_cover_and_lifts_none(InsightSample sample, string held, string answer)
        {
            foreach (PaperWindow window in PaperWindow.Every)
            {
                ScreenHost host = OnTheLevel(sample, window);
                InsightColumn insight = host.Play.Q<InsightColumn>();

                simulate.Click(insight.Plate);
                Pass(host, tenthsOfASecond: 5);

                Assert.That(Shows(host, StyleNames.InsightCard), Is.False, "whether the card came at " + window);
                Assert.That(Toast(host), Is.EqualTo(answer), "what it answers at " + window);
                Assert.That(window.HoldsClear(host.Play.Q<Toast>().Q<PlateButton>().worldBound), Is.True, "whether the answer lies whole at " + window);
                Assert.That(SqueezedLabels(host.Play.Q<Toast>()), Is.Empty, "its words at " + window);
                Assert.That(ShownElements.LabelTexts(insight), Is.EqualTo(new[] { held, "INSIGHT" }), "INSIGHT at " + window);
                Assert.That(insight.ClassListContains(StyleNames.Faded), Is.True, "whether INSIGHT is dull at " + window);
                Settle(simulate, host);
                Assert.That(Toast(host), Is.Empty, "the toast a while later at " + window);
                host.RemoveFromHierarchy();
            }
        }

        [TestCaseSource(typeof(PaperWindow), nameof(PaperWindow.Every))]
        public void A_win_s_card_has_a_ticket_with_the_gold_and_the_charge_it_gave(PaperWindow window)
        {
            ScreenHost host = OnTheLevel(InsightSample.OneToEarn, window);

            Win(host);

            VisualElement card = TheOne(host.Play, StyleNames.WinCard);
            VisualElement ticket = TheOne(card, StyleNames.Earned);
            Assert.That(ShownElements.LabelTexts(ticket), Is.EqualTo(new[] { "+35", "GOLD", "+1", "INSIGHT" }));
            Assert.That(FaultsOf(card, window), Is.Empty);
            Assert.That(window.HoldsClear(ticket.worldBound), Is.True, "whether the ticket lies whole in the window: " + ticket.worldBound);
            Assert.That(BoundOf(ticket, StyleNames.Coins).yMin, Is.GreaterThan(BoundOf(card, StyleNames.WinStars).yMax), "the coins' head, against the stars' foot");
            Assert.That(ticket.worldBound.yMax, Is.LessThan(BoundOf(card, StyleNames.WinLines).yMin + 48f), "the ticket's foot, against the lines");
        }

        [Test]
        public void A_win_that_earned_no_charge_shows_its_gold_alone()
        {
            ScreenHost host = OnTheLevel(InsightSample.EveryChargeHeld, PaperWindow.Phone);

            Win(host);

            VisualElement ticket = TheOne(host.Play, StyleNames.Earned);
            Assert.That(ShownElements.LabelTexts(ticket), Is.EqualTo(new[] { "+35", "GOLD" }));
            Assert.That(ticket.layout.width, Is.EqualTo(169f).Within(Rounding), "the ticket's width: the stub of the gold");
            Assert.That(ShownElements.IsShown(ticket.Q<InsightMark>()), Is.False, "whether the eye shows");
        }

        [Test]
        public void A_win_that_gives_nothing_has_no_ticket()
        {
            ScreenHost host = OnTheLevel(InsightSample.EveryChargeHeld, PaperWindow.Phone);
            Win(host);
            float withATicket = TheOne(host.Play, StyleNames.WinCard).layout.height;

            ClickReading(simulate, host, TheOne(host.Play, StyleNames.WinCard), "PLAY AGAIN");
            Win(host);

            Assert.That(Shows(host, StyleNames.Earned), Is.False, "whether the win of a level won before has a ticket");
            Assert.That(TheOne(host.Play, StyleNames.WinCard).layout.height, Is.EqualTo(withATicket - 62f).Within(Rounding), "the card's height, without the ticket's room");
        }

        /// <summary>The design's player on Level 28 with their Insight standing so, once the lot lies still and a frame of the game has passed.</summary>
        private ScreenHost OnTheLevel(InsightSample sample, PaperWindow window)
        {
            Navigator navigator = PlayerOver(InsightSamples.Save, Desks.None.With(InsightSamples.DeskOf(sample)));
            InsightSamples.Open(sample, navigator);
            ScreenHost host = Show(navigator, window);
            NextFrame(host);

            return host;
        }

        /// <summary>The same for a player who is due to be taught Insight, before that frame.</summary>
        private ScreenHost BeforeTheCard(PaperWindow window)
        {
            Navigator navigator = PlayerOver(InsightSamples.Save, Desks.None.With(InsightSamples.DeskOf(InsightSample.Due)));
            InsightSamples.Open(InsightSample.Due, navigator);

            return Show(navigator, window);
        }

        /// <summary>What the game does in a frame, which the tests' panel does not, and what comes of it.</summary>
        private void NextFrame(ScreenHost host)
        {
            host.EachFrame();
            Settle(simulate, host);
        }

        private void Pass(ScreenHost host, int tenthsOfASecond)
        {
            for (int step = 0; step < tenthsOfASecond; step++)
            {
                host.Advance(100f);
                simulate.FrameUpdate();
            }
        }

        private void Win(ScreenHost host) => SlideAll(simulate, host, InsightSamples.WinningOrder(SessionOf(host)).Select(piece => (int)piece.Value).ToArray());

        private static VisualElement CardOver(ScreenHost host) => TheOne(host.Play, StyleNames.InsightCard);

        private static GameSession SessionOf(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Playing playing ? playing.Session : throw new AssertionException("No level is in play.");

        private static int CoveredPieceOf(ScreenHost host)
        {
            GameSession session = SessionOf(host);
            return session.Entry.Level.Vehicles.First(vehicle => session.IsShownCovered(vehicle.Id)).Id.Value;
        }

        private static Rect Around(Rect one, Rect other) =>
            Rect.MinMaxRect(Mathf.Min(one.xMin, other.xMin), Mathf.Min(one.yMin, other.yMin), Mathf.Max(one.xMax, other.xMax), Mathf.Max(one.yMax, other.yMax));
    }
}
