using System.Collections.Generic;
using System.Globalization;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>What one run of the program does: the live check, or the bots' run with its number of bots.</summary>
    public abstract record CheckRun
    {
        private CheckRun()
        {
        }

        /// <summary>
        /// The live check (docs/unity-cloud-lead-part.md section 5, docs/daily-lot-server.md section 4): the win's steps,
        /// the access probes and the Daily Lot's steps, with two test players.
        /// </summary>
        public sealed record Live : CheckRun;

        /// <summary>The bots' run (docs/daily-lot-server.md section 3): this many test players play today's board as bots.</summary>
        public sealed record Bots(int Count) : CheckRun;
    }

    /// <summary>
    /// The run's settings, each named on the command line that tools/cloud-check.sh gives (<see cref="Usage"/>): the
    /// project and the player file, required once each, and --bots, once at most, for the bots' run.
    /// </summary>
    public sealed class CheckOptions
    {
        public const string Usage = "usage: CoveredLotCloud.Check --project-id <id> --player-file <path> [--bots <count>]";

        /// <summary>The fewest bots a run takes: one that plays alone first, then at least one more.</summary>
        public const int FewestBots = 2;

        /// <summary>The most bots a run takes.</summary>
        public const int MostBots = 100;

        private const string ProjectIdName = "--project-id";
        private const string PlayerFileName = "--player-file";
        private const string BotsName = "--bots";

        private CheckOptions(string projectId, string playerFile, CheckRun run)
        {
            ProjectId = projectId;
            PlayerFile = playerFile;
            Run = run;
        }

        /// <summary>The Unity Cloud project, whose production environment the run reaches.</summary>
        public string ProjectId { get; }

        /// <summary>The file each test player's id is written to, a line each, before the run uses the player.</summary>
        public string PlayerFile { get; }

        public CheckRun Run { get; }

        /// <summary>The settings the arguments give, or none when they are not the <see cref="Usage"/>.</summary>
        public static Option<CheckOptions> Parse(IReadOnlyList<string> arguments)
        {
            if (arguments.Count % 2 != 0)
            {
                return Option.None<CheckOptions>();
            }

            var values = new Dictionary<string, string>(System.StringComparer.Ordinal);
            for (int index = 0; index < arguments.Count; index += 2)
            {
                string name = arguments[index];
                string value = arguments[index + 1];
                bool known = name == ProjectIdName || name == PlayerFileName || name == BotsName;
                if (!known || value.Length == 0 || !values.TryAdd(name, value))
                {
                    return Option.None<CheckOptions>();
                }
            }

            if (!values.TryGetValue(ProjectIdName, out string? projectId) || !values.TryGetValue(PlayerFileName, out string? playerFile))
            {
                return Option.None<CheckOptions>();
            }

            if (!values.TryGetValue(BotsName, out string? bots))
            {
                return Option.Some(new CheckOptions(projectId, playerFile, new CheckRun.Live()));
            }

            return int.TryParse(bots, NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count >= FewestBots && count <= MostBots
                ? Option.Some(new CheckOptions(projectId, playerFile, new CheckRun.Bots(count)))
                : Option.None<CheckOptions>();
        }
    }
}
