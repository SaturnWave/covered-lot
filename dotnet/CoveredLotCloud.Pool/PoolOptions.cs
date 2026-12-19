using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// The fill's settings, each named on the command line that tools/daily-pool.sh or tools/duel-pool.sh gives
    /// (<see cref="Usage"/>). Every option but --dry-run is required, once, and so is one of --days and --duel-boards.
    /// </summary>
    public sealed class PoolOptions
    {
        public const string Usage =
            "usage: CoveredLotCloud.Pool --engine-cli <PuzzleCore.Cli.dll> --plan <plan.json> --pool-dir <folder>"
            + " (--days <n> | --duel-boards <n>) --ugs <UGS tool> --project-id <id> --environment <name> [--dry-run]";

        /// <summary>The most keys Cloud Save keeps in one custom item's access class, and so the most days a pool can hold.</summary>
        public const int MostDays = 2000;

        /// <summary>The most boards one fill leaves the duels' pool with: an item's slots, written in about an hour, one board to a UGS call.</summary>
        public const int MostDuelBoards = DuelPoolItems.SlotsPerItem;

        private const string DryRunFlag = "--dry-run";
        private const string DaysName = "--days";
        private const string DuelBoardsName = "--duel-boards";

        private static readonly string[] Names =
        {
            "--engine-cli", "--plan", "--pool-dir", "--ugs", "--project-id", "--environment",
        };

        private PoolOptions(IReadOnlyDictionary<string, string> values, PoolAsk ask, bool dryRun)
        {
            EngineCli = values["--engine-cli"];
            Plan = values["--plan"];
            PoolDirectory = values["--pool-dir"];
            Ask = ask;
            Ugs = values["--ugs"];
            ProjectId = values["--project-id"];
            Environment = values["--environment"];
            DryRun = dryRun;
        }

        /// <summary>The engine's command-line tool, built at the engine commit the game is synced to.</summary>
        public string EngineCli { get; }

        /// <summary>The content plan the boards are generated with.</summary>
        public string Plan { get; }

        /// <summary>The folder, outside every repository, that each run's boards are generated into and kept in.</summary>
        public string PoolDirectory { get; }

        /// <summary>Which pool the fill fills, and up to how much.</summary>
        public PoolAsk Ask { get; }

        public string Ugs { get; }

        public string ProjectId { get; }

        public string Environment { get; }

        /// <summary>Generate and check the boards, but write nothing to Unity Cloud.</summary>
        public bool DryRun { get; }

        /// <summary>The settings the arguments give, or none when they are not the <see cref="Usage"/>.</summary>
        public static Option<PoolOptions> Parse(IReadOnlyList<string> arguments)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            bool dryRun = false;
            for (int index = 0; index < arguments.Count; index++)
            {
                string name = arguments[index];
                if (name == DryRunFlag && !dryRun)
                {
                    dryRun = true;
                }
                else if ((Array.IndexOf(Names, name) < 0 && name != DaysName && name != DuelBoardsName) || values.ContainsKey(name)
                    || index + 1 == arguments.Count || arguments[index + 1].Length == 0)
                {
                    return Option.None<PoolOptions>();
                }
                else
                {
                    values.Add(name, arguments[index + 1]);
                    index++;
                }
            }

            // Only the names and the two counts are taken, each once: every name and one more is one of the two counts.
            if (!Names.All(values.ContainsKey) || values.Count != Names.Length + 1 || !AskOf(values).TryGet(out PoolAsk? ask))
            {
                return Option.None<PoolOptions>();
            }

            return Option.Some(new PoolOptions(values, ask, dryRun));
        }

        /// <summary>The pool the count names and the count, when it is a whole number from 1 to that pool's most.</summary>
        private static Option<PoolAsk> AskOf(IReadOnlyDictionary<string, string> values)
        {
            if (values.TryGetValue(DaysName, out string? days))
            {
                return CountOf(days, MostDays).TryGet(out int count) ? Option.Some<PoolAsk>(new PoolAsk.Days(count)) : Option.None<PoolAsk>();
            }

            return values.TryGetValue(DuelBoardsName, out string? boards) && CountOf(boards, MostDuelBoards).TryGet(out int left)
                ? Option.Some<PoolAsk>(new PoolAsk.DuelBoards(left))
                : Option.None<PoolAsk>();
        }

        private static Option<int> CountOf(string text, int most) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count >= 1 && count <= most
                ? Option.Some(count)
                : Option.None<int>();
    }
}
