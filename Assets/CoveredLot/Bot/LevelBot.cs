using System;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Bot;
using PuzzleCore.Bot.Jam;
using PuzzleCore.Jam;
using PuzzleCore.Randomness;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The engine's bot at one attempt of a listed level: its profile's policy, which reads only what the profile may see,
    /// and the run's Bot stream (BotStreams: pack, slot, profile, run), so a run number gives the same moves each time. It
    /// plans with the engine's BotRunner from the position the game is in: the moves to the attempt's end, the profile's
    /// mistakes among them. After a spare or a rewind it plans again from the new position with the same policy, which
    /// keeps what it has seen (a rewind never goes back past a lifted tarp), and the same stream, which goes on.
    /// </summary>
    internal sealed class LevelBot
    {
        private readonly JamRules _rules;
        private readonly BotProfile _profile;
        private readonly LotBotPolicy _policy;
        private readonly Pcg32 _stream;
        private readonly MoveCount _moveCap;

        private LevelBot(JamRules rules, BotProfile profile, LotBotPolicy policy, Pcg32 stream, MoveCount moveCap)
        {
            _rules = rules;
            _profile = profile;
            _policy = policy;
            _stream = stream;
            _moveCap = moveCap;
        }

        public BotProfileId Profile => _profile.Id;

        /// <summary>
        /// The bot of the profile for a run of the listed entry from the pack; None when the profile is Expert and the solver
        /// finds no par path within the peak-par budget, as the catalogue keeps no path for Expert to play.
        /// </summary>
        public static Option<LevelBot> For(CatalogueEntry entry, PackId pack, BotProfileId profile, int run)
        {
            if (!entry.Slot.TryGet(out LevelIndex slot))
            {
                throw new InvalidOperationException("The bot plays listed levels only; the Example has no slot to key its stream.");
            }

            BotProfile chosen = ProfileOf(profile);
            if (!PolicyFor(chosen, entry.Level).TryGet(out LotBotPolicy? policy))
            {
                return Option.None<LevelBot>();
            }

            return Option.Some(new LevelBot(new JamRules(entry.Level), chosen, policy, BotStreams.For(pack, slot, chosen, run), LotBots.MoveCapFor(entry.Level)));
        }

        /// <summary>The bot's moves from the position to the end of the attempt, as the engine's runner plays them.</summary>
        public BotRun<LotState, Exit, ExitRejection> PlanFrom(LotState position) => BotRunner.Run(_rules, position, _profile, _policy, _stream, _moveCap);

        public static BotProfile ProfileOf(BotProfileId id) => id switch
        {
            BotProfileId.Greedy => LotBots.Greedy,
            BotProfileId.Planner1 => LotBots.Planner1,
            BotProfileId.Planner3 => LotBots.Planner3,
            BotProfileId.Expert => LotBots.Expert,
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Covered Lot has no bot of this profile."),
        };

        /// <summary>
        /// The policy the profile plays, chosen as LotBots.PolicyFor chooses it, which takes the engine's built level: the
        /// game's catalogue keeps the level and its par but not its par path, so for Expert the solver finds the path again
        /// within the peak-par budget, as the par-path replay does.
        /// </summary>
        private static Option<LotBotPolicy> PolicyFor(BotProfile profile, LotLevel level) => profile.Search switch
        {
            BotSearch.Habit => Option.Some<LotBotPolicy>(new GreedyPolicy(level)),
            BotSearch.Limited limited => Option.Some<LotBotPolicy>(new PlannerPolicy(level, limited.LookaheadPlies, limited.Ceiling)),
            BotSearch.FullSolver => LotSolver.PeakPar(level, level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? Option.Some<LotBotPolicy>(new ExpertPolicy(found.Path))
                : Option.None<LotBotPolicy>(),
            _ => throw new ArgumentOutOfRangeException(nameof(profile), "Covered Lot's bots search in no other way."),
        };
    }
}
