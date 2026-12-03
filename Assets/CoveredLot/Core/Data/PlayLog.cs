using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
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
        /// kept, and game session <paramref name="session"/> is under way (<see cref="SessionStarted"/>). The outbox's
        /// sessions are never later than <paramref name="session"/>, as the Client keeps the counters and the outbox
        /// together; a later one is refused with an ArgumentException.
        /// </summary>
        public static PlayLog Begin(
            PlayDataConsent.Sending consent,
            BuildName build,
            TesterId tester,
            Outbox outbox,
            AttemptCounts attempts,
            GameSessionNumber session,
            UtcInstant at)
        {
            var header = new EnvelopeHeader(GameKind.Jam, build, tester, consent.Notice, consent.At);
            return new PlayLog(header, outbox, attempts).SessionStarted(session, at);
        }

        public EnvelopeHeader Header { get; }

        public Outbox Outbox { get; }

        public AttemptCounts Attempts { get; }

        /// <summary>
        /// The game session <paramref name="session"/> is under way: its batch opens with session_start. A session whose
        /// batch is already open (the app started again inside it) goes on with no second start.
        /// </summary>
        public PlayLog SessionStarted(GameSessionNumber session, UtcInstant at)
        {
            Outbox opened = Outbox.Opened(session, Header, at);
            return ReferenceEquals(opened, Outbox) ? this : WithOutbox(opened.WithEvent(AnalyticsEvents.SessionStart(at)));
        }

        /// <summary>
        /// The open game session ended: session_end, with the gold earned and spent in it. Its batch closes when the next
        /// session's opens. Build it with named arguments: both are gold.
        /// </summary>
        public PlayLog SessionEnded(UtcInstant at, Gold goldEarned, Gold goldSpent) =>
            WithOutbox(Outbox.WithEvent(AnalyticsEvents.SessionEnd(at, goldEarned, goldSpent)));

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
        /// a win, no spare and no gold until the greybox has them), then pencil_marks, insight_used and the attempt's
        /// record, the exact text RecordJson writes.
        /// </summary>
        public PlayLog AttemptEnded(GameSession session, EndedBy endedBy, UtcInstant at)
        {
            if (!session.Record.TryGet(out ActionRecord<Exit>? record))
            {
                return this;
            }

            var stars = new ParStars(endedBy == EndedBy.Won ? (int)Stars.For(session.Peak, session.Entry.PeakPar) : 0);
            Outbox outbox = Outbox
                .WithEvent(AnalyticsEvents.LevelEnd(at, endedBy, session.MovesMade, session.PlayTime, stars, SpareUse.Unused, new Gold(0)))
                .WithEvent(AnalyticsEvents.PencilMarks(at, session.MarksPlaced))
                .WithEvent(AnalyticsEvents.InsightUsed(at, session.InsightUsedByPlayer ? InsightUse.Used : InsightUse.NotUsed))
                .WithRecord(RecordJson.Write(record, ExitJson.Instance));
            return WithOutbox(outbox);
        }

        /// <summary>The player has been idle over 20 seconds with legal moves left (§5): stall.</summary>
        public PlayLog Stalled(UtcInstant at) => WithOutbox(Outbox.WithEvent(AnalyticsEvents.Stall(at)));

        /// <summary>The log with the outbox the sink's work left, or the one a write started.</summary>
        public PlayLog WithOutbox(Outbox outbox) => new PlayLog(Header, outbox, Attempts);
    }
}
