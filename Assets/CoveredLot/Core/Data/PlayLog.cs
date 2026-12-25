using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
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
    /// moments, keeps the log in its files and sends the outbox's batches through its sink. A log exists only for a tester
    /// who chose to send or a player who shares (<c>Begin</c>), and always has a game session's batch open, so no happening
    /// finds none. The Example, which belongs to no pack, is never logged. Immutable.
    /// </summary>
    public sealed class PlayLog
    {
        private readonly AttemptRecords _records;

        private PlayLog(EnvelopeHeader header, AttemptRecords records, Outbox outbox, AttemptCounts attempts)
        {
            Header = header;
            _records = records;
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
            return new PlayLog(header, AttemptRecords.Kept, outbox, attempts).InSession(session, lastEnd, at);
        }

        /// <summary>
        /// The log of a player who shares how they play (<paramref name="consent"/>), under the id of that choice: as a
        /// tester's, but without the attempts' records. An outbox that holds a batch of anybody else's is not gone on with, so
        /// that none of theirs is ever sent as they no longer share it.
        /// </summary>
        public static PlayLog Begin(
            PlayDataConsent.Sharing consent,
            BuildName build,
            Outbox outbox,
            AttemptCounts attempts,
            GameSessionNumber session,
            Option<SessionEnd> lastEnd,
            UtcInstant at)
        {
            var header = new EnvelopeHeader(GameKind.Jam, build, consent.Player, consent.Notice, consent.At);
            Outbox own = outbox.Batches.All(batch => batch.Header.Tester == consent.Player) ? outbox : Outbox.Empty;
            return new PlayLog(header, AttemptRecords.LeftOut, own, attempts).InSession(session, lastEnd, at);
        }

        public EnvelopeHeader Header { get; }

        public Outbox Outbox { get; }

        public AttemptCounts Attempts { get; }

        /// <summary>
        /// Game session <paramref name="session"/> is under way. Its batch already open (the app started again inside the
        /// session), the log goes on with no second start. Otherwise its batch opens with session_start, which closes the
        /// batch open before it; when that is the session <paramref name="lastEnd"/> tells of, its session_end goes in
        /// first, at the moment play in it stopped, with the test gold earned and spent in it, as its gold_change events
        /// add up. A batch whose session's end is not known (the counts that knew it were lost) closes with no session_end.
        /// </summary>
        public PlayLog InSession(GameSessionNumber session, Option<SessionEnd> lastEnd, UtcInstant at)
        {
            Outbox opened = Outbox.Opened(session, Header, at);
            if (ReferenceEquals(opened, Outbox))
            {
                return this;
            }

            Outbox ended = lastEnd.TryGet(out SessionEnd? end) && IsOpen(end.Session)
                ? Outbox.WithEvent(SessionEndOf(Outbox.Batches[Outbox.Batches.Count - 1], end.At))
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
            LevelSet set = entry.HasCovers ? LevelSet.Clue : LevelSet.Plain;
            AnalyticsEvent start = AnalyticsEvents.LevelStart(at, GameKind.Jam, PlayMode.Campaign, listing.Reference, index, set, listing.Grade);
            return new PlayLog(Header, _records, Outbox.WithEvent(start), attempts);
        }

        /// <summary>
        /// An attempt won its level: level_end with its stars and the test gold its win paid, then what follows any end
        /// (<see cref="WithTheEnd"/>).
        /// </summary>
        public PlayLog AttemptWon(WonAttempt won, UtcInstant at) =>
            WithTheEnd(won.Session, EndedBy.Won, new ParStars((int)Stars.For(won.Session.Peak, won.Session.Entry.PeakPar)), won.Paid, at);

        /// <summary>
        /// The session's attempt ended as <paramref name="endedBy"/> says, without a win: level_end with no stars and no gold,
        /// then what follows any end. An end at a fail carries no fail_detail: each fail's is logged at the fail
        /// (<see cref="FailAnalysed"/>), and a concede after a fail keeps that fail's (shared §2, Q23). A win is told with
        /// the gold it paid (<see cref="AttemptWon"/>): here it throws.
        /// </summary>
        public PlayLog AttemptEnded(GameSession session, EndedBy endedBy, UtcInstant at) =>
            endedBy == EndedBy.Won
                ? throw new ArgumentOutOfRangeException(nameof(endedBy), endedBy, "A win is told with the gold it paid.")
                : WithTheEnd(session, endedBy, new ParStars(0), new Gold(0), at);

        /// <summary>
        /// The log with the end of the session's attempt: level_end (its moves on the line, its play time, its stars, whether
        /// it took its spare and the test gold it earned), then pencil_marks, insight_used and, in a log that keeps them, the
        /// attempt's record, the exact text RecordJson writes.
        /// </summary>
        private PlayLog WithTheEnd(GameSession session, EndedBy endedBy, ParStars stars, Gold earned, UtcInstant at)
        {
            if (!session.Record.TryGet(out ActionRecord<Exit>? record))
            {
                return this;
            }

            SpareUse spare = session.SpareUsed ? SpareUse.Used : SpareUse.Unused;
            Outbox outbox = Outbox
                .WithEvent(AnalyticsEvents.LevelEnd(at, endedBy, session.MovesMade, session.PlayTime, stars, spare, earned))
                .WithEvent(AnalyticsEvents.PencilMarks(at, session.MarksPlaced))
                .WithEvent(AnalyticsEvents.InsightUsed(at, session.InsightUsedByPlayer ? InsightUse.Used : InsightUse.NotUsed));
            return WithOutbox(_records == AttemptRecords.Kept ? outbox.WithRecord(RecordJson.Write(record, ExitJson.Instance)) : outbox);
        }

        /// <summary>
        /// A fail at the entry's level has the facts the engine's fail analysis found for the attempt as it failed: its
        /// fail_detail, the fail cause included, logged at the fail once the analysis is done (shared §2, Q23), whether the
        /// attempt then ends at it, is given up on it, or goes on with the spare or a rewind and may fail again; none at
        /// the Example.
        /// </summary>
        public PlayLog FailAnalysed(CatalogueEntry entry, FailFacts fail, UtcInstant at) =>
            entry.Listing.HasValue ? WithOutbox(Outbox.WithEvent(FailDetail(fail, at))) : this;

        /// <summary>
        /// The fail this end of the session's attempt is at: the attempt as it failed, a concede after it set apart, for the
        /// engine's fail analysis; None for an end that is neither a fail nor a concede after one, and for the Example,
        /// which is never logged.
        /// </summary>
        public static Option<FailedAttempt> FailToLog(GameSession session, EndedBy endedBy) =>
            FailBehind(session, endedBy).HasValue && session.Record.HasValue ? session.FailToAnalyse() : Option.None<FailedAttempt>();

        /// <summary>The player has been idle over 20 seconds with legal moves left at the entry's level (§5): stall; none at the Example.</summary>
        public PlayLog Stalled(CatalogueEntry entry, UtcInstant at) =>
            entry.Listing.HasValue ? WithOutbox(Outbox.WithEvent(AnalyticsEvents.Stall(at))) : this;

        /// <summary>
        /// A fail screen shows (P12 item 5; §5): offer_shown for each paid option, in the screen's order, with its test-gold
        /// price (no real money sells test gold), the gold the player has and the screen counted among the game session's.
        /// </summary>
        public PlayLog OfferShown(FailChoices.Screen screen, Gold balance, OfferCount screensThisSession, UtcInstant at)
        {
            Outbox outbox = Outbox;
            foreach (PaidOption option in screen.Paid)
            {
                outbox = outbox.WithEvent(AnalyticsEvents.OfferShown(at, GameKind.Jam, option, PriceOf(option), balance, screensThisSession));
            }

            return WithOutbox(outbox);
        }

        /// <summary>
        /// A fail screen is answered: offer_result for each paid option, with the fields its offer_shown had and what the
        /// player did with it, the one taken accepted (a rewind with its length) and every other declined.
        /// </summary>
        public PlayLog OfferAnswered(FailChoices.Screen screen, Gold balance, OfferCount screensThisSession, OfferAnswer answer, UtcInstant at)
        {
            Outbox outbox = Outbox;
            foreach (PaidOption option in screen.Paid)
            {
                outbox = outbox.WithEvent(AnalyticsEvents.OfferResult(at, GameKind.Jam, option, PriceOf(option), balance, screensThisSession, answer.ChoiceFor(option)));
            }

            return WithOutbox(outbox);
        }

        /// <summary>The player's test gold changed: gold_change with its source, the amount and the balance after it.</summary>
        public PlayLog GoldChanged(GoldSource source, Gold amount, Gold balance, UtcInstant at) =>
            WithOutbox(Outbox.WithEvent(AnalyticsEvents.GoldChange(at, source, amount: amount, balance: balance)));

        /// <summary>A simulated rewarded ad paid out its grant: ad_rewarded with the caps, this ad counted.</summary>
        public PlayLog AdRewarded(AdGrant grant, RewardedAdCapState caps, UtcInstant at) =>
            WithOutbox(Outbox.WithEvent(AnalyticsEvents.AdRewarded(at, grant, caps)));

        /// <summary>The player said whose fault the fail was (P12 item 8; §5): self_blame with the answer and the rate of fails asked.</summary>
        public PlayLog FaultTold(SelfBlameAnswer answer, PerMille surveyRate, UtcInstant at) =>
            WithOutbox(Outbox.WithEvent(AnalyticsEvents.SelfBlame(at, answer, surveyRate)));

        /// <summary>The log with the outbox the sink's work left, or the one a write started.</summary>
        public PlayLog WithOutbox(Outbox outbox) => new PlayLog(Header, _records, outbox, Attempts);

        /// <summary>A paid option's price as offer events carry it: test gold, which no real money sells; none for an ad.</summary>
        private static Option<GoldPrice> PriceOf(PaidOption option) => option switch
        {
            PaidOption.SpareForGold => Option.Some(new GoldPrice(TestGold.SparePrice, new RealMoneyLabel.GoldNotSold())),
            PaidOption.RewindForGold => Option.Some(new GoldPrice(TestGold.RewindPrice, new RealMoneyLabel.GoldNotSold())),
            PaidOption.AdForSpare or PaidOption.AdForRewind => Option.None<GoldPrice>(),
            _ => throw new ArgumentOutOfRangeException(nameof(option), option, "Unknown paid option: the set is closed."),
        };

        /// <summary>
        /// The session_end of the batch's game session at <paramref name="at"/>, with the test gold earned and spent in it, as
        /// the batch's gold_change events add up: their amounts are signed, a spend below zero.
        /// </summary>
        private static AnalyticsEvent SessionEndOf(OutboxBatch batch, UtcInstant at)
        {
            long earned = 0;
            long spent = 0;
            foreach (JsonObject logged in batch.Events)
            {
                bool isGoldChange = logged.Find(AnalyticsEvent.NameMember) is JsonString name && name.Value == EventWords.Of(EventName.GoldChange);
                if (isGoldChange && logged.Find("amount") is JsonInteger amount)
                {
                    earned += Math.Max(0, amount.Value);
                    spent += Math.Max(0, -amount.Value);
                }
            }

            return AnalyticsEvents.SessionEnd(at, goldEarned: new Gold((int)Math.Min(earned, int.MaxValue)), goldSpent: new Gold((int)Math.Min(spent, int.MaxValue)));
        }

        /// <summary>The fail_detail event of the fail the facts tell of: the game always works its cause out.</summary>
        private static AnalyticsEvent FailDetail(FailFacts fail, UtcInstant at) =>
            AnalyticsEvents.FailDetail(at, fail.NearMiss, fail.RewindReach, fail.Kind, Option.Some(fail.Cause), fail.Cleared);

        /// <summary>
        /// The fail an end of the session's attempt tells of: the level's bays full, or no legal move left; for a concede, the
        /// fail the level was given up on, if it was; None for an end that is no fail.
        /// </summary>
        private static Option<FailKind> FailBehind(GameSession session, EndedBy endedBy) => endedBy switch
        {
            EndedBy.SlotsFull => Option.Some(FailKind.SlotsFull),
            EndedBy.NoLegalMove => Option.Some(FailKind.NoLegalMove),
            EndedBy.Concede => session.Outcome is Outcome.Failed failed ? Option.Some(failed.Kind) : Option.None<FailKind>(),
            EndedBy.Won or EndedBy.Retry or EndedBy.Quit => Option.None<FailKind>(),
            _ => throw new ArgumentOutOfRangeException(nameof(endedBy), endedBy, "Unknown end of an attempt: the set is closed."),
        };

        /// <summary>Whether the outbox's open batch, which only the newest can be, is the session's.</summary>
        private bool IsOpen(GameSessionNumber session) =>
            Outbox.Batches.Count > 0 && Outbox.Batches[Outbox.Batches.Count - 1] is OutboxBatch newest
            && newest.State == BatchState.Open && newest.Session == session;
    }
}
