using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A fail may go on (P12 item 5, shared §2): the session takes the attempt's one spare bay, or rewinds 1 to its limit of
    /// moves, and the level is in play again; the record keeps each, a rewind takes its vehicles off the line but keeps the
    /// attempt's peak, the moves it took back counted, so a win after it earns the stars of that peak (Q123), the play
    /// time leaves out the time on the fail, and the session tells each end again. Neither goes on from a level in play or
    /// won, and the spare is taken once per attempt.
    /// </summary>
    public sealed class SessionContinueTests
    {
        /// <summary>A losing order of form A's Level 1, a plain level with five bays: the blue 0, the reds 5 and 6, the yellow 8, then the yellow 3 fill the bays.</summary>
        private static readonly byte[] LevelOneLosingOrder = { 0, 5, 6, 8, 3 };

        [Fact]
        public void A_fail_goes_on_with_the_spare_once_and_the_record_keeps_it()
        {
            GameSession session = FailedLevelOne(new ManualClock(0), out _);

            bool taken = session.TakeSpare();
            bool again = session.TakeSpare();

            Assert.True(taken);
            Assert.False(again);
            Assert.Equal(new Outcome.InPlay(), session.Outcome);
            Assert.True(session.SpareUsed);
            Assert.IsType<RecordAction<Exit>.TakeSpare>(LastAction(session));
            Assert.Equal(LevelOneLosingOrder.Length, session.MovesMade.Value);
        }

        [Fact]
        public void A_rewind_goes_back_within_the_limit_and_keeps_the_attempt_s_peak()
        {
            CatalogueEntry levelOne = ShippedCatalogue.Entries()[1];
            var peaks = new System.Collections.Generic.List<Peak>();
            var session = new GameSession(levelOne);
            foreach (byte piece in LevelOneLosingOrder)
            {
                _ = session.Tap(new PieceId(piece));
                peaks.Add(session.Peak);
            }

            MoveCount limit = session.RewindLimit;
            bool tooFar = session.Rewind(new MoveCount(limit.Value + 1));
            bool none = session.Rewind(new MoveCount(0));
            bool back = session.Rewind(new MoveCount(2));

            Assert.Equal(5, limit.Value);
            Assert.False(tooFar);
            Assert.False(none);
            Assert.True(back);
            Assert.Equal(new Outcome.InPlay(), session.Outcome);
            Assert.Equal(3, session.MovesMade.Value);
            Assert.True(peaks[2].Bays.Value < peaks[4].Bays.Value, "the premise: the moves taken back raised the peak");
            Assert.Equal(peaks[4].Bays, session.Peak.Bays);
            Assert.IsType<TapFeedback.None>(session.LastTap);
            var rewind = Assert.IsType<RecordAction<Exit>.Rewind>(LastAction(session));
            Assert.Equal(2, rewind.Moves.Value);
        }

        [Fact]
        public void A_win_after_a_rewind_earns_the_stars_of_the_attempt_s_peak()
        {
            GameSession session = FailedLevelOne(new ManualClock(0), out _);
            Peak atTheFail = session.Peak;
            PeakPar par = session.Entry.PeakPar;

            bool back = session.Rewind(new MoveCount(LevelOneLosingOrder.Length));
            PeakParResult.Found found = Assert.IsType<PeakParResult.Found>(LotSolver.PeakPar(session.Entry.Level, session.Entry.Level.Bays.AsCapacity, new NodeBudget(200_000)));
            foreach (Exit exit in found.Path)
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.True(back);
            Assert.Equal(new Outcome.Won(), session.Outcome);
            Assert.Equal(StarRating.Three, Stars.For(new Peak(found.Peak), par));
            Assert.Equal(atTheFail.Bays, session.Peak.Bays);
            Assert.NotEqual(StarRating.Three, Stars.For(session.Peak, par));
        }

        [Fact]
        public void Neither_goes_on_from_a_level_in_play_or_won()
        {
            CatalogueEntry levelOne = ShippedCatalogue.Entries()[1];
            var session = new GameSession(levelOne);
            bool spareInPlay = session.TakeSpare();
            _ = session.Tap(new PieceId(LevelOneLosingOrder[0]));
            bool rewindInPlay = session.Rewind(new MoveCount(1));
            var won = new GameSession(levelOne);
            PeakParResult.Found found = Assert.IsType<PeakParResult.Found>(LotSolver.PeakPar(levelOne.Level, levelOne.Level.Bays.AsCapacity, new NodeBudget(200_000)));
            foreach (Exit exit in found.Path)
            {
                _ = won.Tap(exit.Piece);
            }

            Assert.False(spareInPlay);
            Assert.False(rewindInPlay);
            Assert.False(won.TakeSpare());
            Assert.False(won.Rewind(new MoveCount(1)));
            Assert.Equal(new Outcome.Won(), won.Outcome);
            Assert.Single(Record(session).Actions);
        }

        [Fact]
        public void The_play_time_leaves_out_the_time_on_a_fail_the_attempt_went_on_from()
        {
            var clock = new ManualClock(1_000);
            GameSession session = FailedLevelOne(clock, out _, tapAt: 6_000);
            clock.Ms = 9_000;
            ElapsedMs onTheFail = session.PlayTime;

            _ = session.TakeSpare();
            clock.Ms = 11_000;

            Assert.Equal(5_000, onTheFail.Value);
            Assert.Equal(7_000, session.PlayTime.Value);
        }

        [Fact]
        public void The_session_tells_each_end_again_after_the_spare()
        {
            GameSession session = FailedLevelOne(new ManualClock(0), out System.Collections.Generic.List<Outcome> ends);
            _ = session.TakeSpare();
            int endsAfterTheFirst = ends.Count;

            // Every pass taps each vehicle still in play; a pass that moves none leaves no legal move, which fails the level.
            for (int pass = 0; pass < 100 && session.Outcome is Outcome.InPlay; pass++)
            {
                foreach (Vehicle vehicle in session.Entry.Level.Vehicles)
                {
                    if (session.Outcome is Outcome.InPlay)
                    {
                        _ = session.Tap(vehicle.Id);
                    }
                }
            }

            Assert.Equal(1, endsAfterTheFirst);
            Assert.Equal(2, ends.Count);
            Assert.Equal(session.Outcome, ends[1]);
        }

        /// <summary>Form A's Level 1 lost along its losing order on <paramref name="clock"/>, every tap at <paramref name="tapAt"/>, telling each end into <paramref name="ends"/>.</summary>
        private static GameSession FailedLevelOne(ManualClock clock, out System.Collections.Generic.List<Outcome> ends, long tapAt = 0)
        {
            var told = new System.Collections.Generic.List<Outcome>();
            ends = told;
            var session = new GameSession(ShippedCatalogue.Entries()[1], clock, ended: outcome => told.Add(outcome));
            clock.Ms = tapAt > 0 ? tapAt : clock.Ms;
            foreach (byte piece in LevelOneLosingOrder)
            {
                _ = session.Tap(new PieceId(piece));
            }

            Assert.IsType<Outcome.Failed>(session.Outcome);
            return session;
        }

        private static RecordAction<Exit> LastAction(GameSession session)
        {
            ReadOnlyArray<RecordAction<Exit>> actions = Record(session).Actions;
            return actions[actions.Count - 1];
        }

        private static ActionRecord<Exit> Record(GameSession session) =>
            session.Record.TryGet(out ActionRecord<Exit>? record) ? record : throw new Xunit.Sdk.XunitException("Form A's Level 1 is listed.");
    }
}
