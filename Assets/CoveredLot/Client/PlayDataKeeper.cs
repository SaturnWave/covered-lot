using System;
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
    /// its attempt log. GameRoot tells it when the app goes to the background and back (<see cref="Paused"/>,
    /// <see cref="Focused"/>) and asks it every frame to watch the attempt in play for a stall.</description></item>
    /// <item><description>The log begins once the player has chosen to send and the save names who plays: at the launch,
    /// or at the first attempt after the code screen. Nothing is logged, kept or sent before; the counts are kept
    /// whatever the player chose, as the fail offer reads them.</description></item>
    /// <item><description>The outbox's batches go to the sink whenever the app goes to the background, the moment Android
    /// may stop it: oldest first, one write at a time, until none is pending, the day's writes are spent or a write is
    /// not done. A batch left pending waits for the next time; none is lost, as the outbox's file keeps it. The sink
    /// reports on the main thread.</description></item>
    /// <item><description>The consent screen and the menu's withdrawal, which come with the design, give it the player's
    /// answer (<see cref="Answered"/>). A withdrawal is final on this install. It deletes the play data on the phone at
    /// once and asks the sink to delete everything it was sent, once no write is out. The erase is owed, in a file of its
    /// own, until the sink reports it done, and each launch asks for an erase still owed, so one stopped half-way or
    /// refused is finished.</description></item>
    /// <item><description>A file that cannot be kept is logged as an error and the game goes on, so no tap or button
    /// fails with it.</description></item>
    /// </list>
    /// </summary>
    public sealed class PlayDataKeeper : IAttemptLog
    {
        public const string CountersFileName = "greybox-counters.txt";
        public const string ConsentFileName = "greybox-consent.txt";
        public const string OutboxFileName = "greybox-outbox.json";
        public const string AttemptsFileName = "greybox-attempts.txt";

        /// <summary>The file that is there while an erase is owed: from a withdrawal until the sink reports its erase done.</summary>
        public const string EraseFileName = "greybox-erase.txt";

        /// <summary>The folder beside the save where the sink tied to no destination keeps the envelopes.</summary>
        public const string SinkFolderName = "play-data";

        private readonly KeptFile _counters;
        private readonly KeptFile _consent;
        private readonly KeptFile _outbox;
        private readonly KeptFile _attempts;
        private readonly KeptFile _erase;
        private readonly ITestSaves _saves;

        /// <summary>The build the batches are sent under; None when the app's version names none, and then nothing is logged.</summary>
        private readonly Option<BuildName> _build;

        private readonly IAnalyticsSink _sink;

        /// <summary>Reads the phone's clock, as a UTC moment.</summary>
        private readonly Func<UtcInstant> _now;

        private readonly StallWatch _stalls = new StallWatch();

        /// <summary>The session whose attempt is under way; null while none is.</summary>
        private GameSession? _inPlay;

        /// <summary>Whether the pending batches are being sent: a write done starts the next.</summary>
        private bool _sending;

        /// <summary>Whether a write was handed to the sink and is not reported yet, whatever log it belonged to.</summary>
        private bool _writeOut;

        /// <summary>Whether an erase is owed: from a withdrawal until the sink reports its erase done.</summary>
        private bool _eraseOwed;

        /// <summary>Whether an erase was handed to the sink and is not reported yet.</summary>
        private bool _erasing;

        /// <param name="folder">The folder of the save, which keeps the play data's files beside it.</param>
        /// <param name="build">The build the batches are sent under; None logs nothing.</param>
        /// <param name="clock">The play clock the navigator's sessions read.</param>
        /// <param name="sink">Where the outbox's batches go.</param>
        /// <param name="now">Reads the phone's clock.</param>
        public PlayDataKeeper(string folder, Option<BuildName> build, FrontPlayClock clock, IAnalyticsSink sink, Func<UtcInstant> now)
        {
            _counters = new KeptFile(folder, CountersFileName, "game-session counts");
            _consent = new KeptFile(folder, ConsentFileName, "consent's answer");
            _outbox = new KeptFile(folder, OutboxFileName, "outbox");
            _attempts = new KeptFile(folder, AttemptsFileName, "attempt counts");
            _erase = new KeptFile(folder, EraseFileName, "erase owed");
            _saves = new FileTestSaves(folder);
            _build = build;
            _sink = sink;
            _now = now;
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
        }

        /// <summary>The play clock the navigator's sessions read: it runs only while the game is in front with the board in view.</summary>
        public FrontPlayClock Clock { get; }

        /// <summary>The play data as it stands.</summary>
        public PlayData Data { get; private set; }

        /// <summary>
        /// The game's play data, in the save's folder (Application.persistentDataPath), under the build the app's version
        /// names, on the phone's steady clock and its UTC clock, with the sink tied to no destination in
        /// <see cref="SinkFolderName"/>.
        /// </summary>
        public static PlayDataKeeper Open(string folder, string version)
        {
            Option<BuildName> build = BuildName.Parse(version);
            if (!build.HasValue)
            {
                Debug.LogWarning("The app's version \"" + version + "\" names no build, so no play data is logged.");
            }

            var steady = System.Diagnostics.Stopwatch.StartNew();
            var clock = new FrontPlayClock(() => steady.ElapsedMilliseconds);
            return new PlayDataKeeper(folder, build, clock, new PhoneFolderSink(System.IO.Path.Combine(folder, SinkFolderName)), PhoneNow);
        }

        /// <summary>
        /// An attempt starts at the player's tap with the board in view, so the game has the focus and no sheet covers the
        /// board: a focus regained without Unity telling it (the Android keyboard can swallow the event), or a cover a
        /// screen left without telling its end, no longer holds the play clock from here.
        /// </summary>
        public void Started(GameSession session)
        {
            Clock.Focused(true);
            Clock.BoardCovered(false);
            UtcInstant at = _now();
            BeginWhenAwaited(at);
            _inPlay = session;
            Change(Data.AttemptStarted(session.Entry, at));
        }

        public void Ended(GameSession session, EndedBy endedBy)
        {
            if (ReferenceEquals(_inPlay, session))
            {
                _inPlay = null;
            }

            Change(Data.AttemptEnded(session, endedBy, _now()));
        }

        /// <summary>Logs a stall when the attempt in play has one not yet told (<see cref="StallWatch"/>).</summary>
        public void WatchForStalls()
        {
            if (_inPlay is GameSession session && _stalls.IsUntold(session))
            {
                _stalls.Told(session);
                Change(Data.Stalled(session.Entry, _now()));
            }
        }

        /// <summary>
        /// The app went to the background, paused, or came back: the play clock stops or runs again, the counts follow,
        /// and going to the background sends the pending batches. Back in the foreground, no new write starts until the
        /// next time, though a write still out is reported.
        /// </summary>
        public void Paused(bool paused)
        {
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
            }
        }

        /// <summary>The game lost or gained the focus, as under the notification shade: the play clock stops or runs again.</summary>
        public void Focused(bool focused) => Clock.Focused(focused);

        /// <summary>
        /// The player's answer on the consent screen, or the menu's withdrawal: it is kept in its file, or, when the file
        /// cannot be written, the earlier answer's file is deleted, so a later launch asks again rather than read an answer
        /// the player took back. "Send my play data" begins the log at once when the save names who plays. Withdrawal is
        /// final on this install, and a later answer changes nothing: it ends the log, owes an erase (in its file first, so
        /// a launch finishes what this run cannot), deletes the outbox's and the attempt counts' files, and asks the sink to
        /// delete everything it was sent: at once, or, while a write is out, once it is reported.
        /// </summary>
        public void Answered(PlayDataConsent answer)
        {
            if (Data.IsWithdrawn)
            {
                return;
            }

            if (!_consent.Write(PlayDataConsentText.Write(answer)))
            {
                _ = _consent.Delete();
            }

            Data = Data.Answered(answer);
            if (Data.IsWithdrawn)
            {
                _sending = false;
                _eraseOwed = true;
                _ = _erase.Write("covered-lot-greybox-erase 1\n");
                _ = _outbox.Delete();
                _ = _attempts.Delete();
                EraseWhenFree();
            }

            BeginWhenAwaited(_now());
        }

        /// <summary>The phone's clock as a UTC moment, never before 1970.</summary>
        private static UtcInstant PhoneNow() => new UtcInstant(Math.Max(0L, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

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
        /// The log begins when the player chose to send and has none yet, once the save names who plays. While the
        /// outbox's or the attempt counts' file is there but cannot be read, it waits for the next attempt, so a file
        /// held shut for a moment is never written over.
        /// </summary>
        private void BeginWhenAwaited(UtcInstant at)
        {
            if (!(Data.AwaitsLog && _build.TryGet(out BuildName build) && _saves.Read().TryGet(out TestSave? save)))
            {
                return;
            }

            Option<string> outbox = _outbox.Read();
            Option<string> attempts = _attempts.Read();
            if ((_outbox.Exists && !outbox.HasValue) || (_attempts.Exists && !attempts.HasValue))
            {
                return;
            }

            Change(Data.Begun(build, PlayData.TesterIdOf(save.Player), KeptOutbox(outbox), KeptAttempts(attempts), at));
        }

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
        /// Asks the sink to delete everything it was sent when an erase is owed and nothing is out: no write, whose report
        /// asks again, and no erase.
        /// </summary>
        private void EraseWhenFree()
        {
            if (!_eraseOwed || _writeOut || _erasing)
            {
                return;
            }

            _erasing = true;
            _sink.DeleteEverything(Erased);
        }

        /// <summary>The sink's report on an erase: done, no erase is owed any more; any other, the next launch asks again.</summary>
        private void Erased(SinkResult result)
        {
            _erasing = false;
            if (result == SinkResult.Done)
            {
                _eraseOwed = false;
                _ = _erase.Delete();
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

        /// <summary>
        /// While sending, with no write out and no erase owed, starts the next: the oldest pending batch, within the day's
        /// writes; with none to start, the sending stops. A sink that reports at once makes this recursive through
        /// <see cref="Reported"/>, at most the day's writes deep.
        /// </summary>
        private void WriteNext(UtcInstant at)
        {
            if (!_sending || _writeOut || _eraseOwed || !Data.Log.TryGet(out PlayLog? log) || log.Outbox.IsWriting)
            {
                return;
            }

            if (!log.Outbox.StartWrite(at, PlayData.WritesPerDay).TryGet(out StartedWrite? started))
            {
                _sending = false;
                return;
            }

            Change(Data.WithOutbox(started.Outbox));
            _writeOut = true;
            _sink.Write(started.Write, result => Reported(started.Write, result));
        }

        /// <summary>
        /// The sink's report on a write: an erase owed is asked for now; otherwise the outbox takes it, and a write done
        /// sends the next, and any other stops the sending until the next time.
        /// </summary>
        private void Reported(PendingWrite write, SinkResult result)
        {
            _writeOut = false;
            if (_eraseOwed)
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
    }
}
