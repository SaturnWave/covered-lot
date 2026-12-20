using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// An attempt the phone kept and goes on with (the Daily Lot's first try): the session made from it stands where the one
    /// before stood, in its state, peak, moves, record and pencil marks, plays on to the same end, and takes its next
    /// action's time from when it went on. What its level cannot have come to is not gone on with: a move the level does not
    /// allow, an action that is no move, a level already over, marks for another number of vehicles or in a colour the level
    /// has not.
    /// </summary>
    public sealed class ResumedSessionTests
    {
        private static readonly CatalogueEntry Entry = ShippedCatalogue.Listed()
            .First(listed => listed.Entry.Level.Vehicles.Any(vehicle => new GameSession(listed.Entry).IsShownCovered(vehicle.Id))).Entry;

        [Fact]
        public void A_session_goes_on_where_the_kept_attempt_stood()
        {
            var clock = new ManualClock(1_000);
            GameSession before = Session(clock);
            clock.Ms = 4_000;
            LotPlays.PlayTheFirst(3, before);
            Vehicle covered = Entry.Level.Vehicles.First(vehicle => before.IsShownCovered(vehicle.Id));
            Assert.True(before.ToggleMark(covered.Id, Entry.Level.Vehicles[0].Colour));
            var later = new ManualClock(50_000);

            GameSession after = Resumed(before.Kept, later);

            Assert.Equal(before.State, after.State);
            Assert.Equal(before.Peak, after.Peak);
            Assert.Equal(before.MovesMade, after.MovesMade);
            Assert.Equal(RecordOf(before).Actions, RecordOf(after).Actions);
            Assert.Equal(before.MarksOn(covered.Id), after.MarksOn(covered.Id));
            Assert.IsType<Outcome.InPlay>(after.Outcome);
            Assert.IsType<TapFeedback.None>(after.LastTap);
            Assert.Equal(0, after.PlayTime.Value);
        }

        [Fact]
        public void Its_next_action_s_time_counts_from_when_it_went_on_and_the_end_is_told()
        {
            GameSession before = Session(new ManualClock(0));
            LotPlays.PlayTheFirst(2, before);
            var clock = new ManualClock(50_000);
            var ends = new List<Outcome>();
            GameSession after = GameSession.Resumed(Entry, PlayMode.DailyProof, clock, ends.Add, before.Kept).TryGet(out GameSession? made)
                ? made
                : throw new XunitException("The attempt did not go on.");

            clock.Ms = 50_700;
            LotPlays.WinAtPar(after);

            ReadOnlyArray<RecordAction<Exit>> actions = RecordOf(after).Actions;
            Assert.Equal(new ElapsedMs(700), actions[2].SincePrevious);
            Assert.Equal(LotPlays.ParPathOf(Entry.Level).Count, actions.Count);
            Assert.IsType<Outcome.Won>(Assert.Single(ends));
            Assert.Equal(Entry.PeakPar.Bays, after.Peak.Bays);
            Assert.Equal(PlayMode.DailyProof, RecordOf(after).Mode);
        }

        [Fact]
        public void An_attempt_not_begun_goes_on_as_a_new_one()
        {
            GameSession session = Resumed(KeptAttempt.NotBegun(Entry.Level), new ManualClock(0));

            Assert.Equal(0, session.MovesMade.Value);
            Assert.Equal(new GameSession(Entry).State, session.State);
        }

        [Fact]
        public void What_the_level_cannot_have_come_to_is_not_gone_on_with()
        {
            ReadOnlyArray<Exit> path = LotPlays.ParPathOf(Entry.Level);
            ReadOnlyArray<MarkedColours> marks = KeptAttempt.NotBegun(Entry.Level).Marks;
            ColourId notTheirs = Enumerable.Range(ColourId.MinValue, ColourId.MaxValue)
                .Select(value => new ColourId((byte)value))
                .First(colour => Entry.Level.Vehicles.All(vehicle => vehicle.Colour != colour));

            var impossible = new Dictionary<string, KeptAttempt>
            {
                ["a vehicle that left leaves again"] = new(ReadOnlyArray.Of(Move(path[0]), Move(path[0])), marks),
                ["a concede"] = new(ReadOnlyArray.Of(Move(path[0]), new RecordAction<Exit>.Concede(new ElapsedMs(0))), marks),
                ["the whole level"] = new(ReadOnlyArray.CopyOf(path.Select(Move)), marks),
                ["marks for one vehicle fewer"] = new(ReadOnlyArray.Of(Move(path[0])), ReadOnlyArray.CopyOf(marks.Skip(1))),
                ["a mark in a colour the level has not"] = new(ReadOnlyArray.Of(Move(path[0])), ReadOnlyArray.CopyOf(marks.Skip(1).Append(MarkedColours.None.Toggled(notTheirs)))),
            };

            Assert.All(impossible, kept => Assert.False(
                GameSession.Resumed(Entry, PlayMode.DailyProof, new ManualClock(0), _ => { }, kept.Value).HasValue, kept.Key));
        }

        private static RecordAction<Exit> Move(Exit exit) => new RecordAction<Exit>.Move(exit, new ElapsedMs(0));

        private static GameSession Session(IPlayClock clock) => new(Entry, PlayMode.DailyProof, clock, _ => { });

        private static GameSession Resumed(KeptAttempt kept, IPlayClock clock) =>
            GameSession.Resumed(Entry, PlayMode.DailyProof, clock, _ => { }, kept).TryGet(out GameSession? session)
                ? session
                : throw new XunitException("The attempt did not go on.");

        private static ActionRecord<Exit> RecordOf(GameSession session) =>
            session.Record.TryGet(out ActionRecord<Exit>? record) ? record : throw new XunitException("The session has no record.");
    }
}
