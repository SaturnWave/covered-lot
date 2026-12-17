using System;
using System.Collections.Generic;
using System.Globalization;
using PuzzleCore;

namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// The fill's settings, each named on the command line that tools/daily-pool.sh gives (<see cref="Usage"/>). Every
    /// option but --dry-run is required, once.
    /// </summary>
    public sealed class PoolOptions
    {
        public const string Usage =
            "usage: CoveredLotCloud.Pool --engine-cli <PuzzleCore.Cli.dll> --plan <plan.json> --pool-dir <folder> --days <n>"
            + " --ugs <UGS tool> --project-id <id> --environment <name> [--dry-run]";

        /// <summary>The most keys Cloud Save keeps in one custom item's access class, and so the most days a pool can hold.</summary>
        public const int MostDays = 2000;

        private const string DryRunFlag = "--dry-run";

        private static readonly string[] Names =
        {
            "--engine-cli", "--plan", "--pool-dir", "--days", "--ugs", "--project-id", "--environment",
        };

        private PoolOptions(IReadOnlyDictionary<string, string> values, int days, bool dryRun)
        {
            EngineCli = values["--engine-cli"];
            Plan = values["--plan"];
            PoolDirectory = values["--pool-dir"];
            Days = days;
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

        /// <summary>How many days, today's first, the pool should hold a board for.</summary>
        public int Days { get; }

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
                else if (Array.IndexOf(Names, name) < 0 || values.ContainsKey(name) || index + 1 == arguments.Count
                    || arguments[index + 1].Length == 0)
                {
                    return Option.None<PoolOptions>();
                }
                else
                {
                    values.Add(name, arguments[index + 1]);
                    index++;
                }
            }

            // Only the names are taken, each once, so a full count means every one is there.
            if (values.Count != Names.Length
                || !int.TryParse(values["--days"], NumberStyles.None, CultureInfo.InvariantCulture, out int days) || days < 1 || days > MostDays)
            {
                return Option.None<PoolOptions>();
            }

            return Option.Some(new PoolOptions(values, days, dryRun));
        }
    }
}
