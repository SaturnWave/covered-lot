using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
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
    /// The debug overlay (P12 item 10), which only development builds show, built as the development line is (Q128), in a
    /// 360 x 800 panel with the game's theme: while a level is in play, its line of the level's grade, PeakPar and slack
    /// stands above the development line, which keeps its place at the foot, inside the panel, and the list shows none.
    /// When the level fails, the reading of the fail, the near miss, the rewind reach and the fail cause as the engine
    /// reads them, comes in at a frame once it is done on the worker, and goes as the fail does, the reader telling both
    /// changes itself. A reading done after its fail has gone leaves the next fail's reading; a broken one shows nothing
    /// and rethrows its exception, once, before the overlay is written again; and a fail with no attempt to read rethrows
    /// why. The rules over a level take its lines away until Back. The captures run's screens and a release build make no
    /// overlay.
    /// </summary>
    [HostileCulture]
    public sealed class DevOverlayScreenTests : UITestFixture
    {
        /// <summary>The most frames a test waits for the worker, five milliseconds apart.</summary>
        private const int MostFrames = 400;

        private static readonly Vector2 PhonePanel = new(360, 800);

        /// <summary>
        /// A losing order of Level 1 (the warm-up's first, the same in both forms; five bays): the blue 0, the reds 5 and 6,
        /// the yellow 8, then the yellow 3, which the two before it have freed, fill the five bays with no three of a colour.
        /// </summary>
        private static readonly int[] LevelOneLosingOrder = { 0, 5, 6, 8, 3 };

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void A_level_in_play_shows_its_line_above_the_development_line_and_the_list_shows_none()
        {
            var navigator = new Navigator(Catalogue());
            ScreenHost host = Shown(navigator, BuildKind.Development);
            List<string> onTheList = Texts(host, StyleNames.DevOverlayLine);
            Rect lineOnTheList = OnlyShown(host, StyleNames.DevLine).worldBound;

            navigator.Open(1);
            host.Repaint();
            Settle(simulate, host);
            Rect overlay = OnlyShown(host, StyleNames.DevOverlayLine).worldBound;
            Rect line = OnlyShown(host, StyleNames.DevLine).worldBound;

            Assert.That(onTheList, Is.Empty, "the overlay's lines on the list");
            Assert.That(Texts(host, StyleNames.DevOverlayLine), Is.EqualTo(Unread(navigator)), "the overlay's lines in Level 1");
            Assert.That(overlay.yMin, Is.GreaterThanOrEqualTo(0f), "the overlay's top");
            Assert.That(overlay.yMax, Is.LessThanOrEqualTo(line.yMin + 0.5f), "the overlay's foot against the development line's top");
            Assert.That(line.yMax, Is.InRange(PhonePanel.y - 10f, PhonePanel.y + 0.5f), "the development line's foot against the panel's");
            Assert.That(line.yMax, Is.EqualTo(lineOnTheList.yMax).Within(0.5f), "the development line's foot in play against the list's");
            Assert.That(line.xMin, Is.EqualTo(lineOnTheList.xMin).Within(0.5f), "the development line's left side in play against the list's");
        }

        [Test]
        public void A_fail_s_reading_comes_in_once_it_is_done_and_goes_with_the_fail()
        {
            var navigator = new Navigator(Catalogue());
            navigator.Open(1);
            ScreenHost host = Shown(navigator, BuildKind.Development);
            SlideAll(simulate, host, LevelOneLosingOrder);
            GameSession failed = Playing(navigator).Session;
            List<string> unread = Unread(navigator);
            List<string> atTheFail = Texts(host, StyleNames.DevOverlayLine);

            for (int frame = 0; frame < MostFrames && Texts(host, StyleNames.DevOverlayLine).Count == unread.Count; frame++)
            {
                Thread.Sleep(5);
                host.EachFrame();
            }

            List<string> read = Texts(host, StyleNames.DevOverlayLine);
            FailReading expected = (failed.FailToAnalyse().TryGet(out FailedAttempt? attempt) ? attempt : throw new AssertionException("Level 1 was not lost.")).Read();
            ClickReading(simulate, host, host.Play, "RETRY");
            host.EachFrame();

            Assert.That(navigator.FailShown.HasValue, Is.False, "the premise: RETRY took the fail away");
            Assert.That(atTheFail, Is.EqualTo(unread), "the overlay's lines as the fail shows, before a frame");
            Assert.That(read, Is.EqualTo(Copy.DevOverlay(failed.Entry, Option.Some(expected)).ToList()), "the overlay's lines once the reading is in");
            Assert.That(Texts(host, StyleNames.DevOverlayLine), Is.EqualTo(unread), "the overlay's lines after RETRY");
        }

        [Test]
        public void The_rules_over_a_level_take_the_overlay_s_lines_away_until_Back()
        {
            var navigator = new Navigator(Catalogue());
            navigator.Open(1);
            ScreenHost host = Shown(navigator, BuildKind.Development);
            SlideAll(simulate, host, LevelOneLosingOrder);
            List<string> unread = Unread(navigator);
            for (int frame = 0; frame < MostFrames && Texts(host, StyleNames.DevOverlayLine).Count == unread.Count; frame++)
            {
                Thread.Sleep(5);
                host.EachFrame();
            }

            List<string> read = Texts(host, StyleNames.DevOverlayLine);
            host.ScriptShowRules();
            Settle(simulate, host);
            bool rules = Shows(host, StyleNames.Rules);
            List<string> overTheRules = Texts(host, StyleNames.DevOverlayLine);
            List<string> developmentLines = Texts(host, StyleNames.DevLine);
            host.ScriptHideRules();
            Settle(simulate, host);

            Assert.That(read, Has.Count.EqualTo(unread.Count + 2), "the premise: the fail's reading came in");
            Assert.That(rules, Is.True, "the premise: whether the rules showed");
            Assert.That(overTheRules, Is.Empty, "the overlay's lines over the rules");
            Assert.That(developmentLines, Has.Count.EqualTo(1), "the development lines over the rules");
            Assert.That(Texts(host, StyleNames.DevOverlayLine), Is.EqualTo(read), "the overlay's lines after Back");
        }

        [Test]
        public void The_reader_tells_its_reading_coming_in_and_going_with_its_fail()
        {
            var navigator = new Navigator(Catalogue());
            navigator.Open(1);
            ScreenHost host = Shown(navigator, BuildKind.Release);
            int changes = 0;
            DevFailReader reader = Reader(navigator, failed => Task.FromResult(failed.Read()), () => changes++);

            SlideAll(simulate, host, LevelOneLosingOrder);
            reader.EachFrame();
            bool readAtTheFail = reader.Reading.HasValue;
            int changesAtTheFail = changes;
            ClickReading(simulate, host, host.Play, "RETRY");
            reader.EachFrame();

            Assert.That(navigator.FailShown.HasValue, Is.False, "the premise: RETRY took the fail away");
            Assert.That(readAtTheFail, Is.True, "whether the reading shows once it is done");
            Assert.That(changesAtTheFail, Is.EqualTo(1), "the changes told as the reading came in");
            Assert.That(reader.Reading.HasValue, Is.False, "whether the reading shows once its fail has gone");
            Assert.That(changes, Is.EqualTo(2), "the changes told once its fail has gone");
        }

        [Test]
        public void A_reading_done_after_its_fail_has_gone_leaves_the_next_fail_s_reading()
        {
            var navigator = new Navigator(Catalogue());
            navigator.Open(1);
            ScreenHost host = Shown(navigator, BuildKind.Release);
            var first = new TaskCompletionSource<FailReading>();
            var begun = new List<FailedAttempt>();
            int changes = 0;
            DevFailReader reader = Reader(
                navigator,
                failed =>
                {
                    begun.Add(failed);
                    return begun.Count == 1 ? first.Task : Task.FromResult(failed.Read());
                },
                () => changes++);

            SlideAll(simulate, host, LevelOneLosingOrder);
            reader.EachFrame();
            ClickReading(simulate, host, host.Play, "RETRY");
            reader.EachFrame();
            SlideAll(simulate, host, LevelOneLosingOrder);
            reader.EachFrame();
            FailReading? second = reader.Reading.TryGet(out FailReading? read) ? read : null;
            int changesAtTheSecond = changes;
            first.SetResult(begun[0].Read());
            reader.EachFrame();

            Assert.That(second, Is.Not.Null, "the premise: the second fail's reading came in");
            Assert.That(changesAtTheSecond, Is.EqualTo(1), "the changes told by the second fail's reading");
            Assert.That(reader.Reading.TryGet(out FailReading? last) ? last : null, Is.SameAs(second), "the reading once the first fail's is done too");
            Assert.That(changes, Is.EqualTo(1), "the changes told in all");
            Assert.That(begun.Count, Is.EqualTo(2), "the readings begun");
            Assert.That(reader.IsReading, Is.False, "whether a reading is still to come in");
        }

        [Test]
        public void A_broken_reading_shows_nothing_and_rethrows_its_exception_once()
        {
            var navigator = new Navigator(Catalogue());
            navigator.Open(1);
            ScreenHost host = Shown(navigator, BuildKind.Release);
            int changes = 0;
            Func<FailReading> broken = () => throw new InvalidOperationException("The reading broke.");
            DevFailReader reader = Reader(navigator, _ => Task.Run(broken), () => changes++);
            var thrown = new List<string>();
            SlideAll(simulate, host, LevelOneLosingOrder);

            for (int frame = 0; frame < MostFrames && thrown.Count == 0; frame++)
            {
                Thread.Sleep(5);
                thrown.AddRange(FrameThrows(reader));
            }

            thrown.AddRange(FrameThrows(reader));

            Assert.That(thrown, Is.EqualTo(new[] { "The reading broke." }), "the exceptions rethrown");
            Assert.That(reader.Reading.HasValue, Is.False, "whether a reading shows");
            Assert.That(reader.IsReading, Is.False, "whether a reading is still to come in");
            Assert.That(changes, Is.Zero, "the changes told");
        }

        [Test]
        public void A_broken_reading_is_rethrown_before_the_overlay_is_written_again()
        {
            var navigator = new Navigator(Catalogue());
            navigator.Open(1);
            ScreenHost host = Shown(navigator, BuildKind.Release);
            var first = new TaskCompletionSource<FailReading>();
            int begun = 0;
            int changes = 0;
            DevFailReader reader = Reader(
                navigator,
                failed => ++begun == 1 ? first.Task : Task.FromResult(failed.Read()),
                () =>
                {
                    if (++changes == 2)
                    {
                        throw new InvalidOperationException("The overlay broke.");
                    }
                });
            var thrown = new List<string>();

            SlideAll(simulate, host, LevelOneLosingOrder);
            reader.EachFrame();
            ClickReading(simulate, host, host.Play, "RETRY");
            reader.EachFrame();
            SlideAll(simulate, host, LevelOneLosingOrder);
            reader.EachFrame();
            bool secondRead = reader.Reading.HasValue;
            ClickReading(simulate, host, host.Play, "RETRY");
            first.SetException(new InvalidOperationException("The reading broke."));
            for (int frame = 0; frame < 3; frame++)
            {
                thrown.AddRange(FrameThrows(reader));
            }

            Assert.That(secondRead, Is.True, "the premise: the second fail's reading came in");
            Assert.That(thrown, Is.EqualTo(new[] { "The reading broke.", "The overlay broke." }), "the exceptions rethrown, in order");
            Assert.That(changes, Is.EqualTo(2), "the changes told");
        }

        [Test]
        public void A_fail_with_no_attempt_to_read_rethrows_why_once_and_shows_nothing()
        {
            var navigator = new Navigator(Catalogue());
            navigator.Open(1);
            ScreenHost host = Shown(navigator, BuildKind.Release);
            int begun = 0;
            int changes = 0;
            var reader = new DevFailReader(
                navigator,
                _ => Option.None<FailedAttempt>(),
                failed =>
                {
                    begun++;
                    return Task.FromResult(failed.Read());
                },
                () => changes++);
            var thrown = new List<string>();

            SlideAll(simulate, host, LevelOneLosingOrder);
            thrown.AddRange(FrameThrows(reader));
            thrown.AddRange(FrameThrows(reader));

            Assert.That(navigator.FailShown.HasValue, Is.True, "the premise: the fail shows its choices");
            Assert.That(thrown, Is.EqualTo(new[] { "The fail on screen has no failed attempt to read." }), "the exceptions rethrown");
            Assert.That(begun, Is.Zero, "the readings begun");
            Assert.That(reader.Reading.HasValue, Is.False, "whether a reading shows");
            Assert.That(reader.IsReading, Is.False, "whether a reading is still to come in");
            Assert.That(changes, Is.Zero, "the changes told");
        }

        [Test]
        public void The_captures_run_s_screens_show_the_development_line_and_no_overlay_line()
        {
            var navigator = new Navigator(Catalogue());
            ScreenHost host = Shown(ScreenHost.ForCaptures(navigator));
            navigator.Open(1);
            host.Repaint();
            Settle(simulate, host);
            List<string> inPlay = Texts(host, StyleNames.DevOverlayLine);
            SlideAll(simulate, host, LevelOneLosingOrder);
            host.EachFrame();

            Assert.That(navigator.FailShown.HasValue, Is.True, "the premise: the fail shows its choices");
            Assert.That(Texts(host, StyleNames.DevLine).Count, Is.EqualTo(1), "the development lines shown");
            Assert.That(inPlay, Is.Empty, "the overlay's lines in play");
            Assert.That(host.Query(className: StyleNames.DevOverlayLine).ToList(), Is.Empty, "the overlay's lines made at the fail");
        }

        [Test]
        public void A_release_build_makes_no_overlay_line_over_a_fail()
        {
            var navigator = new Navigator(Catalogue());
            navigator.Open(1);
            ScreenHost host = Shown(navigator, BuildKind.Release);
            SlideAll(simulate, host, LevelOneLosingOrder);
            host.EachFrame();

            Assert.That(navigator.FailShown.HasValue, Is.True, "the premise: the fail shows its choices");
            Assert.That(host.Query(className: StyleNames.DevOverlayLine).ToList(), Is.Empty, "the overlay's lines made");
        }

        /// <summary>Form A's shipped catalogue.</summary>
        private static CatalogueResult Catalogue() => LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A);

        private static AppScreen.Playing Playing(Navigator navigator) =>
            navigator.Screen as AppScreen.Playing ?? throw new AssertionException("No level is in play.");

        /// <summary>The overlay's lines for the level in play with no reading of a fail: its line alone.</summary>
        private static List<string> Unread(Navigator navigator) => Copy.DevOverlay(Playing(navigator).Session.Entry, Option.None<FailReading>()).ToList();

        /// <summary>
        /// A reader of the fails of the level in play, each the attempt the game's fail analysis takes, whose readings
        /// <paramref name="start"/> starts.
        /// </summary>
        private static DevFailReader Reader(Navigator navigator, Func<FailedAttempt, Task<FailReading>> start, Action changed) =>
            new(navigator, session => session.FailToAnalyse(), start, changed);

        /// <summary>The one shown element of the class.</summary>
        private static VisualElement OnlyShown(VisualElement within, string className)
        {
            List<VisualElement> shown = within.Query(className: className).ToList().Where(ShownElements.IsShown).ToList();
            Assert.That(shown.Count, Is.EqualTo(1), "the elements shown with the class " + className);
            return shown[0];
        }

        /// <summary>The message of the exception the reader's frame rethrows; none when it throws none.</summary>
        private static IEnumerable<string> FrameThrows(DevFailReader reader)
        {
            try
            {
                reader.EachFrame();
            }
            catch (InvalidOperationException broken)
            {
                return new[] { broken.Message };
            }

            return Array.Empty<string>();
        }

        private ScreenHost Shown(Navigator navigator, BuildKind build) => Shown(new ScreenHost(navigator, build));

        private ScreenHost Shown(ScreenHost host)
        {
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }
    }
}
