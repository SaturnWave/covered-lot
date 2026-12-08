using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleCore.Search;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// A failed attempt kept apart for the engine's fail analysis (P12 item 8): the level, and an attempt of its own that
    /// replays the actions the failed one applied. It shares only the level with the session it came from, and nothing
    /// changes a level, so the analysis can run on another thread while the session and its screen go on. The Client runs
    /// it away from the main thread: when its solves run out of their budgets it takes a few hundred milliseconds on a slow
    /// phone, and its cause already took over a frame in the editor for one fail in a hundred (P13's timing run), while
    /// the tap that failed the level starts its motion at once. Nothing changes it once made; <see cref="Analyse"/> only
    /// reads it.
    /// </summary>
    public sealed class FailedAttempt
    {
        private readonly Attempt<LotState, Exit, ExitRejection> _attempt;
        private readonly FailKind _kind;

        private FailedAttempt(LotLevel level, Attempt<LotState, Exit, ExitRejection> attempt, FailKind kind, int actionCount)
        {
            Level = level;
            _attempt = attempt;
            _kind = kind;
            ActionCount = actionCount;
        }

        /// <summary>The level the attempt failed.</summary>
        public LotLevel Level { get; }

        /// <summary>How many recorded actions lose the level: a session failing again after a spare or a rewind fails at another count.</summary>
        public int ActionCount { get; }

        /// <summary>
        /// The attempt the actions lose on the level, replayed in the mode on an attempt of its own; None when they do not
        /// end in a fail (a concede after the fail included), or the engine refuses one of them.
        /// </summary>
        public static Option<FailedAttempt> Replayed(LotLevel level, PlayMode mode, ReadOnlyArray<RecordAction<Exit>> actions) =>
            AttemptAfter(level, mode, actions).TryGet(out Attempt<LotState, Exit, ExitRejection>? attempt) && !attempt.Conceded && attempt.Outcome is Outcome.Failed failed
                ? Option.Some(new FailedAttempt(level, attempt, failed.Kind, actions.Count))
                : Option.None<FailedAttempt>();

        /// <summary>
        /// What the engine's fail analysis finds for the attempt (shared §5's fail_detail), solving its positions under
        /// Covered Lot's budgets (LotBudgets): on a phone ten times slower than the PC, P9's bench timed the fail screen's
        /// two solves with the fail cause after them at 2.8 ms for 99 fails in 100. At most, when every solve runs out of
        /// its budget, the two solves take 36 to 97 ms there and the cause about 240 ms more, and each solve sets up a table
        /// of about 256 KB: P13's timing run measures it on the reference phone.
        /// </summary>
        public FailFacts Analyse()
        {
            var solver = new LotPositionSolver(Level);
            return new FailFacts(
                NearMissWith(solver),
                RewindReachWith(solver),
                _kind,
                CauseWith(solver),
                LotProgress.Cleared(Level, _attempt.Current));
        }

        /// <summary>
        /// What the engine's fail analysis finds for the attempt, with the fail screen's facts already found (P12 item 5): only
        /// the fail cause, the third and slowest solve, is worked out here, so the two solves are not run twice.
        /// </summary>
        public FailFacts AnalyseWith(OfferFacts facts)
        {
            var solver = new LotPositionSolver(Level);
            return new FailFacts(
                facts.NearMiss,
                facts.RewindReach,
                _kind,
                CauseWith(solver),
                LotProgress.Cleared(Level, _attempt.Current));
        }

        /// <summary>
        /// What the fail screen is decided from (P12 item 5): the engine's two solves under Covered Lot's budgets, the near
        /// miss and the rewind reach, and the longest rewind the attempt allows. The fail cause is not worked out here: the
        /// log asks for it once the screen has answered (<see cref="Analyse"/>), as TC9 and P9 put it after the offers.
        /// </summary>
        public OfferFacts Offer()
        {
            var solver = new LotPositionSolver(Level);
            return new OfferFacts(NearMissWith(solver), RewindReachWith(solver), _attempt.RewindLimit);
        }

        /// <summary>
        /// The engine's fail analysis as development builds' debug overlay shows it (P12 item 10): the near miss, the rewind
        /// reach and the fail cause, each with the solves it ran and the nodes they visited, worked out by the same steps
        /// and budgets as the game's own analysis (<see cref="Offer"/>, <see cref="Analyse"/>). It repeats that analysis,
        /// so only development builds read a fail, and on a worker.
        /// </summary>
        public FailReading Read()
        {
            var solver = new CountingPositionSolver(Level);
            NearMiss nearMiss = NearMissWith(solver);
            SolveCost nearMissCost = solver.Take();
            RewindReach reach = RewindReachWith(solver);
            SolveCost reachCost = solver.Take();
            FailCause cause = CauseWith(solver);
            return new FailReading(
                new CostedAnswer<NearMiss>(nearMiss, nearMissCost),
                new CostedAnswer<RewindReach>(reach, reachCost),
                new CostedAnswer<FailCause>(cause, solver.Take()));
        }

        /// <summary>
        /// The near miss under Covered Lot's budget for it, with this solver. The game's analysis and the overlay's reading
        /// share these three steps, so the reading cannot work a part out under another budget than the game does.
        /// </summary>
        private NearMiss NearMissWith(IPositionSolver<LotState, Exit> solver) =>
            FailAnalysis.NearMissOf(_attempt, solver, LotBudgets.NearMiss);

        /// <summary>The rewind reach under Covered Lot's budget for it, with this solver (<see cref="NearMissWith"/>).</summary>
        private RewindReach RewindReachWith(IPositionSolver<LotState, Exit> solver) =>
            FailAnalysis.RewindReachOf(_attempt, solver, LotBudgets.RewindReach);

        /// <summary>The fail cause under Covered Lot's budget for each entry, with this solver (<see cref="NearMissWith"/>).</summary>
        private FailCause CauseWith(IPositionSolver<LotState, Exit> solver) =>
            FailAnalysis.CauseOf(_attempt, solver, new LotHiddenMoveCheck(Level), LotBudgets.FailCausePerEntry);

        /// <summary>
        /// The attempt the actions make on the level in the mode, replayed on a fresh one by the engine's Replay, which
        /// takes every kind of recorded action (a move, the Insight, the spare, a rewind, a concession); None when the engine
        /// refuses one of them. P13's timing run replays its fail positions with it too.
        /// </summary>
        internal static Option<Attempt<LotState, Exit, ExitRejection>> AttemptAfter(LotLevel level, PlayMode mode, ReadOnlyArray<RecordAction<Exit>> actions)
        {
            var rules = new JamRules(level);
            var attempt = new Attempt<LotState, Exit, ExitRejection>(rules, rules.Start, mode);
            return Replay.Run(attempt, actions).Verdict is ReplayVerdict.Valid
                ? Option.Some(attempt)
                : Option.None<Attempt<LotState, Exit, ExitRejection>>();
        }
    }
}
