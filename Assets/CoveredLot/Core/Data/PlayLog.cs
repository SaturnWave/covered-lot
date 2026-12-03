using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// The play data kept while the player sends it (P12 item 8, Q91): the outbox of events and records, under the header
    /// every batch is sent with, and the attempts started at each level. Each happening of the game gives the log after
    /// it, with the events the shared schema gives it (shared-design.md §5); the Client reads the clock and passes the
    /// moments, keeps the log in its files and sends the outbox's batches through its sink. A log exists only for a player
    /// who chose to send (<see cref="Begin"/>), and always has a game session's batch open, so no happening finds none. The
    /// Example, which belongs to no pack, is never logged. Immutable.
    /// </summary>
    public sealed class PlayLog
    {
        private PlayLog(EnvelopeHeader header, Outbox outbox, AttemptCounts attempts)
        {
            Header = header;
            Outbox = outbox;
            Attempts = attempts;
        }

        /// <summary>
        /// The log of a player who chose "Send my play data" (<paramref name="consent"/>): its batches are sent under the
        /// header the choice, the build and the tester make, it goes on from the outbox and the attempt counts the files
        /// kept, and game session <paramref name="session"/> is under way (<see cref="InSession"/>, with
        /// <paramref name="lastEnd"/>). The outbox's sessions are never later than <paramref name="session"/>, and an
        /// ended one is never <paramref name="session"/>, as <see cref="PlayData"/> keeps the counts and the outbox
        /// together; either is refused with an ArgumentException.
        /// </summary>
        public static PlayLog Begin(
            PlayDataConsent.Sending consent,
            BuildName build,
            TesterId tester,
            Outbox outbox,
            AttemptCounts attempts,
            GameSessionNumber session,
            Option<SessionEnd> lastEnd,
            UtcInstant at)
        {
            var header = new EnvelopeHeader(GameKind.Jam, build, tester, consent.Notice, consent.At);
            return new PlayLog(header, outbox, attempts).InSession(session, lastEnd, at);
        }

        public EnvelopeHeader Header { get; }

        public Outbox Outbox { get; }

        public AttemptCounts Attempts { get; }

        /// <summary>
        /// Game session <paramref name="session"/> is under way. Its batch already open (the app started again inside the
        /// session), the log goes on with no second start. Otherwise its batch opens with session_start, which closes the
        /// batch open before it; when that is the session <paramref name="lastEnd"/> tells of, its session_end goes in
        /// first, at the moment play in it stopped, with no gold earned or spent until the greybox has gold (item 5). A
        /// batch whose session's end is not known (the counts that knew it were lost) closes with no session_end.
        /// </summary>
        public PlayLog InSession(GameSessionNumber session, Option<SessionEnd> lastEnd, UtcInstant at)
        {
            Outbox opened = Outbox.Opened(session, Header, at);
            if (ReferenceEquals(opened, Outbox))
            {
                return this;
            }

            Outbox ended = lastEnd.TryGet(out SessionEnd? end) && IsOpen(end.Session)
                ? Outbox.WithEvent(AnalyticsEvents.SessionEnd(end.At, goldEarned: new Gold(0), goldSpent: new Gold(0)))
                : Outbox;
            return WithOutbox(ended.Opened(session, Header, at).WithEvent(AnalyticsEvents.SessionStart(at)));
        }

        /// <summary>
        /// An attempt at the entry's level started: one more attempt at the level, and level_start with its index, whether
        /// the level is played with covers, and its grades.
        /// </summary>
        public PlayLog AttemptStarted(CatalogueEntry entry, UtcInstant at)
        {
            if (!entry.Listing.TryGet(out LevelListing? listing))
            {
                return this;
            }

            AttemptCounts attempts = Attempts.WithOneMore(listing.Reference.Level, out AttemptIndex index);
            LevelSet set = entry.Level.Vehicles.Any(vehicle => vehicle.StartsCovered) ? LevelSet.Clue : LevelSet.Plain;
            AnalyticsEvent start = AnalyticsEvents.LevelStart(at, GameKind.Jam, PlayMode.Campaign, listing.Reference, index, set, listing.Grade);
            return new PlayLog(Header, Outbox.WithEvent(start), attempts);
        }

        /// <summary>
        /// The session's attempt ended as <paramref name="endedBy"/> says: level_end (its moves, its play time, its stars on
        /// a win, no spare and no gold until the greybox has them); on a fail, fail_detail with <paramref name="fail"/>,
        /// the facts the engine's fail analysis found for the attempt (<see cref="FailToLog"/>), the fail cause included,
        /// as no fail screen has answered yet in the greybox (item 5 moves the cause after its answer); then pencil_marks,
        /// insight_used and the attempt's record, the exact text RecordJson writes. A fail's end comes with the facts of that
        /// fail, of the kind it tells, and no other end with any; anything else is refused with an ArgumentException.
        /// </summary>
        public PlayLog AttemptEnded(GameSession session, EndedBy endedBy, Option<FailFacts> fail, UtcInstant at)
        {
            if (!session.Record.TryGet(out ActionRecord<Exit>? record))
            {
                return this;
            }

            Option<FailKind> factsOf = fail.TryGet(out FailFacts? given) ? Option.Some(given.Kind) : Option.None<FailKind>();
            if (!FailKindOf(endedBy).Equals(factsOf))
            {
                throw new ArgumentException("A fail's end comes with the facts of that fail, and no other end with any.", nameof(fail));
            }

            var stars = new ParStars(endedBy == EndedBy.Won ? (int)Stars.For(session.Peak, session.Entry.PeakPar) : 0);
            Outbox ended = Outbox.WithEvent(AnalyticsEvents.LevelEnd(at, endedBy, session.MovesMade, session.PlayTime, stars, SpareUse.Unused, new Gold(0)));
            Outbox outbox = (fail.TryGet(out FailFacts? facts) ? ended.WithEvent(FailDetail(facts, at)) : ended)
                .WithEvent(AnalyticsEvents.PencilMarks(at, session.MarksPlaced))
                .WithEvent(AnalyticsEvents.InsightUsed(at, session.InsightUsedByPlayer ? InsightUse.Used : InsightUse.NotUsed))
                .WithRecord(RecordJson.Write(record, ExitJson.Instance));
            return WithOutbox(outbox);
        }

        /// <summary>
        /// The fail whose facts <see cref="AttemptEnded"/> takes at this end of the session's attempt: the attempt as it
        /// failed, for the engine's fail analysis; None for an end that is no fail, and for the Example, which is never
        /// logged.
        /// </summary>
        public static Option<FailedAttempt> FailToLog(GameSession session, EndedBy endedBy) =>
            FailKindOf(endedBy).HasValue && session.Record.HasValue ? session.FailToAnalyse() : Option.None<FailedAttempt>();

        /// <summary>The player has been idle over 20 seconds with legal moves left at the entry's level (§5): stall; none at the Example.</summary>
        public PlayLog Stalled(CatalogueEntry entry, UtcInstant at) =>
            entry.Listing.HasValue ? WithOutbox(Outbox.WithEvent(AnalyticsEvents.Stall(at))) : this;

        /// <summary>The log with the outbox the sink's work left, or the one a write started.</summary>
        public PlayLog WithOutbox(Outbox outbox) => new PlayLog(Header, outbox, Attempts);

        /// <summary>The fail_detail event of the fail the facts tell of: the game always works its cause out.</summary>
        private static AnalyticsEvent FailDetail(FailFacts fail, UtcInstant at) =>
            AnalyticsEvents.FailDetail(at, fail.NearMiss, fail.RewindReach, fail.Kind, Option.Some(fail.Cause), fail.Cleared);

        /// <summary>The fail the end tells of: the level's bays full, or no legal move left; None for an end that is no fail.</summary>
        private static Option<FailKind> FailKindOf(EndedBy endedBy) =>
            endedBy == EndedBy.SlotsFull ? Option.Some(FailKind.SlotsFull)
            : endedBy == EndedBy.NoLegalMove ? Option.Some(FailKind.NoLegalMove)
            : Option.None<FailKind>();

        /// <summary>Whether the outbox's open batch, which only the newest can be, is the session's.</summary>
        private bool IsOpen(GameSessionNumber session) =>
            Outbox.Batches.Count > 0 && Outbox.Batches[Outbox.Batches.Count - 1] is OutboxBatch newest
            && newest.State == BatchState.Open && newest.Session == session;
    }
}
