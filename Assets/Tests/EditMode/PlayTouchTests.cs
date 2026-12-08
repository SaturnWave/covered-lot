using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Stage;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The play screen's touches in the user's design (Covered Lot v2), on the Example for the owner of form A, in a 360 x 800
    /// panel with the game's theme. Taps, long presses and cancels go through the panel's own pointer events, as a finger's
    /// do: a pointer pressed on a piece, which the piece then holds, and let go. Every touch of the screen while a level is
    /// in play is told (PlayView.PlayTouched, which the merge with master points at GameSession.Touched for the stall clock):
    /// every press on a piece, whatever it does, and the screen's own touches, Mark and Insight's picking switched, a ledger
    /// pill, the mark sheet opened and closed with Done; once the level is over none is. The Rules view's cover of a level in
    /// play is told by the screen host (ScreenHost.PlayCovered, for the play clock), opened and closed, and the top bar's
    /// Rules lets go of a press another finger holds, so that it makes no move and opens no mark sheet under the rules.
    /// </summary>
    [HostileCulture]
    public sealed class PlayTouchTests : UITestFixture
    {
        private const int ExampleVehicles = 9;
        private static readonly Vector2 PhonePanel = new(360, 800);
        private static readonly int[] FailingLine = { 0, 3, 1, 8 };

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void Through_the_panel_s_pointer_events_a_tap_bumps_a_blocked_piece_and_shows_a_free_one_s_hint()
        {
            ScreenHost host = ShowExample();

            PointerTap(simulate, host, 5);
            bool ringed = Shows(host.Play.Scene, StyleNames.Blocker);
            string bump = host.Play.Q<Client.Chrome.Toast>().Text;
            PointerTap(simulate, host, 0);

            Assert.That(ringed, Is.True, "whether the blocker's ring shows after the tap on piece 5");
            Assert.That(bump, Is.EqualTo(Copy.SomethingInTheWay), "the toast after the tap on piece 5");
            Assert.That(host.Play.Q<Client.Chrome.Toast>().Text, Is.EqualTo(Copy.DragHint), "the toast after the tap on piece 0");
            Assert.That(Tiles(host), Is.EqualTo(Enumerable.Range(0, ExampleVehicles)), "the pieces in the lot: a tap sends none out while pieces leave by a slide");
        }

        [Test]
        public void Through_the_panel_s_pointer_events_a_long_press_on_a_tarp_opens_its_sheet_and_a_slide_sends_a_piece_out()
        {
            ScreenHost host = ShowExample();

            PointerHold(simulate, host, 3);
            List<string> cells = Texts(host.Play, StyleNames.SheetChip);
            Click(simulate, host, Plates(host.Play, StyleNames.Sheet)[0], StyleNames.ToneAccent);
            PointerSlide(simulate, host, 0);

            Assert.That(cells, Is.EqualTo(new[] { "C3", "C4" }), "the sheet's cells after the long press on piece 3");
            Assert.That(Tiles(host), Has.No.Member(0), "the pieces in the lot after the slide of piece 0");
            Assert.That(Texts(host.Play, StyleNames.FreeLine), Is.EqualTo(new[] { "3 BAYS FREE" }), "the bays free after it");
        }

        /// <summary>
        /// A system may cancel a touch (a gesture takes it): the cancelled press ends as no move and no tap, its piece back in
        /// place, even a slide that had armed. Today's input path reports a cancelled touch as a release; this guards a later
        /// one that tells them apart.
        /// </summary>
        [Test]
        public void A_cancelled_press_sends_its_piece_back_unsent_even_once_its_slide_has_armed()
        {
            ScreenHost host = ShowExample();
            PieceFigure zero = TileOf(host, 0);
            var rest = new Vector2(zero.X, zero.Y);
            Vector2 centre = PickedCentre(simulate, host, 0);
            Vector2 armed = centre + (NoseOf(host, 0) * 40f);

            simulate.MouseDown(centre);
            simulate.MouseMove(centre, armed);
            Cancel(zero, MouseCancel(armed));
            simulate.MouseUp(armed);
            Settle(simulate, host);

            Assert.That(Tiles(host), Has.Member(0), "the pieces in the lot: piece 0 was not sent out");
            Assert.That(Session(host).LastTap, Is.InstanceOf<TapFeedback.None>(), "the session's last tap: none");
            Assert.That(new Vector2(zero.X, zero.Y), Is.EqualTo(rest), "piece 0's place, against its rest");
        }

        /// <summary>Another pointer's cancel, a second finger's, ends nothing: the press under way still slides its piece out.</summary>
        [Test]
        public void Another_pointer_s_cancel_leaves_the_press_under_way_which_still_slides_its_piece_out()
        {
            ScreenHost host = ShowExample();
            PieceFigure zero = TileOf(host, 0);
            Vector2 centre = PickedCentre(simulate, host, 0);
            Vector2 started = centre + (NoseOf(host, 0) * 10f);
            Vector2 armed = centre + (NoseOf(host, 0) * 40f);

            simulate.MouseDown(centre);
            simulate.MouseMove(centre, started);
            Cancel(zero, TouchCancel(started));
            simulate.MouseMove(started, armed);
            simulate.MouseUp(armed);
            Settle(simulate, host);

            Assert.That(Tiles(host), Has.No.Member(0), "the pieces in the lot: piece 0 slid out");
        }

        /// <summary>
        /// Every press on a piece while the level is in play is told as one touch, whatever the press then does: a tap on a
        /// piece that could leave (its hint), a tap on a blocked one (a bump), a press let go before its slide armed, a press
        /// with a second finger's on another piece (two touches), a press in the Tap setting that moved, and a slide out
        /// through the panel's pointer events.
        /// </summary>
        [Test]
        public void Every_press_on_a_piece_in_play_is_told_as_a_touch_whatever_the_press_then_does()
        {
            ScreenHost host = ShowExample();
            var touches = new List<int>
            {
                TouchesDuring(host, () => Tap(simulate, host, 0)),
                TouchesDuring(host, () => Tap(simulate, host, 5)),
                TouchesDuring(host, () =>
                {
                    host.Play.Scene.ScriptDown(new PieceId(0));
                    host.Play.Scene.ScriptMoveBy(NoseOf(host, 0) * 10f);
                    host.Play.Scene.ScriptUp();
                    Settle(simulate, host);
                }),
                TouchesDuring(host, () =>
                {
                    host.Play.Scene.ScriptDown(new PieceId(1));
                    Vector2 four = PickedCentre(simulate, host, 4);
                    simulate.MouseDown(four);
                    simulate.MouseUp(four);
                    host.Play.Scene.ScriptUp();
                    Settle(simulate, host);
                }),
            };
            host.Play.SlideBy = SlideBy.Tap;
            touches.Add(TouchesDuring(host, () =>
            {
                host.Play.Scene.ScriptDown(new PieceId(1));
                host.Play.Scene.ScriptMoveBy(new Vector2(0f, 10f));
                host.Play.Scene.ScriptUp();
                Settle(simulate, host);
            }));
            host.Play.SlideBy = SlideBy.Drag;
            touches.Add(TouchesDuring(host, () => PointerSlide(simulate, host, 0)));

            Assert.That(
                touches,
                Is.EqualTo(new[] { 1, 1, 1, 2, 1, 1 }),
                "the touches told: a tap on 0 (its hint), a tap on 5 (a bump), a press on 0 let go before it armed, a press on 1 with a second finger's on 4, "
                + "a press on 1 in the Tap setting that moved, a slide of 0 out");
            Assert.That(Tiles(host), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }), "the pieces in the lot: only the slide sent one out");
        }

        /// <summary>
        /// The play screen's own touches are told too: Mark switched on and off, a press Mark cannot take (an open piece),
        /// Insight's picking switched on and off, a press it cannot take, a ledger pill, the sheet opened by a long press (the
        /// press, then the sheet) and closed by Done. Once the level is lost, a press or a pill tells nothing.
        /// </summary>
        [Test]
        public void The_screen_s_own_touches_are_told_too_and_once_the_level_is_over_nothing_is()
        {
            ScreenHost host = ShowExample();
            var touches = new List<int>
            {
                TouchesDuring(host, () => Click(simulate, host, host.Play, StyleNames.Booster, 1)),
                TouchesDuring(host, () => Tap(simulate, host, 4)),
                TouchesDuring(host, () => Click(simulate, host, host.Play, StyleNames.Booster, 1)),
                TouchesDuring(host, () => Click(simulate, host, host.Play, StyleNames.Booster, 0)),
                TouchesDuring(host, () => Tap(simulate, host, 4)),
                TouchesDuring(host, () => Click(simulate, host, host.Play, StyleNames.Booster, 0)),
                TouchesDuring(host, () => Click(simulate, host, host.Play, StyleNames.Pill, 0)),
                TouchesDuring(host, () => Hold(simulate, host, 3)),
                TouchesDuring(host, () => Click(simulate, host, Plates(host.Play, StyleNames.Sheet)[0], StyleNames.ToneAccent)),
            };
            SlideAll(simulate, host, FailingLine);
            touches.Add(TouchesDuring(host, () => Tap(simulate, host, 6)));
            touches.Add(TouchesDuring(host, () => Click(simulate, host, host.Play, StyleNames.Pill, 0)));

            Assert.That(
                touches,
                Is.EqualTo(new[] { 1, 1, 1, 1, 1, 1, 1, 2, 1, 0, 0 }),
                "the touches told: Mark on, a press on the open 4, Mark off, picking on, a press on the open 4, picking off, the red pill, "
                + "a long press on 3 that opens the sheet, Done; then, once the level is lost, a press on 6 and the red pill");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "the premise: whether the fail card shows");
        }

        [Test]
        public void The_top_bar_s_Rules_plate_shows_the_rules_and_the_host_tells_the_level_covered_then_uncovered_by_Back()
        {
            ScreenHost host = ShowExample();
            Slide(simulate, host, 0);
            var told = new List<bool>();
            host.PlayCovered += covered => told.Add(covered);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 1);
            bool rules = Shows(host, StyleNames.Rules);
            List<bool> toldOnOpening = told.ToList();
            Click(simulate, host, host.Q(className: StyleNames.Rules), StyleNames.Press4);

            Assert.That(rules, Is.True, "whether the rules showed after the top bar's Rules");
            Assert.That(toldOnOpening, Is.EqualTo(new[] { true }), "what the host told as the rules opened: the level covered");
            Assert.That(told, Is.EqualTo(new[] { true, false }), "what the host told after Back: the level uncovered");
            Assert.That(Shows(host, StyleNames.Rules), Is.False, "whether the rules show after Back");
            Assert.That(Tiles(host), Has.No.Member(0), "the pieces after Back: piece 0 is still out");
        }

        [Test]
        public void The_top_bar_s_Rules_lets_go_of_a_press_another_finger_holds_which_opens_no_mark_sheet_under_the_rules()
        {
            ScreenHost host = ShowExample();
            host.Play.Scene.ScriptDown(new PieceId(3));

            Click(simulate, host, TopBar(host), StyleNames.Press4, 1);
            for (int step = 0; step < 12; step++)
            {
                simulate.FrameUpdate(0.05);
            }

            host.Play.Scene.ScriptUp();
            Settle(simulate, host);
            bool rules = Shows(host, StyleNames.Rules);
            Click(simulate, host, host.Q(className: StyleNames.Rules), StyleNames.Press4);

            Assert.That(rules, Is.True, "whether the rules showed after the top bar's Rules");
            Assert.That(Shows(host.Play, StyleNames.Sheet), Is.False, "whether the held piece's long press opened the mark sheet, seen after Back");
        }

        [Test]
        public void The_top_bar_s_Rules_lets_go_of_a_slide_another_finger_holds_which_makes_no_move()
        {
            ScreenHost host = ShowExample();
            GameSession session = Session(host);
            host.Play.Scene.ScriptArm(new PieceId(0));

            Click(simulate, host, TopBar(host), StyleNames.Press4, 1);
            host.Play.Scene.ScriptUp();
            Settle(simulate, host);

            Assert.That(Shows(host, StyleNames.Rules), Is.True, "whether the rules show");
            Assert.That(session.MovesMade.Value, Is.EqualTo(0), "the moves made once the held slide was let go under the rules");
        }

        /// <summary>The touches the play screen tells while the action runs.</summary>
        private static int TouchesDuring(ScreenHost host, Action action)
        {
            int touches = 0;
            void Count() => touches++;
            host.Play.PlayTouched += Count;
            try
            {
                action();
            }
            finally
            {
                host.Play.PlayTouched -= Count;
            }

            return touches;
        }

        /// <summary>A cancel of the mouse's pointer, the one the panel simulator presses.</summary>
        private static PointerCancelEvent MouseCancel(Vector2 at) =>
            PointerCancelEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = at, button = 0 });

        /// <summary>A cancel of a touch's pointer, another finger than the mouse's.</summary>
        private static PointerCancelEvent TouchCancel(Vector2 at) =>
            PointerCancelEvent.GetPooled(new Touch { fingerId = 3, position = at, phase = TouchPhase.Canceled, type = TouchType.Direct, pressure = 1f, maximumPossiblePressure = 1f });

        /// <summary>Sends the cancel to the piece, and lets it go back to its pool.</summary>
        private static void Cancel(VisualElement piece, PointerCancelEvent cancel)
        {
            using (cancel)
            {
                piece.SendEvent(cancel);
            }
        }

        private static GameSession Session(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Playing playing ? playing.Session : throw new AssertionException("No level is in play.");

        private static VisualElement TopBar(ScreenHost host) => host.Play.Q(className: StyleNames.TopBar) ?? throw new AssertionException("The play screen has no top bar.");

        private ScreenHost ShowExample()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(0);
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }
    }
}
