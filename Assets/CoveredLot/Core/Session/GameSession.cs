using System;
using System.Collections.Generic;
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
    /// mode, or in the Daily Lot's, where nothing may help the player (K7). A tap goes to the engine, which decides whether
    /// the vehicle leaves, what blocks it, which bay it takes, which sets clear, which covers lift and whether the level is
    /// won or failed. The session keeps only what the screen shows of the attempt: the last tap's feedback, the peak of bays
    /// in use, the outcome and which vehicles are shown covered, and the player's pencil marks on the covers, which the
    /// engine never sees. It has no retry: Again, Retry and Restart each make a new session, with a fresh attempt, nothing
    /// seen yet and no marks, so every cover comes back (design section 7; Q42). A fail may go on with what the fail screen
    /// sells (P12 item 5): the attempt's one spare bay, or a rewind of up to <see cref="RewindLimit"/> moves, after which
    /// the level is in play again. The player may give the level up, in play or on a fail (P12 item 6,
    /// <see cref="Concede"/>), which ends the attempt. It keeps the attempt's record too (P12 item 8): each action the
    /// attempt applied, with the play time since the one before, which the play clock the session was made with gives; and
    /// the player's last touch of the level, from which a stall is told. While the level is won, failed or given up, nothing
    /// the play log reads of the attempt changes: the engine and the session refuse every move, mark and Insight, and the
    /// play time stops at the tap that ended it, or at the concede in play, leaving out the time on a fail the attempt then
    /// went on from, so the log may write the end once the fail analysis has run (<see cref="FailToAnalyse"/>).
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

        /// <summary>The play clock's reading at the tap that won or failed the level, or at its concede in play; None while it is in play.</summary>
        private Option<ElapsedMs> _endedAt;

        /// <summary>The play time spent on fails the attempt went on from, with the spare or a rewind, which the play time leaves out.</summary>
        private long _onFailsMs;

        /// <summary>The pencil marks put on covers in this attempt; one taken off again still counts.</summary>
        private int _marksPlaced;

        /// <summary>
        /// What the session does each time a tap wins or fails the level, right after it has been played, with the outcome
        /// (P12: a tester's progress; item 5: the fail screen; item 8: the attempt's end). A fail the attempt goes on from
        /// may be followed by a later end.
        /// </summary>
        private readonly Action<Outcome> _ended;

        /// <summary>The pencil marks on each vehicle's cover, by its PieceId; none in a new session (P12 item 4).</summary>
        private readonly MarkedColours[] _marks;

        /// <summary>A session on a stopped play clock that does nothing when the level ends: the par-path replay's and the tests'.</summary>
        public GameSession(CatalogueEntry entry)
            : this(entry, StoppedClock.Instance, ended: _ => { })
        {
        }

        /// <summary>A session of the campaign, whose fail may go on with a spare or a rewind, and which has an Insight.</summary>
        /// <param name="entry">The entry the session plays.</param>
        /// <param name="clock">The play clock the record's times come from, read once now and once at each recorded action.</param>
        /// <param name="ended">What to do right after each tap that wins or fails the level, with the outcome.</param>
        public GameSession(CatalogueEntry entry, IPlayClock clock, Action<Outcome> ended)
            : this(entry, PlayMode.Campaign, clock, ended)
        {
        }

        /// <param name="entry">The entry the session plays.</param>
        /// <param name="mode">The attempt's mode. In any but Campaign the engine refuses the Insight, the spare and a rewind (K7), so a fail ends the attempt.</param>
        /// <param name="clock">The play clock the record's times come from, read once now and once at each recorded action.</param>
        /// <param name="ended">What to do right after each tap that wins or fails the level, with the outcome.</param>
        public GameSession(CatalogueEntry entry, PlayMode mode, IPlayClock clock, Action<Outcome> ended)
        {
            Entry = entry;
            _ended = ended;
            _clock = clock;
            _began = clock.Elapsed;
            _lastAction = _began;
            LastTouch = _began;
            _rules = new JamRules(entry.Level);
            _attempt = new Attempt<LotState, Exit, ExitRejection>(_rules, _rules.Start, mode);
            Outcome = _attempt.Outcome;
            LastTap = new TapFeedback.None();
            _marks = new MarkedColours[entry.Level.VehicleCount];
        }

        /// <summary>
        /// The session that goes on with an attempt the phone kept (<see cref="Kept"/>): its moves are played again at once,
        /// keeping their times, and the pencil marks are back on their covers. The play time, the marks placed and the last
        /// touch count from now on. None when the level cannot go on from what was kept: an action is not a move the level
        /// allows there, the level is over after them, or the marks are not of its vehicles and colours.
        /// </summary>
        public static Option<GameSession> Resumed(CatalogueEntry entry, PlayMode mode, IPlayClock clock, Action<Outcome> ended, KeptAttempt kept)
        {
            var session = new GameSession(entry, mode, clock, ended);
            return session.PlaysAgain(kept.Actions) && session.TakesBack(kept.Marks)
                ? Option.Some(session)
                : Option.None<GameSession>();
        }

        /// <summary>
        /// The session that goes on with the attempt the phone kept (<see cref="Resumed"/>), or that begins the level again when
        /// it cannot go on from there, which only a changed file holds.
        /// </summary>
        internal static GameSession Continued(CatalogueEntry entry, PlayMode mode, IPlayClock clock, Action<Outcome> ended, KeptAttempt kept) =>
            Resumed(entry, mode, clock, ended, kept).TryGet(out GameSession? resumed) ? resumed : new GameSession(entry, mode, clock, ended);

        /// <summary>The catalogue entry this session plays: its title, its slot, its level and its par.</summary>
        public CatalogueEntry Entry { get; }

        /// <summary>The attempt so far as the phone keeps it, to go on with later (<see cref="Resumed"/>).</summary>
        public KeptAttempt Kept => new(ReadOnlyArray.CopyOf(_actions), ReadOnlyArray.CopyOf(_marks));

        /// <summary>The attempt's current state: which vehicles have left the lot and what waits in the bays.</summary>
        public LotState State => _attempt.Current;

        /// <summary>
        /// Whether the attempt is in play, won or failed. The session reads it from the attempt once when it starts and once
        /// after each tap, because each read of the attempt's own Outcome evaluates the state again.
        /// </summary>
        public Outcome Outcome { get; private set; }

        /// <summary>
        /// The most bays in use at once so far in this attempt, over every move played, the moves a rewind took back
        /// included (Q123), so that a rescued win earns the stars of this peak; no bays before the first move.
        /// </summary>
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
        /// The play time since the session began or was resumed, by its play clock, until the tap that won or failed the level or its
        /// concede in play, after which it no longer changes while the level stays over; the time on a fail the attempt
        /// went on from is left out. Never below zero.
        /// </summary>
        public ElapsedMs PlayTime => new ElapsedMs(Math.Max(0, (_endedAt.TryGet(out ElapsedMs end) ? end : _clock.Elapsed).Value - _began.Value - _onFailsMs));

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
        /// Whether the player is stalled now: the level is in play and not given up, so a legal move is left (the engine
        /// fails a level with none), and it has gone untouched for more than <see cref="StallAfterMs"/> of play time. The
        /// play clock stands still while the game is not in front and while a view such as the Rules view covers the
        /// board, so neither time away nor time spent reading the rules counts as idle.
        /// </summary>
        public bool IsStalled => IsPlayable && _clock.Elapsed.Value - LastTouch.Value > StallAfterMs;

        /// <summary>Whether the player has given the level up (<see cref="Concede"/>): the attempt has ended, whatever its outcome reads.</summary>
        public bool Conceded => _attempt.Conceded;

        /// <summary>The vehicles the player has sent out in this attempt and not rewound: the moves on the attempt's line.</summary>
        public MoveCount MovesMade => _attempt.Moves;

        /// <summary>Whether the attempt's one spare bay is taken (shared §2: once per attempt).</summary>
        public bool SpareUsed => _attempt.SpareUsed;

        /// <summary>
        /// The longest rewind the attempt allows now (the engine's RewindLimit): 5 moves, fewer when the line is shorter or a
        /// cover lifted fewer moves ago, and 0 when no rewind is in range. The fail screen's picker offers 1 to this.
        /// </summary>
        public MoveCount RewindLimit => _attempt.RewindLimit;

        /// <summary>The pencil marks the player has put on covers in this attempt; a mark taken off again still counts.</summary>
        public MarkCount MarksPlaced => new MarkCount(_marksPlaced);

        /// <summary>Whether the player used the level's Insight in this attempt, not counting one carried over from an earlier attempt.</summary>
        public bool InsightUsedByPlayer { get; private set; }

        /// <summary>
        /// The attempt so far as the pc-record contract (format 1) records it: Jam, the attempt's mode, the level's
        /// reference, the rules version of the level texts, and each action the attempt applied, a move for each vehicle that
        /// left, the Insight, the spare, each rewind and the concede, with the play time since the action before it, the
        /// first since the session began or was resumed, at most
        /// <see cref="LongestGapMs"/>. None for the Example, which belongs to no pack.
        /// </summary>
        public Option<ActionRecord<Exit>> Record =>
            Entry.Reference.TryGet(out LevelRef? reference)
                ? Option.Some(new ActionRecord<Exit>(GameKind.Jam, _attempt.Mode, reference, LotText.RulesVersion, ReadOnlyArray.CopyOf(_actions)))
                : Option.None<ActionRecord<Exit>>();

        /// <summary>
        /// Taps the vehicle, and the engine's attempt tries to drive it out. A vehicle that leaves gives Moved, with the
        /// move's events, and the peak rises to the bays in use as it parks when that is more. A vehicle with something on
        /// its path gives Bumped, with its first blocker, and the attempt stays as it was. A tap on a vehicle that has left
        /// or that the level lacks, and any tap once the level is over, gives Ignored. The session then reads the outcome
        /// once. Returns the feedback, which LastTap holds until the next tap.
        /// </summary>
        /// <remarks>
        /// Once the level is failed, the engine's rules answer each tap with Illegal(NotInPlay); once it is won or given up,
        /// the attempt refuses the tap (Refused, with ActionAfterEnd: Attempt.Move refuses nothing else). Both mean that the
        /// level is over. The discard arm stands for a case a later engine may add, which the pin tests catch at the next
        /// sync.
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
                Peak = Peak.After(moved.Events);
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
        /// Takes the attempt's one spare bay on a fail (shared §2), as the fail screen gives it, and the level is in play
        /// again: the record keeps the spare, and the play time runs on from now, leaving out the time on the fail. Only on a
        /// fail, and only once per attempt; otherwise nothing changes. Returns whether the spare was taken.
        /// </summary>
        public bool TakeSpare()
        {
            ElapsedMs now = _clock.Elapsed;
            if (!(_attempt.TakeSpare() is StepResult<ExitRejection>.Done))
            {
                return false;
            }

            _actions.Add(new RecordAction<Exit>.TakeSpare(SinceLastAction(now)));
            GoOn(now);
            return true;
        }

        /// <summary>
        /// Goes back <paramref name="moves"/> moves on a fail (shared §2), 1 to <see cref="RewindLimit"/>, as the fail
        /// screen gives it, and the level is in play again from the state before them: the vehicles come back to the lot,
        /// the record keeps the rewind, and the play time runs on from now, leaving out the time on the fail. The peak
        /// stays the attempt's, the moves taken back counted (Q123). A spare already taken stays taken. Only on a fail
        /// and within the limit; otherwise nothing changes. Returns whether the attempt went back.
        /// </summary>
        public bool Rewind(MoveCount moves)
        {
            ElapsedMs now = _clock.Elapsed;
            if (!(_attempt.Rewind(moves) is StepResult<ExitRejection>.Done))
            {
                return false;
            }

            _actions.Add(new RecordAction<Exit>.Rewind(moves, SinceLastAction(now)));
            LastTap = new TapFeedback.None();
            GoOn(now);
            return true;
        }

        /// <summary>
        /// Gives the level up (P12 item 6), in play or on a fail: the attempt ends, and the record keeps the concede, with the
        /// play time since the action before it. Given up in play, the play time stops now; given up on a fail, it stays
        /// stopped at the tap that failed the level. The engine then refuses every action, and the session every mark too.
        /// Refused, with nothing changed, once the level is won or already given up. Returns whether it was given up.
        /// </summary>
        public bool Concede()
        {
            ElapsedMs now = _clock.Elapsed;
            if (!(_attempt.Concede() is StepResult<ExitRejection>.Done))
            {
                return false;
            }

            _actions.Add(new RecordAction<Exit>.Concede(SinceLastAction(now)));
            if (!_endedAt.HasValue)
            {
                _endedAt = Option.Some(now);
            }

            return true;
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
        /// applied to the same state, but for a concede, which can only be the last: a level given up on its fail is
        /// analysed as it failed. None while the level is in play or won, and once it is given up in play, as that replay
        /// tells.
        /// </summary>
        public Option<FailedAttempt> FailToAnalyse() =>
            FailedAttempt.Replayed(Entry.Level, _attempt.Mode, ReadOnlyArray.CopyOf(Conceded ? _actions.GetRange(0, _actions.Count - 1) : _actions));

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
        /// the Rules view or the leave card (P12 item 6) come over a level in play, or gone. It changes nothing in the
        /// attempt or its record; like a tap, it shows the player active at that moment, and the idle time runs again from
        /// it. The mark sheet is the pencil wheel, a tool of play: the play clock runs while it is open.
        /// </summary>
        public void Touched() => LastTouch = _clock.Elapsed;

        /// <summary>
        /// Marks the colour on the vehicle's cover with the pencil, or takes the mark off when it is there (P12 item 4): only
        /// while the level is in play and not given up, and the screen shows the vehicle covered, and only for a colour of
        /// the level's vehicles. Otherwise the marks stay as they are. Returns whether they changed. Marks never reach the
        /// engine: they are free and change no rule.
        /// </summary>
        public bool ToggleMark(PieceId piece, ColourId colour)
        {
            LastTouch = _clock.Elapsed;
            bool canMark = IsPlayable && IsShownCovered(piece) && IsAColourOfTheLevel(colour);
            if (canMark)
            {
                _marks[piece.Value] = _marks[piece.Value].Toggled(colour);
                _marksPlaced = _marks[piece.Value].Contains(colour) ? _marksPlaced + 1 : _marksPlaced;
            }

            return canMark;
        }

        /// <summary>Plays the kept actions on this new attempt, keeping their times; whether each is a move the level allows and the level is still in play after them.</summary>
        private bool PlaysAgain(ReadOnlyArray<RecordAction<Exit>> actions)
        {
            foreach (RecordAction<Exit> action in actions)
            {
                if (!(action is RecordAction<Exit>.Move move) || !(_attempt.Move(move.Played) is StepResult<ExitRejection>.Done done))
                {
                    return false;
                }

                _actions.Add(move);
                Peak = Peak.After(done.Events);
            }

            Outcome = _attempt.Outcome;
            return IsPlayable;
        }

        /// <summary>Puts the kept pencil marks back on the covers; whether there is one set for each vehicle, each of the level's colours.</summary>
        private bool TakesBack(ReadOnlyArray<MarkedColours> marks)
        {
            if (marks.Count != _marks.Length)
            {
                return false;
            }

            for (int vehicle = 0; vehicle < _marks.Length; vehicle++)
            {
                foreach (ColourId colour in marks[vehicle].Colours)
                {
                    if (!IsAColourOfTheLevel(colour))
                    {
                        return false;
                    }
                }

                _marks[vehicle] = marks[vehicle];
            }

            return true;
        }

        /// <summary>Whether the level can still be played: it is in play, and not given up, which leaves its outcome as it was.</summary>
        private bool IsPlayable => Outcome is Outcome.InPlay && !_attempt.Conceded;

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
        /// The level is in play again from a fail, at <paramref name="now"/>: the outcome is read once more, the time on the
        /// fail leaves the play time, and the player has just touched the level.
        /// </summary>
        private void GoOn(ElapsedMs now)
        {
            Outcome = _attempt.Outcome;
            if (_endedAt.TryGet(out ElapsedMs failedAt))
            {
                _onFailsMs += Math.Max(0, now.Value - failedAt.Value);
                _endedAt = Option.None<ElapsedMs>();
            }

            LastTouch = now;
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
    }
}
