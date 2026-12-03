using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;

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
    /// time since the one before, which the play clock the session was made with gives.
    /// </summary>
    public sealed class GameSession
    {
        private readonly JamRules _rules;
        private readonly Attempt<LotState, Exit, ExitRejection> _attempt;
        private readonly IPlayClock _clock;

        /// <summary>The actions the attempt applied, in order: the record's (illegal taps are never recorded).</summary>
        private readonly List<RecordAction<Exit>> _actions = new List<RecordAction<Exit>>();

        /// <summary>The play clock's reading at the last recorded action, or at the session's start before the first.</summary>
        private ElapsedMs _lastAction;

        /// <summary>What the session does once, when the tap that wins the level has been played (P12: a tester's progress).</summary>
        private readonly Action _won;

        /// <summary>The pencil marks on each vehicle's cover, by its PieceId; none in a new session (P12 item 4).</summary>
        private readonly MarkedColours[] _marks;

        /// <summary>A session on a stopped play clock that does nothing on a win: the par-path replay's and the tests'.</summary>
        public GameSession(CatalogueEntry entry)
            : this(entry, StoppedClock.Instance, won: () => { })
        {
        }

        /// <param name="entry">The entry the session plays.</param>
        /// <param name="clock">The play clock the record's times come from, read once now and once at each recorded action.</param>
        /// <param name="won">What to do once, right after the tap that wins the level.</param>
        public GameSession(CatalogueEntry entry, IPlayClock clock, Action won)
        {
            Entry = entry;
            _won = won;
            _clock = clock;
            _lastAction = clock.Elapsed;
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
        /// The attempt so far as the pc-record contract (format 1) records it: Jam, Campaign, the level's reference, the
        /// rules version of the level texts, and each action the attempt applied, a move for each vehicle that left and the
        /// Insight, with the play time since the action before it, the first since the session began. None for the Example,
        /// which belongs to no pack.
        /// </summary>
        public Option<ActionRecord<Exit>> Record =>
            Entry.Reference.TryGet(out LevelRef? level)
                ? Option.Some(new ActionRecord<Exit>(GameKind.Jam, PlayMode.Campaign, level, LotText.RulesVersion, ReadOnlyArray.CopyOf(_actions)))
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
            LastTap = _attempt.Move(new Exit(piece)) switch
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
                _actions.Add(new RecordAction<Exit>.Move(new Exit(piece), SinceLastAction()));
            }

            bool wasWon = Outcome is Outcome.Won;
            Outcome = _attempt.Outcome;
            if (!wasWon && Outcome is Outcome.Won)
            {
                _won();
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
        /// Shows the vehicle's colour through its cover with the attempt's one Insight (CoveredLot.md, "Insight"; P12 item
        /// 4). The engine allows it while the level is in play, on a vehicle still under a cover not yet seen, once per
        /// attempt, and refuses any other without spending it. The rules do not change: the vehicle keeps its cover, and the
        /// screen shows its tile in its colour. Returns whether the colour was shown. The vehicle must be one of the level's.
        /// </summary>
        public bool UseInsight(PieceId piece)
        {
            var cover = new HiddenCell(piece.Value);
            bool shown = _attempt.UseInsight(cover) is StepResult<ExitRejection>.Done;
            if (shown)
            {
                _actions.Add(new RecordAction<Exit>.UseInsight(cover, SinceLastAction()));
            }

            return shown;
        }

        /// <summary>
        /// Marks the colour on the vehicle's cover with the pencil, or takes the mark off when it is there (P12 item 4): only
        /// while the level is in play and the screen shows the vehicle covered, and only for a colour of the level's
        /// vehicles. Otherwise the marks stay as they are. Returns whether they changed. Marks never reach the engine: they
        /// are free and change no rule.
        /// </summary>
        public bool ToggleMark(PieceId piece, ColourId colour)
        {
            bool canMark = Outcome is Outcome.InPlay && IsShownCovered(piece) && IsAColourOfTheLevel(colour);
            if (canMark)
            {
                _marks[piece.Value] = _marks[piece.Value].Toggled(colour);
            }

            return canMark;
        }

        /// <summary>The play time since the last recorded action, which this action now becomes; never below zero.</summary>
        private ElapsedMs SinceLastAction()
        {
            ElapsedMs now = _clock.Elapsed;
            var since = new ElapsedMs(Math.Max(0, now.Value - _lastAction.Value));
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
