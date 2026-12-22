using System;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Bot;
using PuzzleCore.Bot.Jam;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Search;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The engine's planner bots, the only ones that may play a board players compare results on, the Daily Lot's or a
    /// duel's: Greedy and Expert read the covered colours.
    /// </summary>
    public enum PlannerBot
    {
        /// <summary>One move ahead on what single tags say (ceiling D1), with a mistake on 15% of its moves.</summary>
        Planner1,

        /// <summary>Three moves ahead on what the tags about each cover say together (ceiling D2), with a mistake on 5% of its moves: the greybox reference.</summary>
        Planner3,
    }

    /// <summary>A bot of a run: its number in the order the run made them, from 0, and its test player.</summary>
    public sealed record RunBot(int Number, TestPlayer Player)
    {
        /// <summary>What the bot plays as: Planner3, the reference, first, then Planner1 and Planner3 by turns.</summary>
        public PlannerBot Planner => Number % 2 == 0 ? PlannerBot.Planner3 : PlannerBot.Planner1;

        /// <summary>The bot for the console, such as "bot 3 (Planner1, test player abcd...)".</summary>
        public override string ToString() =>
            "bot " + Number.ToString(CultureInfo.InvariantCulture) + " (" + BotBoard.NameOf(Planner) + ", " + Player + ")";
    }

    /// <summary>
    /// A board as the bots play it: loaded as the module loads it, and built as the engine's bots take a level, with its par
    /// path.
    /// </summary>
    public sealed class BotBoard
    {
        /// <summary>A day's pack and a duel's have one level each, in slot 0.</summary>
        private static readonly LevelIndex OnlySlot = new(0);

        private readonly LevelRef _level;
        private readonly PoolBoard _board;
        private readonly BuiltLevel _built;

        private BotBoard(LevelRef level, PoolBoard board, BuiltLevel built)
        {
            _level = level;
            _board = board;
            _built = built;
        }

        /// <summary>
        /// The board served as the level, its par path solved. Throws <see cref="CheckBrokeOffException"/> as
        /// <see cref="DailyRecords.SolvedParPath"/> does.
        /// </summary>
        public static BotBoard Of(LevelRef level, PoolBoard board)
        {
            PeakParResult.Found found = DailyRecords.SolvedParPath(board);
            return new BotBoard(level, board, new BuiltLevel(board.Level, found.Peak, found.Path, Option.None<DeductionGrade.Graded>()));
        }

        /// <summary>
        /// The bot's moves in its run of the number, which seeds the run's own stream. The engine's BotRunner plays moves
        /// only, never a spare, a rewind, Insight or a concession, so the moves replay in DailyProof and in Competitive mode.
        /// </summary>
        public ReadOnlyArray<Exit> MovesOf(PlannerBot bot, int run)
        {
            BotProfile profile = ProfileOf(bot);
            LotLevel level = _built.Level;
            BotRun<LotState, Exit, ExitRejection> played = BotRunner.Run(
                new JamRules(level), LotState.Start(level), profile, LotBots.PolicyFor(profile, _built),
                BotStreams.For(_level.Pack, OnlySlot, profile, run), LotBots.MoveCapFor(level));
            return ReadOnlyArray.CopyOf(played.Steps.Select(step => step.Move));
        }

        /// <summary>The result of a bot's finished run on the board, as the module's own code judges its record offline.</summary>
        public DailyResult ResultOf(string record) =>
            AttemptJudgement.Of(record, _level, _board) is AttemptJudgement.Finished finished
                ? finished.Result
                : throw new InvalidOperationException("The module's own judgement does not count a bot's finished run.");

        public static string NameOf(PlannerBot bot) => bot switch
        {
            PlannerBot.Planner1 => "Planner1",
            PlannerBot.Planner3 => "Planner3",
            _ => throw new ArgumentOutOfRangeException(nameof(bot), bot, "Not a planner bot."),
        };

        private static BotProfile ProfileOf(PlannerBot bot) => bot switch
        {
            PlannerBot.Planner1 => LotBots.Planner1,
            PlannerBot.Planner3 => LotBots.Planner3,
            _ => throw new ArgumentOutOfRangeException(nameof(bot), bot, "Not a planner bot."),
        };
    }
}
