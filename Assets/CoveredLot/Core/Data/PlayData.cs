using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// The play data the game keeps on the phone (P12 item 8): the game-session counts (shared §7, Q44), kept whatever the
    /// player chose, as the fail offer reads them; the player's answer on the consent screen, None until asked; and the
    /// log, once the answer is a tester's "Send my play data" and the save names who plays, or a player shares how they play
    /// (<see cref="Begun"/>). Each happening gives the data after it. A new game session, after 30 minutes in the background,
    /// ends the last one in the log with its session_end, at the moment play in it stopped, and starts the new one. The
    /// Client reads the clocks, keeps the files and sends the outbox's batches. Immutable.
    /// </summary>
    public sealed class PlayData
    {
        /// <summary>The tester id the owner's play is logged under, which the analysis leaves out.</summary>
        public const string OwnerTesterId = "owner";

        private PlayData(PlayCounters counters, Option<PlayDataConsent> consent, Option<PlayLog> log, Option<SessionEnd> lastEnd)
        {
            Counters = counters;
            Consent = consent;
            Log = log;
            LastEnd = lastEnd;
        }

        /// <summary>The most writes the outbox starts on a UTC day (Q91): 20, as the user approved.</summary>
        public static DailyWriteCap WritesPerDay => new DailyWriteCap(20);

        /// <summary>The most writes started on a UTC day for a player who shares: about one for each attempt of a long day's play.</summary>
        public static DailyWriteCap SharedWritesPerDay => new DailyWriteCap(100);

        public PlayCounters Counters { get; }

        /// <summary>The player's answer on the consent screen; None until asked.</summary>
        public Option<PlayDataConsent> Consent { get; }

        /// <summary>The log; None unless the player chose to send and the save named who plays.</summary>
        public Option<PlayLog> Log { get; }

        /// <summary>
        /// The game session whose end this run of the app learned last, at its launch or at a return to the foreground, with
        /// the moment play in it stopped; None before any.
        /// </summary>
        public Option<SessionEnd> LastEnd { get; }

        /// <summary>Whether the player withdrew: the play data on the phone and at the destination is to be deleted.</summary>
        public bool IsWithdrawn => Consent.TryGet(out PlayDataConsent? consent) && consent is PlayDataConsent.Withdrawn;

        /// <summary>The id under which the player shares how they play; None unless they do.</summary>
        public Option<TesterId> SharedAs =>
            Consent.TryGet(out PlayDataConsent? consent) && consent is PlayDataConsent.Sharing sharing ? Option.Some(sharing.Player) : Option.None<TesterId>();

        /// <summary>Whether the player lets the game log their play and send it.</summary>
        public bool IsCollected =>
            Consent.TryGet(out PlayDataConsent? consent) && (consent is PlayDataConsent.Sending || consent is PlayDataConsent.Sharing);

        /// <summary>Whether the player's play is to be logged and no log has begun yet: a tester's begins once the save names who plays.</summary>
        public bool AwaitsLog => IsCollected && !Log.HasValue;

        /// <summary>
        /// The app's process started at <paramref name="at"/>, with the counts and the answer its files kept, each None
        /// for a file missing or unreadable: the counts of a first launch when none were kept; otherwise the kept counts,
        /// launched, which starts a new game session when the app was away 30 minutes or more. No log yet: see
        /// <see cref="Begun"/>.
        /// </summary>
        public static PlayData Launched(Option<PlayCounters> kept, Option<PlayDataConsent> consent, UtcInstant at)
        {
            if (!kept.TryGet(out PlayCounters? counters))
            {
                return new PlayData(PlayCounters.FirstLaunch(at), consent, Option.None<PlayLog>(), Option.None<SessionEnd>());
            }

            PlayCounters launched = counters.Launched(at);
            Option<SessionEnd> lastEnd = launched.Session == counters.Session ? Option.None<SessionEnd>() : Option.Some(EndOf(counters));
            return new PlayData(launched, consent, Option.None<PlayLog>(), lastEnd);
        }

        /// <summary>
        /// The id a tester's play is logged under: their code, or <see cref="OwnerTesterId"/> for the owner's; None for a player
        /// of the store's version, who shares under an id of its own (<see cref="SharedAs"/>) or not at all.
        /// </summary>
        public static Option<TesterId> TesterIdOf(TestPlayer player) => player switch
        {
            TestPlayer.Tester tester => TesterId.Parse(tester.Code.Text),
            TestPlayer.Owner => TesterId.Parse(OwnerTesterId),
            TestPlayer.StorePlayer => Option.None<TesterId>(),
            _ => throw new ArgumentOutOfRangeException(nameof(player), player, "Unknown player: the family is closed."),
        };

        /// <summary>
        /// The log begins, for a player whose play is to be logged and has none yet (<see cref="AwaitsLog"/>; otherwise nothing
        /// changes): under the build and the id given, over the outbox and the attempt counts the files kept, in the
        /// game session under way. An outbox past that session (it holds the session's batch closed, or a later session's)
        /// means the counts that kept the sessions were lost: a new game session then starts after the outbox's last, so
        /// no batch is ever reopened.
        /// </summary>
        public PlayData Begun(BuildName build, TesterId tester, Outbox outbox, AttemptCounts attempts, UtcInstant at)
        {
            if (!AwaitsLog || !Consent.TryGet(out PlayDataConsent? consent) || IsAtTheLastSessions(outbox))
            {
                return this;
            }

            PlayCounters counters = PastTheOutbox(outbox, at);
            PlayLog log = consent switch
            {
                PlayDataConsent.Sending sending => PlayLog.Begin(sending, build, tester, outbox, attempts, counters.Session, LastEnd, at),
                PlayDataConsent.Sharing sharing => PlayLog.Begin(sharing, build, outbox, attempts, counters.Session, LastEnd, at),
                _ => throw new InvalidOperationException("No log begins without a yes to it."),
            };
            return new PlayData(counters, Consent, Option.Some(log), LastEnd);
        }

        /// <summary>The app came back to the foreground: after 30 minutes away, a new game session starts.</summary>
        public PlayData Foregrounded(UtcInstant at)
        {
            PlayCounters after = Counters.Foregrounded(at);
            if (after.Session == Counters.Session)
            {
                return new PlayData(after, Consent, Log, LastEnd);
            }

            SessionEnd end = EndOf(Counters);
            Option<PlayLog> log = Log.TryGet(out PlayLog? kept) ? Option.Some(kept.InSession(after.Session, Option.Some(end), at)) : Log;
            return new PlayData(after, Consent, log, Option.Some(end));
        }

        /// <summary>The app went to the background.</summary>
        public PlayData Backgrounded(UtcInstant at) => new PlayData(Counters.Backgrounded(at), Consent, Log, LastEnd);

        public PlayData AttemptStarted(CatalogueEntry entry, UtcInstant at) => Played(at, log => log.AttemptStarted(entry, at));

        /// <summary>An attempt won its level (<see cref="PlayLog.AttemptWon"/>).</summary>
        public PlayData AttemptWon(WonAttempt won, UtcInstant at) => Played(at, log => log.AttemptWon(won, at));

        /// <summary>The session's attempt ended without a win (<see cref="PlayLog.AttemptEnded"/>).</summary>
        public PlayData AttemptEnded(GameSession session, EndedBy endedBy, UtcInstant at) =>
            Played(at, log => log.AttemptEnded(session, endedBy, at));

        /// <summary>A fail at the entry's level has the facts its analysis found, logged at the fail (<see cref="PlayLog.FailAnalysed"/>).</summary>
        public PlayData FailAnalysed(CatalogueEntry entry, FailFacts fail, UtcInstant at) =>
            Played(at, log => log.FailAnalysed(entry, fail, at));

        /// <summary>The fail this end is at, for the engine's fail analysis (<see cref="PlayLog.FailToLog"/>); None without a log.</summary>
        public Option<FailedAttempt> FailToLog(GameSession session, EndedBy endedBy) =>
            Log.HasValue ? PlayLog.FailToLog(session, endedBy) : Option.None<FailedAttempt>();

        public PlayData Stalled(CatalogueEntry entry, UtcInstant at) => Played(at, log => log.Stalled(entry, at));

        /// <summary>A fail screen shows (P12 item 5): one more for the game session, and its offers in the log, with this screen counted.</summary>
        public PlayData FailScreenShown(FailChoices.Screen screen, OfferPrices prices, Gold balance, UtcInstant at)
        {
            PlayCounters counters = Counters.FailScreenShown(at);
            Option<PlayLog> log = Log.TryGet(out PlayLog? kept)
                ? Option.Some(kept.OfferShown(screen, prices, balance, counters.FailScreensThisSession, at))
                : Log;
            return new PlayData(counters, Consent, log, LastEnd);
        }

        /// <summary>The fail screen is answered: the offers' results in the log, with the game session's screens as its offers had them.</summary>
        public PlayData FailScreenAnswered(FailChoices.Screen screen, OfferPrices prices, Gold balance, OfferCount screensThisSession, OfferAnswer answer, UtcInstant at) =>
            Played(at, log => log.OfferAnswered(screen, prices, balance, screensThisSession, answer, at));

        /// <summary>The player's test gold changed, in the log.</summary>
        public PlayData GoldChanged(GoldSource source, Gold amount, Gold balance, UtcInstant at) =>
            Played(at, log => log.GoldChanged(source, amount, balance, at));

        /// <summary>The player paid for a product of the store's (P15 item 7), in the log.</summary>
        public PlayData Purchased(StoreProduct product, UtcInstant at) => Played(at, log => log.Purchased(product, at));

        /// <summary>The game met an exception that nothing caught (Q113), in the log. That is no happening of play, so the counts stay as they are.</summary>
        public PlayData Erred(UncaughtError error, UtcInstant at) => WithLogged(log => log.Erred(error, at));

        /// <summary>
        /// An ad covered the game after the level (P15 item 5), in the log. The game was in front as it began, and the ad may be
        /// over by now, so the counts stay as they are.
        /// </summary>
        public PlayData AdShownAfter(LevelId won, InterstitialCapState caps, UtcInstant at) => WithLogged(log => log.AdShownAfter(won, caps, at));

        /// <summary>The player said whose fault the fail was (P12 item 8), in the log.</summary>
        public PlayData FaultTold(SelfBlameAnswer answer, PerMille surveyRate, UtcInstant at) =>
            Played(at, log => log.FaultTold(answer, surveyRate, at));

        /// <summary>
        /// A rewarded ad paid out (P12 item 5): one more ad for the game session and the UTC day, and ad_rewarded in
        /// the log with the caps as they then stand, this ad counted.
        /// </summary>
        public PlayData AdWatched(AdGrant grant, FirstGame firstGame, AdCount thisAttempt, UtcInstant at)
        {
            PlayCounters counters = Counters.RewardedAdWatched(at);
            RewardedAdCapState caps = counters.AdCap(at, firstGame, thisAttempt);
            Option<PlayLog> log = Log.TryGet(out PlayLog? kept) ? Option.Some(kept.AdRewarded(grant, caps, at)) : Log;
            return new PlayData(counters, Consent, log, LastEnd);
        }

        /// <summary>
        /// The player's answer on the consent screen, or the withdrawal from its menu: the answer is kept. "Send my play
        /// data" keeps a log or lets one begin (<see cref="Begun"/>), and so does sharing; any other answer ends the log, if
        /// any. A tester's withdrawal is final on this install: a later answer changes nothing, so no data is ever sent again
        /// after it (sending again takes a new install). A player who stops sharing can share again, under another id; one who
        /// shares already goes on under theirs. The deletions that follow the end of a log, on the phone and at the
        /// destination, are the Client's.
        /// </summary>
        public PlayData Answered(PlayDataConsent answer) => answer switch
        {
            _ when IsWithdrawn => this,
            PlayDataConsent.Sharing when SharedAs.HasValue => this,
            PlayDataConsent.Sending => new PlayData(Counters, Option.Some(answer), Log, LastEnd),
            _ => new PlayData(Counters, Option.Some(answer), Option.None<PlayLog>(), LastEnd),
        };

        /// <summary>The data with the log's outbox the sink's work left, or the one a write started; without a log, as it is.</summary>
        public PlayData WithOutbox(Outbox outbox) => WithLogged(log => log.WithOutbox(outbox));

        /// <summary>When play in the counts' session stopped: when the app went to the background, or else its last event.</summary>
        private static SessionEnd EndOf(PlayCounters counters) => new SessionEnd(counters.Session, counters.BackgroundSince.Or(counters.LastEventAt));

        /// <summary>
        /// The data after a happening of play at <paramref name="at"/>: the counts' latest moment moves on (in the
        /// foreground, where play happens), so a time away after a crash counts from it, and the log, if any, logs it.
        /// </summary>
        private PlayData Played(UtcInstant at, Func<PlayLog, PlayLog> logged)
        {
            PlayCounters counters = Counters.BackgroundSince.HasValue ? Counters : Counters.Foregrounded(at);
            Option<PlayLog> log = Log.TryGet(out PlayLog? kept) ? Option.Some(logged(kept)) : Log;
            return new PlayData(counters, Consent, log, LastEnd);
        }

        /// <summary>The data after something that only the log hears of; without a log, as it is.</summary>
        private PlayData WithLogged(Func<PlayLog, PlayLog> logged) =>
            Log.TryGet(out PlayLog? log) ? new PlayData(Counters, Consent, Option.Some(logged(log)), LastEnd) : this;

        /// <summary>
        /// Whether the outbox's last batch is of a session so late that no two more could follow it, which only a damaged
        /// file holds: no log begins over it, as the game sessions could not move past it.
        /// </summary>
        private static bool IsAtTheLastSessions(Outbox outbox) =>
            outbox.Batches.Count > 0 && outbox.Batches[outbox.Batches.Count - 1].Session.Value >= PlayCountersText.MostSessions;

        /// <summary>The counts, or, when the outbox is past their session, the counts of a new session after the outbox's last.</summary>
        private PlayCounters PastTheOutbox(Outbox outbox, UtcInstant at)
        {
            if (outbox.Batches.Count == 0)
            {
                return Counters;
            }

            OutboxBatch newest = outbox.Batches[outbox.Batches.Count - 1];
            bool goesOn = newest.Session.Value < Counters.Session.Value || (newest.Session == Counters.Session && newest.State == BatchState.Open);
            return goesOn
                ? Counters
                : PlayCounters.Restore(newest.Session.Next, Option.None<UtcInstant>(), at, new OfferCount(0), new AdCount(0), Counters.RewardedAdsOfDay);
        }
    }
}
