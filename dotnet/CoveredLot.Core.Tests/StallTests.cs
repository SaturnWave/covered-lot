using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Stalls (P12 item 8; shared-design.md §5: idle over 20 s with legal moves left): an attempt in play left untouched
    /// for more than 20 s of play time is stalled; a tap, a bump, a pencil mark and the Insight each touch the level,
    /// changed or not, and so does any other touch the view tells, while a carried Insight does not; a sheet over the
    /// board keeps its time out of the idle time; a level over never stalls; and the watch tells each idle spell once.
    /// </summary>
    public sealed class StallTests
    {
        [Fact]
        public void An_attempt_left_untouched_for_over_20_seconds_of_play_is_stalled()
        {
            var clock = new ManualClock(5_000);
            var session = new GameSession(Plain(), clock, ended: _ => { });

            clock.Ms = 25_000;
            bool atTwenty = session.IsStalled;
            clock.Ms = 25_001;

            Assert.Equal(20_000L, GameSession.StallAfterMs);
            Assert.False(atTwenty);
            Assert.True(session.IsStalled);
            Assert.Equal(new ElapsedMs(5_000), session.LastTouch);
        }

        [Fact]
        public void A_move_a_bump_a_pencil_mark_and_the_insight_each_touch_the_level_changed_or_not()
        {
            CatalogueEntry entry = Plain();
            var clock = new ManualClock(0);
            var session = new GameSession(entry, clock, ended: _ => { });
            Vehicle first = entry.Level.Vehicles[0];

            clock.Ms = 30_000;
            _ = session.Tap(BlockedAtStart(entry));
            Assert.Equal(new ElapsedMs(30_000), session.LastTouch);
            Assert.False(session.IsStalled);

            clock.Ms = 60_000;
            Assert.False(session.ToggleMark(first.Id, first.Colour));
            Assert.Equal(new ElapsedMs(60_000), session.LastTouch);

            clock.Ms = 90_000;
            Assert.False(session.UseInsight(first.Id));
            Assert.Equal(new ElapsedMs(90_000), session.LastTouch);

            clock.Ms = 120_000;
            _ = session.Tap(ParPathOf(entry)[0].Piece);
            Assert.Equal(new ElapsedMs(120_000), session.LastTouch);
        }

        [Fact]
        public void Any_other_touch_the_view_tells_keeps_the_player_from_a_stall()
        {
            var clock = new ManualClock(0);
            var session = new GameSession(Plain(), clock, ended: _ => { });

            clock.Ms = 15_000;
            session.Touched();
            clock.Ms = 30_000;
            bool stalledAfterTheTouch = session.IsStalled;
            clock.Ms = 35_001;
            bool stalledLater = session.IsStalled;
            _ = session.Tap(ParPathOf(session.Entry)[0].Piece);

            Assert.Equal(new ElapsedMs(35_001), session.LastTouch);
            Assert.False(stalledAfterTheTouch);
            Assert.True(stalledLater);
            Assert.Equal(new ElapsedMs(35_001), session.Record.TryGet(out ActionRecord<Exit>? record) ? record.Actions[0].SincePrevious : default);
        }

        [Fact]
        public void A_sheet_over_the_board_keeps_its_time_out_of_the_idle_time()
        {
            long steady = 0;
            var clock = new FrontPlayClock(() => steady);
            var session = new GameSession(Plain(), clock, ended: _ => { });

            steady = 10_000;
            clock.BoardCovered(true);
            steady = 70_000;
            bool stalledUnderTheSheet = session.IsStalled;
            clock.BoardCovered(false);
            steady = 80_000;
            bool stalledAtTwentyAfter = session.IsStalled;
            steady = 80_001;

            Assert.False(stalledUnderTheSheet);
            Assert.False(stalledAtTwentyAfter);
            Assert.True(session.IsStalled);
        }

        [Fact]
        public void A_carried_insight_is_no_touch()
        {
            CatalogueEntry covered = ShippedCatalogue.Listed().First(level => level.Entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered)).Entry;
            var clock = new ManualClock(1_000);
            var session = new GameSession(covered, clock, ended: _ => { });

            clock.Ms = 40_000;
            Assert.True(session.CarryInsight(covered.Level.Vehicles.First(vehicle => vehicle.StartsCovered).Id));

            Assert.Equal(new ElapsedMs(1_000), session.LastTouch);
            Assert.True(session.IsStalled);
        }

        [Fact]
        public void A_won_level_is_never_stalled()
        {
            CatalogueEntry entry = Plain();
            var clock = new ManualClock(0);
            var session = new GameSession(entry, clock, ended: _ => { });
            foreach (Exit exit in ParPathOf(entry))
            {
                _ = session.Tap(exit.Piece);
            }

            clock.Ms = 100_000;

            Assert.Equal(new Outcome.Won(), session.Outcome);
            Assert.False(session.IsStalled);
        }

        [Fact]
        public void The_watch_tells_each_idle_spell_once_and_each_session_apart()
        {
            CatalogueEntry entry = Plain();
            var clock = new ManualClock(0);
            var session = new GameSession(entry, clock, ended: _ => { });
            var other = new GameSession(entry, clock, ended: _ => { });
            var watch = new StallWatch();

            bool beforeTheTime = watch.IsUntold(session);
            clock.Ms = 20_001;
            bool atTheTime = watch.IsUntold(session);
            watch.Told(session);
            clock.Ms = 90_000;
            bool longAfter = watch.IsUntold(session);
            bool otherSession = watch.IsUntold(other);
            _ = session.Tap(BlockedAtStart(entry));
            bool justTouched = watch.IsUntold(session);
            clock.Ms = 110_001;
            bool idleAgain = watch.IsUntold(session);

            Assert.Equal(new[] { false, true, false, true, false, true }, new[] { beforeTheTime, atTheTime, longAfter, otherSession, justTouched, idleAgain });
        }

        /// <summary>The first plain level of the shipped catalogue.</summary>
        private static CatalogueEntry Plain() =>
            ShippedCatalogue.Listed().First(level => !level.Entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered)).Entry;

        /// <summary>A vehicle of the level that something blocks at the start: a tap on it bumps.</summary>
        private static PieceId BlockedAtStart(CatalogueEntry entry) =>
            entry.Level.Vehicles.Select(vehicle => vehicle.Id).First(piece => new GameSession(entry).Tap(piece) is TapFeedback.Bumped);

        private static ReadOnlyArray<Exit> ParPathOf(CatalogueEntry entry) =>
            LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("No par path.");
    }
}
