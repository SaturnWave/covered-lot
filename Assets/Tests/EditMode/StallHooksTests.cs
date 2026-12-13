using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore.Records;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The stall clock's hooks on the design's screens (P12 item 8), for the owner of form A, in a 360 x 800 panel with the
    /// game's theme, on a play clock whose steady clock the tests set by hand. A touch the play screen tells while a level
    /// is in play touches its session: Mark switched on, a press on a piece that sends nothing out. The Rules view over a
    /// level in play holds the play clock while it is open and touches the session as it opens (its closing's touch lands
    /// on the same play time); the rules opened from the level list hold nothing.
    /// </summary>
    [HostileCulture]
    public sealed class StallHooksTests : UITestFixture
    {
        private static readonly Vector2 PhonePanel = new(360, 800);
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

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
        public void A_touch_the_play_screen_tells_touches_the_session_in_play()
        {
            ScreenHost host = Show(playing: true);

            _steadyMs = 3_000;
            Click(simulate, host, host.Play, StyleNames.Booster, 1);
            ElapsedMs afterMark = Session(host).LastTouch;
            _steadyMs = 8_000;
            Tap(simulate, host, 4);

            Assert.That(afterMark, Is.EqualTo(new ElapsedMs(3_000)), "the last touch once Mark was switched on");
            Assert.That(Session(host).LastTouch, Is.EqualTo(new ElapsedMs(8_000)), "the last touch after a press on the open 4, which Mark cannot take");
            Assert.That(Session(host).MovesMade.Value, Is.EqualTo(0), "the premise: no piece went out");
        }

        [Test]
        public void The_rules_over_a_level_in_play_hold_the_play_clock_while_open_and_touch_the_session()
        {
            ScreenHost host = Show(playing: true, out FrontPlayClock clock);

            _steadyMs = 2_000;
            Click(simulate, host, TopBar(host), StyleNames.Press4, 1);
            ElapsedMs touchedAtOpening = Session(host).LastTouch;
            _steadyMs = 9_000;
            ElapsedMs whileOpen = clock.Elapsed;
            Click(simulate, host, host.Q(className: StyleNames.Rules) ?? throw new AssertionException("The rules do not show."), StyleNames.Press4);
            _steadyMs = 10_000;

            Assert.That(touchedAtOpening, Is.EqualTo(new ElapsedMs(2_000)), "the last touch as the rules opened");
            Assert.That(whileOpen, Is.EqualTo(new ElapsedMs(2_000)), "the play time while the rules covered the level");
            Assert.That(clock.Elapsed, Is.EqualTo(new ElapsedMs(3_000)), "the play time a second after Back");
            Assert.That(Session(host).LastTouch, Is.EqualTo(new ElapsedMs(2_000)), "the last touch after Back, on the play time that stood still");
        }

        [Test]
        public void The_rules_opened_from_the_level_list_hold_no_clock()
        {
            ScreenHost host = Show(playing: false, out FrontPlayClock clock);

            host.ScriptShowRules();
            _steadyMs = 5_000;

            Assert.That(host.Navigator.Screen, Is.InstanceOf<AppScreen.LevelList>(), "the premise: the screen under the rules");
            Assert.That(clock.Elapsed, Is.EqualTo(new ElapsedMs(5_000)), "the play time while the rules are open over the list");
        }

        private static GameSession Session(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Playing playing ? playing.Session : throw new AssertionException("No level is in play.");

        private static VisualElement TopBar(ScreenHost host) => host.Play.Q(className: StyleNames.TopBar) ?? throw new AssertionException("The play screen has no top bar.");

        private ScreenHost Show(bool playing) => Show(playing, out _);

        /// <summary>
        /// The owner's screens of form A over a play clock on the test's steady clock, with the stall hooks connected as
        /// GameRoot connects them: on the Example in play, or on the level list, which their home's LEVELS shows (Q179).
        /// </summary>
        private ScreenHost Show(bool playing, out FrontPlayClock clock)
        {
            var playClock = new FrontPlayClock(() => _steadyMs);
            var navigator = new Navigator(
                new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A))),
                form => LevelCatalogue.Load(new ResourcesLevelTexts(), form),
                TestOwner,
                playClock,
                NoAttemptLog.Instance);
            if (playing)
            {
                navigator.Open(0);
            }
            else
            {
                navigator.ShowLevelList();
            }

            var host = new ScreenHost(navigator, BuildKind.Development);
            StallHooks.Connect(host, playClock);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            clock = playClock;
            return host;
        }
    }
}
