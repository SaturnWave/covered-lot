using System.Collections.Generic;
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
    /// Giving a level up (P12 item 6, shared §2): the session concedes in play or on a fail, and the attempt ends. The record
    /// keeps the concede, with the play time since the action before it; the play time stops at a concede in play, or stays
    /// at the tap that failed the level; the outcome reads as it was, and the session tells no end of its own. The engine
    /// and the session then refuse every action and mark, and the level is never stalled. A level given up on its fail is
    /// analysed as it failed, at the count of actions that lost it, and one that fails again after a rewind at its own
    /// count; one given up in play has no fail to analyse. A won level, or one already given up, refuses the concede.
    /// </summary>
    public sealed class SessionConcedeTests
    {
        /// <summary>A losing order of form A's Level 1: the blue 0, the reds 5 and 6, the yellow 8, then the yellow 3 fill the bays.</summary>
        private static readonly byte[] LevelOneLosingOrder = { 0, 5, 6, 8, 3 };

        /// <summary>The Example's covered blue vehicle, which the Insight shows and a pencil mark goes on while it is in play.</summary>
        private static readonly PieceId CoveredBlue = new(3);

        /// <summary>The Example's open blue vehicle.</summary>
        private static readonly PieceId OpenBlue = new(0);

        private static readonly ColourId Red = new(1);

        [Fact]
        public void Given_up_in_play_the_attempt_ends_where_it_stands_and_the_record_keeps_the_concede_with_its_time()
        {
            var clock = new ManualClock(1_000);
            var ends = new List<Outcome>();
            var session = new GameSession(ShippedCatalogue.Entries()[1], clock, ended: ends.Add);
            clock.Ms = 4_000;
            _ = session.Tap(new PieceId(LevelOneLosingOrder[0]));
            clock.Ms = 10_000;

            bool givenUp = session.Concede();
            clock.Ms = 15_000;

            Assert.True(givenUp);
            Assert.True(session.Conceded);
            Assert.Equal(new Outcome.InPlay(), session.Outcome);
            Assert.Empty(ends);
            Assert.Equal(1, session.MovesMade.Value);
            Assert.Equal(9_000, session.PlayTime.Value);
            var concede = Assert.IsType<RecordAction<Exit>.Concede>(LastAction(session));
            Assert.Equal(6_000, concede.SincePrevious.Value);
            Assert.Equal(2, Record(session).Actions.Count);
            Assert.False(session.FailToAnalyse().HasValue);
        }

        [Fact]
        public void Given_up_the_level_refuses_every_action_and_mark_and_is_never_stalled()
        {
            var clock = new ManualClock(0);
            var givenUp = new GameSession(ShippedCatalogue.Example(), clock, ended: _ => { });
            var inPlay = new GameSession(ShippedCatalogue.Example(), clock, ended: _ => { });
            _ = givenUp.Concede();
            clock.Ms = GameSession.StallAfterMs + 1_000;

            bool stalledInPlay = inPlay.IsStalled;
            bool stalledGivenUp = givenUp.IsStalled;

            Assert.True(stalledInPlay, "the premise: a level in play left untouched that long is stalled");
            Assert.False(stalledGivenUp);
            Assert.True(inPlay.ToggleMark(CoveredBlue, Red), "the premise: a mark goes on the cover in play");
            Assert.True(inPlay.UseInsight(CoveredBlue), "the premise: the Insight shows the cover in play");
            Assert.False(givenUp.ToggleMark(CoveredBlue, Red));
            Assert.False(givenUp.UseInsight(CoveredBlue));
            var tap = Assert.IsType<TapFeedback.Ignored>(givenUp.Tap(OpenBlue));
            Assert.Equal(IgnoredTap.LevelOver, tap.Reason);
            Assert.Equal(0, givenUp.MovesMade.Value);
            Assert.False(givenUp.TakeSpare());
            Assert.False(givenUp.Rewind(new MoveCount(1)));
            Assert.False(givenUp.Concede());
            Assert.True(givenUp.MarksOn(CoveredBlue).IsEmpty);
        }

        [Fact]
        public void Given_up_on_its_fail_the_level_keeps_the_play_time_of_its_fail_and_is_analysed_as_it_failed()
        {
            var clock = new ManualClock(1_000);
            GameSession session = FailedLevelOne(clock, tapAt: 6_000);
            int lostAt = Taken(session.FailToAnalyse()).ActionCount;
            clock.Ms = 9_000;

            bool givenUp = session.Concede();
            clock.Ms = 12_000;

            Assert.True(givenUp);
            Assert.IsType<Outcome.Failed>(session.Outcome);
            Assert.Equal(5_000, session.PlayTime.Value);
            var concede = Assert.IsType<RecordAction<Exit>.Concede>(LastAction(session));
            Assert.Equal(3_000, concede.SincePrevious.Value);
            Assert.Equal(LevelOneLosingOrder.Length, lostAt);
            FailedAttempt failed = Taken(session.FailToAnalyse());
            Assert.Equal(lostAt, failed.ActionCount);
            Assert.Same(session.Entry.Level, failed.Level);
            Assert.False(session.TakeSpare());
            Assert.False(session.Rewind(new MoveCount(1)));
        }

        [Fact]
        public void A_fail_after_a_rewind_is_analysed_at_its_own_count_of_actions()
        {
            GameSession session = FailedLevelOne(new ManualClock(0));
            int first = Taken(session.FailToAnalyse()).ActionCount;
            _ = session.Rewind(new MoveCount(1));
            bool inPlayHasAFail = session.FailToAnalyse().HasValue;

            _ = session.Tap(new PieceId(LevelOneLosingOrder[LevelOneLosingOrder.Length - 1]));

            Assert.Equal(LevelOneLosingOrder.Length, first);
            Assert.False(inPlayHasAFail);
            Assert.IsType<Outcome.Failed>(session.Outcome);
            Assert.Equal(LevelOneLosingOrder.Length + 2, Taken(session.FailToAnalyse()).ActionCount);
            Assert.Equal(Record(session).Actions.Count, Taken(session.FailToAnalyse()).ActionCount);
        }

        [Fact]
        public void A_won_level_or_one_already_given_up_refuses_the_concede()
        {
            CatalogueEntry levelOne = ShippedCatalogue.Entries()[1];
            var won = new GameSession(levelOne);
            PeakParResult.Found found = Assert.IsType<PeakParResult.Found>(LotSolver.PeakPar(levelOne.Level, levelOne.Level.Bays.AsCapacity, new NodeBudget(200_000)));
            foreach (Exit exit in found.Path)
            {
                _ = won.Tap(exit.Piece);
            }

            var givenUp = new GameSession(levelOne);
            bool first = givenUp.Concede();

            Assert.Equal(new Outcome.Won(), won.Outcome);
            Assert.False(won.Concede());
            Assert.False(won.Conceded);
            Assert.DoesNotContain(Record(won).Actions, action => action is RecordAction<Exit>.Concede);
            Assert.True(first);
            Assert.False(givenUp.Concede());
            Assert.IsType<RecordAction<Exit>.Concede>(Assert.Single(Record(givenUp).Actions));
        }

        /// <summary>Form A's Level 1 lost along its losing order on <paramref name="clock"/>, every tap at <paramref name="tapAt"/>.</summary>
        private static GameSession FailedLevelOne(ManualClock clock, long tapAt = 0)
        {
            var session = new GameSession(ShippedCatalogue.Entries()[1], clock, ended: _ => { });
            clock.Ms = tapAt > 0 ? tapAt : clock.Ms;
            foreach (byte piece in LevelOneLosingOrder)
            {
                _ = session.Tap(new PieceId(piece));
            }

            Assert.IsType<Outcome.Failed>(session.Outcome);
            return session;
        }

        private static FailedAttempt Taken(Option<FailedAttempt> fail) =>
            fail.TryGet(out FailedAttempt? taken) ? taken : throw new Xunit.Sdk.XunitException("No fail to analyse.");

        private static RecordAction<Exit> LastAction(GameSession session)
        {
            ReadOnlyArray<RecordAction<Exit>> actions = Record(session).Actions;
            return actions[actions.Count - 1];
        }

        private static ActionRecord<Exit> Record(GameSession session) =>
            session.Record.TryGet(out ActionRecord<Exit>? record) ? record : throw new Xunit.Sdk.XunitException("Form A's Level 1 is listed.");
    }
}
