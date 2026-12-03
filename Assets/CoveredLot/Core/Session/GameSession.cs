using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using SharedClient.Analytics;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// One attempt at the level of a catalogue entry (design section 8.2): the engine's Attempt over JamRules, in Campaign
    /// mode. A tap goes to the engine, which decides whether the vehicle leaves, what blocks it, which bay it takes, which
    /// sets clear, which covers lift and whether the level is won or failed. The session keeps only what the screen shows of
    /// the attempt: the last tap's feedback, the peak of bays in use, the outcome and which vehicles are shown covered,
    /// and the player's pencil marks on the covers, which the engine never sees. It has no retry: Again, Retry and Restart
    /// each make a new session, with a fresh attempt, nothing seen yet and no marks, so every cover comes back (design
    /// section 7; Q42). It keeps the attempt's record too (P12 item 8): each action the attempt applied, with the play
    /// time since the one before, which the play clock the session was made with gives; and the player's last touch of
    /// the level, from which a stall is told. Once the level is won or failed, nothing the play log reads of the attempt
    /// changes: the engine and the session refuse every later move, mark and Insight, and the play time stops at the tap
    /// that ended it, so the log may write the end once the fail analysis has run (<see cref="FailToAnalyse"/>).
    /// </summary>
    public sealed class GameSession
    {
        private readonly JamRules _rules;
        private readonly Attempt<LotState, Exit, ExitRejection> _attempt;
        private readonly IPlayClock _clock;

        /// <summary>The actions the attempt applied, in order: the record's (illegal taps are never recorded).</summary>
        private readonly List<RecordAction<Exit>> _actions = new List<RecordAction<Exit>>();

        /// <summary>The play clock's reading when the session began.</summary>
        private readonly ElapsedMs _began;

        /// <summary>The play clock's reading at the last recorded action, or at the session's start before the first.</summary>
        private ElapsedMs _lastAction;

        /// <summary>The play clock's reading at the tap that won or failed the level; None while it is in play.</summary>
        private Option<ElapsedMs> _endedAt;

        /// <summary>The pencil marks put on covers in this attempt; one taken off again still counts.</summary>
        private int _marksPlaced;

        /// <summary>
        /// What the session does once, when the tap that wins or fails the level has been played, with the outcome (P12: a
        /// tester's progress; item 8: the attempt's end).
        /// </summary>
        private readonly Action<Outcome> _ended;

        /// <summary>The pencil marks on each vehicle's cover, by its PieceId; none in a new session (P12 item 4).</summary>
        private readonly MarkedColours[] _marks;

        /// <summary>A session on a stopped play clock that does nothing when the level ends: the par-path replay's and the tests'.</summary>
        public GameSession(CatalogueEntry entry)
            : this(entry, StoppedClock.Instance, ended: _ => { })
        {
        }

        /// <param name="entry">The entry the session plays.</param>
        /// <param name="clock">The play clock the record's times come from, read once now and once at each recorded action.</param>
        /// <param name="ended">What to do once, right after the tap that wins or fails the level, with the outcome.</param>
        public GameSession(CatalogueEntry entry, IPlayClock clock, Action<Outcome> ended)
        {
            Entry = entry;
            _ended = ended;
            _clock = clock;
            _began = clock.Elapsed;
            _lastAction = _began;
            LastTouch = _began;
            _rules = new JamRules(entry.Level);
            _attempt = new Attempt<LotState, Exit, ExitRejection>(_rules, _rules.Start, PlayMode.Campaign);
            Outcome = _attempt.Outcome;
            LastTap = new TapFeedback.None();
            _marks = new MarkedColours[entry.Level.VehicleCount];
        }

        /// <summary>The catalogue entry this session plays: its title, its slot, its level and its par.</summary>
        public CatalogueEntry Entry { get; }

        /// <summary>The attempt's current state: which vehicles have left the lot and what waits in the bays.</summary>
        public LotState State => _attempt.Current;

        /// <summary>
        /// Whether the attempt is in play, won or failed. The session reads it from the attempt once when it starts and once
        /// after each tap, because each read of the attempt's own Outcome evaluates the state again.
        /// </summary>
        public Outcome Outcome { get; private set; }

        /// <summary>The most bays in use at once so far in this attempt; no bays before the first move.</summary>
        public Peak Peak { get; private set; }

        /// <summary>What the last tap did; None before the first tap.</summary>
        public TapFeedback LastTap { get; private set; }

        /// <summary>
        /// The longest gap a recorded action keeps since the one before: a day, the most the engine's record reader accepts
        /// (RecordJson keeps its limit private, so a test pins this one against the reader). A longer gap, a phone left on
        /// the play screen, is recorded as a day.
        /// </summary>
        public const long LongestGapMs = 86_400_000L;

        /// <summary>
        /// The play time since the session began, by its play clock, until the tap that won or failed the level, after
        /// which it no longer changes; never below zero.
        /// </summary>
        public ElapsedMs PlayTime => new ElapsedMs(Math.Max(0, (_endedAt.TryGet(out ElapsedMs end) ? end : _clock.Elapsed).Value - _began.Value));

        /// <summary>
        /// How long the level in play may go untouched before the player is stalled, in play time: the schema's stall is
        /// "idle over 20 s with legal moves left" (shared-design.md §5).
        /// </summary>
        public const long StallAfterMs = 20_000L;

        /// <summary>
        /// The play clock's reading at the player's last touch of the level: a tap, a pencil mark or the Insight, whether
        /// or not it changed anything, or any other touch of the play screen its view tells (<see cref="Touched"/>); the
        /// session's start before the first. An Insight carried over from an earlier attempt is no touch.
        /// </summary>
        public ElapsedMs LastTouch { get; private set; }

        /// <summary>
        /// Whether the player is stalled now: the level is in play, so a legal move is left (the engine fails a level
        /// with none), and it has gone untouched for more than <see cref="StallAfterMs"/> of play time. The play clock
        /// stands still while the game is not in front and while a view such as the Rules view covers the board, so
        /// neither time away nor time spent reading the rules counts as idle.
        /// </summary>
        public bool IsStalled => Outcome is Outcome.InPlay && _clock.Elapsed.Value - LastTouch.Value > StallAfterMs;

        /// <summary>The vehicles the player has sent out in this attempt: one for each move the record holds.</summary>
        public MoveCount MovesMade => new MoveCount(_actions.Count(action => action is RecordAction<Exit>.Move));

        /// <summary>The pencil marks the player has put on covers in this attempt; a mark taken off again still counts.</summary>
        public MarkCount MarksPlaced => new MarkCount(_marksPlaced);

        /// <summary>Whether the player used the level's Insight in this attempt, not counting one carried over from an earlier attempt.</summary>
        public bool InsightUsedByPlayer { get; private set; }

        /// <summary>
        /// The attempt so far as the pc-record contract (format 1) records it: Jam, Campaign, the level's reference, the
        /// rules version of the level texts, and each action the attempt applied, a move for each vehicle that left and the
        /// Insight, with the play time since the action before it, the first since the session began, at most
        /// <see cref="LongestGapMs"/>. None for the Example, which belongs to no pack.
        /// </summary>
        public Option<ActionRecord<Exit>> Record =>
            Entry.Listing.TryGet(out LevelListing? listing)
                ? Option.Some(new ActionRecord<Exit>(GameKind.Jam, PlayMode.Campaign, listing.Reference, LotText.RulesVersion, ReadOnlyArray.CopyOf(_actions)))
                : Option.None<ActionRecord<Exit>>();

        /// <summary>
        /// Taps the vehicle, and the engine's attempt tries to drive it out. A vehicle that leaves gives Moved, with the
        /// move's events, and the peak rises to the bays in use as it parks when that is more. A vehicle with something on
        /// its path gives Bumped, with its first blocker, and the attempt stays as it was. A tap on a vehicle that has left
        /// or that the level lacks, and any tap once the level is over, gives Ignored. The session then reads the outcome
        /// once. Returns the feedback, which LastTap holds until the next tap.
        /// </summary>
        /// <remarks>
        /// Once the level is failed, the engine's rules answer each tap with Illegal(NotInPlay); once it is won, the attempt
        /// refuses the tap (Refused, with ActionAfterEnd: Attempt.Move refuses nothing else, and the session never
        /// concedes). Both mean that the level is over. The discard arm stands for a case a later engine may add, which the
        /// pin tests catch at the next sync.
        /// </remarks>
        public TapFeedback Tap(PieceId piece)
        {
            // The clock is read before the engine moves, and the move recorded before anything else can throw, so the record
            // never misses a move the attempt made.
            ElapsedMs now = _clock.Elapsed;
            LastTouch = now;
            StepResult<ExitRejection> step = _attempt.Move(new Exit(piece));
            if (step is StepResult<ExitRejection>.Done)
            {
                _actions.Add(new RecordAction<Exit>.Move(new Exit(piece), SinceLastAction(now)));
            }

            LastTap = step switch
            {
                StepResult<ExitRejection>.Done done => new TapFeedback.Moved(piece, done.Events),
                StepResult<ExitRejection>.Illegal { Reason: ExitRejection.Blocked blocked } => new TapFeedback.Bumped(piece, blocked.By),
                StepResult<ExitRejection>.Illegal { Reason: ExitRejection.NotInLot } => new TapFeedback.Ignored(piece, IgnoredTap.NotInLot),
                StepResult<ExitRejection>.Illegal { Reason: ExitRejection.NotInPlay } => new TapFeedback.Ignored(piece, IgnoredTap.LevelOver),
                StepResult<ExitRejection>.Refused => new TapFeedback.Ignored(piece, IgnoredTap.LevelOver),
                var other => throw new UnknownEngineCaseException(other),
            };
            if (LastTap is TapFeedback.Moved moved)
            {
                Peak = PeakAfter(Peak, moved.Events);
            }

            bool wasInPlay = Outcome is Outcome.InPlay;
            Outcome = _attempt.Outcome;
            if (wasInPlay && !(Outcome is Outcome.InPlay))
            {
                _endedAt = Option.Some(now);
                _ended(Outcome);
            }

            return LastTap;
        }

        /// <summary>
        /// Whether the screen shows the vehicle covered: it is still under its cover in this state, and its cover has not
        /// been seen in this attempt (the engine's playtest, PlaySession.IsCovered). The vehicle must be one of the level's.
        /// </summary>
        public bool IsShownCovered(PieceId piece) =>
            _rules.IsCovered(State, piece) && !_attempt.Seen.Contains(new HiddenCell(piece.Value));

        /// <summary>The pencil marks on the vehicle's cover, which stay once it has left; none until the player marks one. The vehicle must be one of the level's.</summary>
        public MarkedColours MarksOn(PieceId piece) => _marks[piece.Value];

        /// <summary>Whether this attempt's Insight is spent: the engine allows one per attempt (Q28).</summary>
        public bool InsightUsed => _attempt.InsightUsed;

        /// <summary>
        /// The attempt as it failed, kept apart for the engine's fail analysis (P12 item 8, shared §5's fail_detail;
        /// <see cref="FailedAttempt"/>), which may then run on another thread: the engine replays the actions the attempt
        /// applied to the same state. None while the level is in play or won, as that replay tells.
        /// </summary>
        public Option<FailedAttempt> FailToAnalyse() => FailedAttempt.Replayed(Entry.Level, PlayMode.Campaign, ReadOnlyArray.CopyOf(_actions));

        /// <summary>
        /// Shows the vehicle's colour through its cover with the attempt's one Insight (CoveredLot.md, "Insight"; P12 item
        /// 4). The engine allows it while the level is in play, on a vehicle still under a cover not yet seen, once per
        /// attempt, and refuses any other without spending it. The rules do not change: the vehicle keeps its cover, and the
        /// screen shows its tile in its colour. Returns whether the colour was shown. The vehicle must be one of the level's.
        /// </summary>
        public bool UseInsight(PieceId piece)
        {
            ElapsedMs now = _clock.Elapsed;
            LastTouch = now;
            bool shown = ShowThroughCover(piece, now);
            InsightUsedByPlayer |= shown;
            return shown;
        }

        /// <summary>
        /// Shows the vehicle's colour through its cover with the Insight the level used in an earlier attempt (Q42), as
        /// <see cref="UseInsight"/> does: the record keeps it, since the engine replays it, but it is not the player's
        /// Insight of this attempt. Returns whether the colour was shown.
        /// </summary>
        public bool CarryInsight(PieceId piece) => ShowThroughCover(piece, _clock.Elapsed);

        /// <summary>
        /// A touch of the play screen that is no move, pencil mark or Insight, which the views tell (the design's surfaces,
        /// as HANDOFF's merge to-do lists them): every press on a piece while the level is in play, which the stage tells,
        /// so that the presses that end in no tap count too (a press that only shows the hint, a slide into its blocker and
        /// back home, a release before the slide arms or after it is held too long, a press in Tap mode that moved, a press
        /// on a piece that the Insight's picking or the Mark mode cannot take, a second finger); the Insight's picking or
        /// the Mark mode switched on or off; a ledger pill; the mark sheet opened at a piece, or closed with its DONE; and
        /// the Rules view opened or closed over a level in play. It changes nothing in the attempt or its record; like a
        /// tap, it shows the player active at that moment, and the idle time runs again from it. The mark sheet is the
        /// pencil wheel, a tool of play: the play clock runs while it is open.
        /// </summary>
        public void Touched() => LastTouch = _clock.Elapsed;

        /// <summary>
        /// Marks the colour on the vehicle's cover with the pencil, or takes the mark off when it is there (P12 item 4): only
        /// while the level is in play and the screen shows the vehicle covered, and only for a colour of the level's
        /// vehicles. Otherwise the marks stay as they are. Returns whether they changed. Marks never reach the engine: they
        /// are free and change no rule.
        /// </summary>
        public bool ToggleMark(PieceId piece, ColourId colour)
        {
            LastTouch = _clock.Elapsed;
            bool canMark = Outcome is Outcome.InPlay && IsShownCovered(piece) && IsAColourOfTheLevel(colour);
            if (canMark)
            {
                _marks[piece.Value] = _marks[piece.Value].Toggled(colour);
                _marksPlaced = _marks[piece.Value].Contains(colour) ? _marksPlaced + 1 : _marksPlaced;
            }

            return canMark;
        }

        /// <summary>
        /// Shows the vehicle's colour through its cover with the attempt's Insight, and records it, with the play clock's
        /// reading <paramref name="now"/>, when the engine allows it.
        /// </summary>
        private bool ShowThroughCover(PieceId piece, ElapsedMs now)
        {
            var cover = new HiddenCell(piece.Value);
            bool shown = _attempt.UseInsight(cover) is StepResult<ExitRejection>.Done;
            if (shown)
            {
                _actions.Add(new RecordAction<Exit>.UseInsight(cover, SinceLastAction(now)));
            }

            return shown;
        }

        /// <summary>
        /// The play time from the last recorded action to <paramref name="now"/>, when this action is recorded and becomes the
        /// last: never below zero, and at most <see cref="LongestGapMs"/>.
        /// </summary>
        private ElapsedMs SinceLastAction(ElapsedMs now)
        {
            var since = new ElapsedMs(Math.Min(LongestGapMs, Math.Max(0, now.Value - _lastAction.Value)));
            _lastAction = now;
            return since;
        }

        private bool IsAColourOfTheLevel(ColourId colour)
        {
            foreach (Vehicle vehicle in Entry.Level.Vehicles)
            {
                if (vehicle.Colour == colour)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The peak after a move with these events: the vehicle that exited parked in the bay its Exited event names, and
        /// every other kind of event leaves the peak as it is. Every kind is named, so that a kind a later engine adds
        /// reaches the discard arm instead of passing unseen; the pin tests catch it at the next sync first.
        /// </summary>
        private static Peak PeakAfter(Peak peak, ReadOnlyArray<PuzzleEvent> events)
        {
            Peak after = peak;
            foreach (PuzzleEvent item in events)
            {
                after = item switch
                {
                    PuzzleEvent.Exited exited => after.Including(exited.Slot),
                    PuzzleEvent.CoverLifted or PuzzleEvent.SetCleared or PuzzleEvent.SpareAdded or PuzzleEvent.Rewound
                        or PuzzleEvent.Won or PuzzleEvent.Failed => after,
                    var other => throw new UnknownEngineCaseException(other),
                };
            }

            return after;
        }
    }
}
