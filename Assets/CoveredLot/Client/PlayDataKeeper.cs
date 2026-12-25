using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CoveredLot.Core;
using CoveredLot.Core.Data;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;
using SharedClient.Analytics;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// The game's play data on the phone (P12 item 8; <see cref="PlayData"/>), kept in files beside the save: the
    /// game-session counts, the consent's answer and, while the player sends, the outbox and the attempts at each level.
    /// <list type="bullet">
    /// <item><description>It gives the navigator its play clock, which stands still while the game is not in front, and is
    /// its attempt log and, through <see cref="Offers"/>, its offer book (P12 item 5): the fail offer reads the game
    /// session's counts here and moves them on, and the offers, the test gold and the simulated ads are logged here.
    /// GameRoot tells it when the app goes to the background and back (<see cref="Paused"/>, <see cref="Focused"/>) and
    /// calls it every frame (<see cref="EachFrame"/>).</description></item>
    /// <item><description>Each fail the log tells of has its fail_detail logged at the fail (shared §2, Q23), whether the
    /// attempt then ends at it, is given up on it or goes on with the spare or a rewind. The engine's fail analysis runs
    /// on a worker thread (<see cref="FailedAttempt"/>), so no tap waits for it: it starts when the fail's card shows
    /// (<see cref="FailShown"/>), with the fail screen's two solves already done and only the fail cause left to work out
    /// while the player chooses, and the detail is logged on the first frame after it is done, at the moment the card
    /// showed. Any later happening of the log (the next fail's card, an attempt's start or end, the app going to the
    /// background or back, the consent's answer, the offer book's) waits for it first, so the log keeps the order of play;
    /// the end of the fail in analysis waits behind it instead, and a Retry tapped before a slow cause is done waits for
    /// the rest of it at the next start. A fail whose card never showed its facts is analysed whole at its end, its detail
    /// before its end. A garbage collection the worker sets off still pauses the main thread, which the reference phone's
    /// check of frame times across fails measures (P13). An analysis that throws leaves its detail unlogged and rethrows
    /// at the next frame, so no tap or button fails with the log.</description></item>
    /// <item><description>A tester's log begins once they have chosen to send and the save names who plays: at the launch,
    /// or at the first attempt after the code screen. A player's begins as they choose to share how they play (Q112). Nothing
    /// is logged, kept or sent before; the counts are kept whatever the player chose, as the fail offer reads
    /// them.</description></item>
    /// <item><description>The outbox's batches go to the build's destination (<see cref="PlayDataRoute"/>) whenever the app
    /// goes to the background, the moment Android may stop it, and to one over the web while the game is in front too: oldest
    /// first, one write at a time, until none is pending, the day's writes are spent or a write is not done. A batch left
    /// pending waits for the next time; none is lost, as the outbox's file keeps it. The sink reports on the main
    /// thread.</description></item>
    /// <item><description>The consent screen and Test data's withdrawal (<see cref="PlayDataView"/>) give it the player's
    /// answer (<see cref="IPlayDataChoice"/>, through <see cref="Answered"/>). A withdrawal is final on this install. It deletes the play data on the phone at
    /// once and asks the sink to delete everything it was sent, once no write is out. The erase is owed, in a file of its
    /// own, until the sink reports it done, and each launch asks for an erase still owed, so one stopped half-way or
    /// refused is finished. A player who stops sharing has all of theirs deleted in the same way, and may share again: under a
    /// new id, and only once the old one's play data is gone from the destination.</description></item>
    /// <item><description>An exception that nothing caught (<see cref="Erred"/>) is logged on the next frame, with the time it
    /// came up: it may have done so while the play data itself was changing.</description></item>
    /// <item><description>A file that cannot be kept is logged as an error and the game goes on, so no tap or button
    /// fails with it.</description></item>
    /// </list>
    /// </summary>
    public sealed class PlayDataKeeper : IAttemptLog, IPlayDataChoice
    {
        public const string CountersFileName = "greybox-counters.txt";
        public const string ConsentFileName = "greybox-consent.txt";
        public const string OutboxFileName = "greybox-outbox.json";
        public const string AttemptsFileName = "greybox-attempts.txt";

        /// <summary>The file that is there while an erase is owed: from a withdrawal until the sink reports its erase done.</summary>
        public const string EraseFileName = "greybox-erase.txt";

        /// <summary>The folder beside the save where the sink tied to no destination keeps the envelopes.</summary>
        public const string SinkFolderName = "play-data";

        /// <summary>The most errors that wait for the next frame: a trouble that throws in many places at once is told by the first few.</summary>
        private const int MostErrorsWaiting = 5;

        private readonly KeptFile _counters;
        private readonly KeptFile _consent;
        private readonly KeptFile _outbox;
        private readonly KeptFile _attempts;
        private readonly KeptFile _erase;
        private readonly ITestSaves _saves;

        /// <summary>The build the batches are sent under; None when the app's version names none, and then nothing is logged.</summary>
        private readonly Option<BuildName> _build;

        private readonly PlayDataRoute _route;

        /// <summary>Reads the phone's clock, as a UTC moment.</summary>
        private readonly Func<UtcInstant> _now;

        /// <summary>Starts the engine's whole fail analysis of a failed attempt whose card never showed its facts, which gives its facts when done.</summary>
        private readonly Func<FailedAttempt, Task<FailFacts>> _analyse;

        /// <summary>The fail cause's analysis on a worker, the fail screen's facts given (P12 item 5).</summary>
        private readonly Func<FailedAttempt, OfferFacts, Task<FailFacts>> _analyseWith;

        private readonly StallWatch _stalls = new StallWatch();

        /// <summary>The exceptions that nothing caught since the last frame, each with the time it came up.</summary>
        private readonly Queue<(UncaughtError Error, UtcInstant At)> _errors = new Queue<(UncaughtError Error, UtcInstant At)>();

        /// <summary>The session whose attempt is under way; null while none is.</summary>
        private GameSession? _inPlay;

        /// <summary>The fail whose analysis runs, with its attempt's end once told, which waits behind it; null while none runs.</summary>
        private FailInAnalysis? _failInAnalysis;

        /// <summary>The fail analysed last, whose detail the log has had or whose analysis threw, so its end does not analyse it again; null before any.</summary>
        private FailAt? _lastAnalysed;

        /// <summary>An analysis that threw, whose exception the next frame rethrows; null while none waits to.</summary>
        private Task<FailFacts>? _brokenAnalysis;

        /// <summary>The navigator's offer book, made at its first use.</summary>
        private IOfferBook? _offers;

        /// <summary>Whether the pending batches are being sent: a write done starts the next.</summary>
        private bool _sending;

        /// <summary>Whether a write was handed to the sink and is not reported yet, whatever log it belonged to.</summary>
        private bool _writeOut;

        /// <summary>Whether an erase is owed for a withdrawal, or for a player who stopped sharing: until the sink reports its erase done.</summary>
        private bool _eraseOwed;

        /// <summary>Whether an erase was handed to the sink and is not reported yet.</summary>
        private bool _erasing;

        /// <param name="folder">The folder of the save, which keeps the play data's files beside it.</param>
        /// <param name="build">The build the batches are sent under; None logs nothing.</param>
        /// <param name="clock">The play clock the navigator's sessions read.</param>
        /// <param name="route">The way the outbox's batches go.</param>
        /// <param name="now">Reads the phone's clock.</param>
        /// <param name="analyse">Starts the engine's whole fail analysis of a failed attempt whose card never showed its facts, which gives its facts when done.</param>
        /// <param name="analyseWith">
        /// Starts the fail cause's analysis of a failed attempt whose fail screen's facts are found, which gives the fail's
        /// facts when done; on a worker thread of the thread pool when not given.
        /// </param>
        public PlayDataKeeper(
            string folder,
            Option<BuildName> build,
            FrontPlayClock clock,
            PlayDataRoute route,
            Func<UtcInstant> now,
            Func<FailedAttempt, Task<FailFacts>> analyse,
            Func<FailedAttempt, OfferFacts, Task<FailFacts>>? analyseWith = null)
        {
            _counters = new KeptFile(folder, CountersFileName, "game-session counts");
            _consent = new KeptFile(folder, ConsentFileName, "consent's answer");
            _outbox = new KeptFile(folder, OutboxFileName, "outbox");
            _attempts = new KeptFile(folder, AttemptsFileName, "attempt counts");
            _erase = new KeptFile(folder, EraseFileName, "erase owed");
            _saves = new FileTestSaves(folder);
            _build = build;
            _route = route;
            _now = now;
            _analyse = analyse;
            _analyseWith = analyseWith ?? AnalyseWithOnAWorker;
            Clock = clock;

            UtcInstant at = now();
            Data = PlayData.Launched(Parsed(_counters, PlayCountersText.Read), Parsed(_consent, PlayDataConsentText.Read), at);
            KeepCounters();
            if (Data.IsWithdrawn)
            {
                _ = _outbox.Delete();
                _ = _attempts.Delete();
            }

            _eraseOwed = _erase.Exists;
            EraseWhenFree();
            BeginWhenAwaited(at);
            SendInFront(at);
        }

        /// <summary>The play clock the navigator's sessions read: it runs only while the game is in front with the board in view.</summary>
        public FrontPlayClock Clock { get; }

        /// <summary>The play data as it stands.</summary>
        public PlayData Data { get; private set; }

        /// <summary>The answer the install keeps; None while the player has not answered.</summary>
        public Option<PlayDataConsent> Consent => Data.Consent;

        /// <summary>
        /// The game's play data, in the save's folder (Application.persistentDataPath), under the build the app's version
        /// names, on the phone's steady clock and its UTC clock, with the sink tied to no destination in
        /// <see cref="SinkFolderName"/>, and each fail analysed on a worker thread of the thread pool.
        /// </summary>
        public static PlayDataKeeper Open(string folder, string version) =>
            Open(folder, version, PlayDataRoute.OfTheTest(new PhoneFolderSink(System.IO.Path.Combine(folder, SinkFolderName))));

        /// <summary>The same for a build whose play data goes another way.</summary>
        public static PlayDataKeeper Open(string folder, string version, PlayDataRoute route)
        {
            Option<BuildName> build = BuildName.Parse(version);
            if (!build.HasValue)
            {
                Debug.LogWarning("The app's version \"" + version + "\" names no build, so no play data is logged.");
            }

            var steady = System.Diagnostics.Stopwatch.StartNew();
            var clock = new FrontPlayClock(() => steady.ElapsedMilliseconds);
            return new PlayDataKeeper(folder, build, clock, route, PhoneClock.Now, AnalyseOnAWorker);
        }

        /// <summary>
        /// An attempt starts at the player's tap with the board in view, so the game has the focus and no view covers the
        /// board: a focus regained without Unity telling it (the Android keyboard can swallow the event), or a cover a
        /// screen left without telling its end, no longer holds the play clock from here.
        /// </summary>
        public void Started(GameSession session)
        {
            WaitForTheFailInAnalysis();
            Clock.Focused(true);
            Clock.BoardCovered(false);
            UtcInstant at = _now();
            BeginWhenAwaited(at);
            _inPlay = session;
            Change(Data.AttemptStarted(session.Entry, at));
            SendInFront(at);
        }

        /// <summary>The attempt won its level: it is logged, with the gold its win paid, after a fail in analysis, which it waits for.</summary>
        public void Won(WonAttempt won)
        {
            NoLongerInPlay(won.Session);
            UtcInstant at = _now();
            WaitForTheFailInAnalysis();
            Change(Data.AttemptWon(won, at));
        }

        /// <summary>
        /// The attempt ended without a win: it is logged after a fail in analysis, which it waits for, but an end at that fail
        /// waits behind its analysis on a worker thread instead (<see cref="EndedAtAFail"/>, <see cref="EachFrame"/>).
        /// </summary>
        public void Ended(GameSession session, EndedBy endedBy)
        {
            NoLongerInPlay(session);
            UtcInstant at = _now();
            if (Data.FailToLog(session, endedBy).TryGet(out FailedAttempt? failed))
            {
                EndedAtAFail(new FailAt(session, failed.ActionCount), failed, endedBy, at);
                return;
            }

            WaitForTheFailInAnalysis();
            Change(Data.AttemptEnded(session, endedBy, at));
        }

        /// <summary>
        /// The navigator's offer book (P12 item 5): the fail offer reads the game session's counts from this data and moves
        /// them on, and its happenings are logged after any fail still in analysis.
        /// </summary>
        public IOfferBook Offers => _offers ??= new KeptOfferBook(() => Data, Change, _now, WaitForTheFailInAnalysis);

        /// <summary>
        /// The session's fail shows its card (P12 item 5): while the player chooses, the fail's cause is worked out on a
        /// worker, the fail screen's two solves already done, and its detail is logged at the fail once done, after an
        /// earlier fail's. Nothing without a log, or for the Example.
        /// </summary>
        public void FailShown(GameSession session, OfferFacts facts)
        {
            WaitForTheFailInAnalysis();
            if (Data.Log.HasValue && session.Record.HasValue && session.FailToAnalyse().TryGet(out FailedAttempt? failed))
            {
                _failInAnalysis = new FailInAnalysis(new FailAt(session, failed.ActionCount), _now(), _analyseWith(failed, facts));
                SettleTheFail();
            }
        }

        /// <summary>Nothing caught this exception of the game's (Q113). It goes into the log on the next frame, or before the app is in the background.</summary>
        /// <param name="logged">Its line in Unity's log, which has its type and its words.</param>
        /// <param name="stackTrace">The stack trace that the log has with it.</param>
        public void Erred(string logged, string stackTrace)
        {
            if (_errors.Count < MostErrorsWaiting)
            {
                _errors.Enqueue((UncaughtError.Of(logged, stackTrace), _now()));
            }
        }

        /// <summary>
        /// Each frame: the exceptions that nothing caught are logged, a fail whose analysis is done is logged, an analysis that
        /// threw rethrows its own exception here once, its detail unlogged, and a stall is logged when the attempt in play has one
        /// not yet told (<see cref="StallWatch"/>).
        /// </summary>
        public void EachFrame()
        {
            LogTheErrors();
            SettleTheFail();
            RethrowABrokenAnalysis();
            if (_inPlay is GameSession session && _stalls.IsUntold(session))
            {
                _stalls.Told(session);
                Change(Data.Stalled(session.Entry, _now()));
            }
        }

        /// <summary>
        /// The app went to the background, paused, or came back: the play clock stops or runs again, the counts follow,
        /// and going to the background sends the pending batches. Back in the foreground, no new write starts until the
        /// next time, though a write still out is reported; on a way that also goes in front, this is such a time.
        /// </summary>
        public void Paused(bool paused)
        {
            LogTheErrors();
            WaitForTheFailInAnalysis();
            Clock.Paused(paused);
            UtcInstant at = _now();
            if (paused)
            {
                Change(Data.Backgrounded(at));
                Send(at);
            }
            else
            {
                _sending = false;
                Change(Data.Foregrounded(at));
                SendInFront(at);
            }
        }

        /// <summary>The game lost or gained the focus, as under the notification shade: the play clock stops or runs again.</summary>
        public void Focused(bool focused) => Clock.Focused(focused);

        /// <summary>
        /// The player's answer on the consent screen, or Test data's withdrawal: it is kept in its file, or, when the file
        /// cannot be written, the earlier answer's file is deleted, so a later launch asks again rather than read an answer
        /// the player took back. "Send my play data" begins the log at once when the save names who plays. Withdrawal is
        /// final on this install, and a later answer changes nothing: it ends the log, owes an erase (in its file first, so
        /// a launch finishes what this run cannot), deletes the outbox's and the attempt counts' files, and asks the sink to
        /// delete everything it was sent: at once, or, while a write is out, once it is reported. The same follows when a
        /// player who shared stops, though they may share again.
        /// </summary>
        public void Answered(PlayDataConsent answer)
        {
            WaitForTheFailInAnalysis();
            PlayData before = Data;
            PlayData after = before.Answered(answer);
            if (ReferenceEquals(after, before))
            {
                return;
            }

            if (!_consent.Write(PlayDataConsentText.Write(answer)))
            {
                _ = _consent.Delete();
            }

            Data = after;
            if (after.IsWithdrawn || (before.SharedAs.HasValue && !after.IsCollected))
            {
                _sending = false;
                _eraseOwed = true;
                _ = _erase.Write("covered-lot-greybox-erase 1\n");
                _ = _outbox.Delete();
                _ = _attempts.Delete();
                EraseWhenFree();
            }

            UtcInstant at = _now();
            BeginWhenAwaited(at);
            SendInFront(at);
        }

        /// <summary>"Send my play data", under the notice the consent screen shows, at the phone's moment.</summary>
        public void SendMyPlayData() => Answered(new PlayDataConsent.Sending(PlayDataConsent.CurrentNotice, _now()));

        /// <summary>"Play without sending", under the notice the consent screen shows, at the phone's moment.</summary>
        public void PlayWithoutSending() => Answered(new PlayDataConsent.NotSending(PlayDataConsent.CurrentNotice, _now()));

        /// <summary>"Stop and delete": the withdrawal, at the phone's moment.</summary>
        public void StopAndDelete() => Answered(new PlayDataConsent.Withdrawn(_now()));

        /// <summary>The player shares how they play from now on (Q112), under an id made for this choice.</summary>
        public void Share() => Answered(new PlayDataConsent.Sharing(_route.NewPlayer(), PlayDataConsent.SharingNotice, _now()));

        /// <summary>The player does not share how they play, or no longer does.</summary>
        public void DoNotShare() => Answered(new PlayDataConsent.NotSending(PlayDataConsent.SharingNotice, _now()));

        /// <summary>
        /// The player has all that is kept of them online deleted (Q115): one who shares how they play no longer does, and what
        /// they shared is deleted with the rest. For anybody else this changes nothing.
        /// </summary>
        public void EndSharing()
        {
            if (Data.SharedAs.HasValue)
            {
                DoNotShare();
            }
        }

        /// <summary>The engine's fail analysis of the attempt, on a worker thread of the thread pool.</summary>
        private static Task<FailFacts> AnalyseOnAWorker(FailedAttempt failed) => Task.Run(() => failed.Analyse());

        private static Task<FailFacts> AnalyseWithOnAWorker(FailedAttempt failed, OfferFacts facts) => Task.Run(() => failed.AnalyseWith(facts));

        /// <summary>The value a kept file reads as: None for no file, and for one that does not read, which is logged as a warning.</summary>
        private static Option<T> Parsed<T>(KeptFile file, Func<string, Option<T>> read) => ParsedText(file, file.Read(), read);

        /// <summary>The value the file's text reads as: None for no text, and for text that does not read, which is logged as a warning.</summary>
        private static Option<T> ParsedText<T>(KeptFile file, Option<string> kept, Func<string, Option<T>> read)
        {
            if (!kept.TryGet(out string? text))
            {
                return Option.None<T>();
            }

            Option<T> value = read(text);
            if (!value.HasValue)
            {
                Debug.LogWarning("The file at " + file.Path + " does not read, so the game starts it afresh.");
            }

            return value;
        }

        /// <summary>The attempt counts the file's text holds: none for no text, and for text that does not read, which is logged as a warning.</summary>
        private AttemptCounts KeptAttempts(Option<string> kept) => ParsedText(_attempts, kept, AttemptCounts.Read).Or(AttemptCounts.None);

        /// <summary>
        /// The log begins when the player's play is to be logged and has none yet, once it is known whose it is. While the
        /// outbox's or the attempt counts' file is there but cannot be read, it waits for the next attempt, so a file
        /// held shut for a moment is never written over.
        /// </summary>
        private void BeginWhenAwaited(UtcInstant at)
        {
            if (!(Data.AwaitsLog
                && _build.TryGet(out BuildName build)
                && LoggedAs().TryGet(out TesterId tester)))
            {
                return;
            }

            Option<string> outbox = _outbox.Read();
            Option<string> attempts = _attempts.Read();
            if ((_outbox.Exists && !outbox.HasValue) || (_attempts.Exists && !attempts.HasValue))
            {
                return;
            }

            Change(Data.Begun(build, tester, KeptOutbox(outbox), KeptAttempts(attempts), at));
        }

        /// <summary>Whose play the log holds: that of the player who shares, under the id of that choice, or a tester's, whom the save names.</summary>
        private Option<TesterId> LoggedAs() =>
            Data.SharedAs.HasValue ? Data.SharedAs
            : _saves.Read().TryGet(out TestSave? save) ? PlayData.TesterIdOf(save.Player)
            : Option.None<TesterId>();

        /// <summary>The outbox the file's text holds: empty for no text, and for one that does not read, which is logged as a warning.</summary>
        private Outbox KeptOutbox(Option<string> kept)
        {
            if (!kept.TryGet(out string? text))
            {
                return Outbox.Empty;
            }

            FileLoadResult<Outbox> result = OutboxText.Read(text);
            switch (result)
            {
                case FileLoadResult<Outbox>.Loaded loaded:
                    return loaded.Value;
                case FileLoadResult<Outbox>.Invalid invalid:
                    FileProblem first = invalid.Problems[0];
                    Debug.LogWarning("The outbox at " + _outbox.Path + " does not read (" + first.Path + ": " + first.Message + "), so the play data starts from an empty one.");
                    return Outbox.Empty;
                default:
                    throw new UnknownEngineCaseException(result);
            }
        }

        /// <summary>The data after a change, with the file of each part that changed written.</summary>
        private void Change(PlayData after)
        {
            PlayData before = Data;
            Data = after;
            if (!ReferenceEquals(before.Counters, after.Counters))
            {
                KeepCounters();
            }

            if (!after.Log.TryGet(out PlayLog? log))
            {
                return;
            }

            if (!(before.Log.TryGet(out PlayLog? earlier) && ReferenceEquals(earlier.Outbox, log.Outbox)))
            {
                _ = _outbox.Write(OutboxText.Write(log.Outbox));
            }

            if (!(before.Log.TryGet(out PlayLog? older) && ReferenceEquals(older.Attempts, log.Attempts)))
            {
                _ = _attempts.Write(log.Attempts.ToText());
            }
        }

        private void KeepCounters() => _ = _counters.Write(PlayCountersText.Write(Data.Counters));

        /// <summary>
        /// Waits for the analysis of the fail in analysis, if any, to be done, without throwing, and settles the fail
        /// (<see cref="SettleTheFail"/>), so a happening after it is logged after it.
        /// </summary>
        private void WaitForTheFailInAnalysis()
        {
            if (_failInAnalysis is FailInAnalysis fail)
            {
                _ = Task.WaitAny(fail.Analysis);
                SettleTheFail();
            }
        }

        /// <summary>The session's attempt is over: the stall watch follows it no more.</summary>
        private void NoLongerInPlay(GameSession session)
        {
            if (ReferenceEquals(_inPlay, session))
            {
                _inPlay = null;
            }
        }

        /// <summary>
        /// The attempt ended at a fail, as the fail or given up on it (P12 item 6). Its end waits behind the fail's analysis
        /// when that runs, and is logged at once when the log has had the fail's detail; a fail it has not had, as its card
        /// never showed its facts, is analysed whole now, its end behind it.
        /// </summary>
        private void EndedAtAFail(FailAt fail, FailedAttempt failed, EndedBy endedBy, UtcInstant at)
        {
            if (_failInAnalysis is FailInAnalysis running && running.Fail.SameAs(fail))
            {
                _failInAnalysis = running.EndedAs(endedBy, at);
            }
            else
            {
                WaitForTheFailInAnalysis();
                if (_lastAnalysed is FailAt analysed && analysed.SameAs(fail))
                {
                    Change(Data.AttemptEnded(fail.Session, endedBy, at));
                    return;
                }

                _failInAnalysis = new FailInAnalysis(fail, at, _analyse(failed)).EndedAs(endedBy, at);
            }

            SettleTheFail();
        }

        /// <summary>
        /// Once the fail in analysis has its analysis done, its detail is logged with the facts found, at the moment of the
        /// fail, and then its attempt's end, if told; an analysis that threw leaves the detail unlogged and its exception
        /// for the next frame to rethrow (<see cref="EachFrame"/>), so no tap or button fails with the log. One still
        /// running goes on.
        /// </summary>
        private void SettleTheFail()
        {
            if (!(_failInAnalysis is FailInAnalysis fail) || !fail.Analysis.IsCompleted)
            {
                return;
            }

            _failInAnalysis = null;
            _lastAnalysed = fail.Fail;
            if (fail.Analysis.Status == TaskStatus.RanToCompletion)
            {
                Change(Data.FailAnalysed(fail.Fail.Session.Entry, fail.Analysis.Result, fail.At));
            }
            else
            {
                _brokenAnalysis = fail.Analysis;
            }

            if (fail.End.TryGet(out AttemptEnd? end))
            {
                Change(Data.AttemptEnded(fail.Fail.Session, end.EndedBy, end.At));
            }
        }

        private void LogTheErrors()
        {
            while (_errors.Count > 0)
            {
                (UncaughtError error, UtcInstant at) = _errors.Dequeue();
                Change(Data.Erred(error, at));
            }
        }

        /// <summary>Rethrows, once, the exception of an analysis that threw, as its own: Unity logs it, and play goes on.</summary>
        private void RethrowABrokenAnalysis()
        {
            if (_brokenAnalysis is Task<FailFacts> broken)
            {
                _brokenAnalysis = null;
                _ = broken.GetAwaiter().GetResult();
            }
        }

        /// <summary>
        /// Whether the sink is still to delete play data: as a withdrawal or the end of a sharing left it owed, and whenever it
        /// holds somebody's who does not share theirs now, so that nothing is forgotten though the note of it was lost.
        /// </summary>
        private bool IsEraseOwed => _eraseOwed || _route.HoldsAnyoneBut(Data.SharedAs);

        /// <summary>
        /// Asks the sink to delete everything it was sent when an erase is owed and nothing is out: no write, whose report
        /// asks again, and no erase.
        /// </summary>
        private void EraseWhenFree()
        {
            if (!IsEraseOwed || _writeOut || _erasing)
            {
                return;
            }

            _erasing = true;
            _route.Sink.DeleteEverything(Erased);
        }

        /// <summary>
        /// The sink's report on an erase: done, no erase is owed any more, and what waited for it goes; any other, the next
        /// launch asks again, and in front the next time that play data goes.
        /// </summary>
        private void Erased(SinkResult result)
        {
            _erasing = false;
            if (result == SinkResult.Done)
            {
                _eraseOwed = false;
                _ = _erase.Delete();
                WriteNext(_now());
            }
            else
            {
                Debug.LogWarning("The play data sent could not all be deleted yet; the next launch asks again.");
            }
        }

        /// <summary>Starts sending the pending batches (<see cref="WriteNext"/>).</summary>
        private void Send(UtcInstant at)
        {
            _sending = true;
            WriteNext(at);
        }

        /// <summary>The same while the game is in front, on a way that goes then too, with an erase still owed ahead of it.</summary>
        private void SendInFront(UtcInstant at)
        {
            if (_route.GoesInFront)
            {
                EraseWhenFree();
                Send(at);
            }
        }

        /// <summary>
        /// While sending, with no write out and no erase owed, starts the next: the oldest pending batch, within the day's
        /// writes; with none to start, the sending stops. A sink that reports at once makes this recursive through
        /// <see cref="Reported"/>, at most the day's writes deep.
        /// </summary>
        private void WriteNext(UtcInstant at)
        {
            if (!_sending || _writeOut || IsEraseOwed || !Data.Log.TryGet(out PlayLog? log) || log.Outbox.IsWriting)
            {
                return;
            }

            if (!log.Outbox.StartWrite(at, _route.WritesPerDay).TryGet(out StartedWrite? started))
            {
                _sending = false;
                return;
            }

            Change(Data.WithOutbox(started.Outbox));
            _writeOut = true;
            _route.Sink.Write(started.Write, result => Reported(started.Write, result));
        }

        /// <summary>
        /// The sink's report on a write: an erase owed is asked for now; otherwise the outbox takes it, and a write done
        /// sends the next, and any other stops the sending until the next time.
        /// </summary>
        private void Reported(PendingWrite write, SinkResult result)
        {
            _writeOut = false;
            if (IsEraseOwed)
            {
                EraseWhenFree();
                return;
            }

            if (!Data.Log.TryGet(out PlayLog? log))
            {
                return;
            }

            Change(Data.WithOutbox(log.Outbox.Reported(write, result)));
            if (result == SinkResult.Done)
            {
                WriteNext(_now());
            }
            else
            {
                _sending = false;
            }
        }

        /// <summary>
        /// A fail of an attempt: its session and the count of recorded actions that lost the level, as a session failing
        /// again after the spare or a rewind fails at another count, and given up on its card at the same one (P12 item 6).
        /// </summary>
        private sealed class FailAt
        {
            public FailAt(GameSession session, int actions)
            {
                Session = session;
                Actions = actions;
            }

            public GameSession Session { get; }

            public int Actions { get; }

            /// <summary>Whether the fail is the same one: the same session's, at the same count.</summary>
            public bool SameAs(FailAt other) => ReferenceEquals(Session, other.Session) && Actions == other.Actions;
        }

        /// <summary>How and when an attempt ended.</summary>
        private sealed class AttemptEnd
        {
            public AttemptEnd(EndedBy endedBy, UtcInstant at)
            {
                EndedBy = endedBy;
                At = at;
            }

            public EndedBy EndedBy { get; }

            public UtcInstant At { get; }
        }

        /// <summary>
        /// A fail whose engine analysis runs: the fail, the moment its detail is logged at, the analysis, and its attempt's
        /// end once told, which waits behind it.
        /// </summary>
        private sealed class FailInAnalysis
        {
            public FailInAnalysis(FailAt fail, UtcInstant at, Task<FailFacts> analysis)
                : this(fail, at, analysis, Option.None<AttemptEnd>())
            {
            }

            private FailInAnalysis(FailAt fail, UtcInstant at, Task<FailFacts> analysis, Option<AttemptEnd> end)
            {
                Fail = fail;
                At = at;
                Analysis = analysis;
                End = end;
            }

            public FailAt Fail { get; }

            public UtcInstant At { get; }

            public Task<FailFacts> Analysis { get; }

            /// <summary>The attempt's end at this fail; None while the attempt has not ended at it.</summary>
            public Option<AttemptEnd> End { get; }

            /// <summary>The same fail in analysis, its attempt ended as <paramref name="endedBy"/> says at <paramref name="at"/>.</summary>
            public FailInAnalysis EndedAs(EndedBy endedBy, UtcInstant at) => new FailInAnalysis(Fail, At, Analysis, Option.Some(new AttemptEnd(endedBy, at)));
        }
    }
}
