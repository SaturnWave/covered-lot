using System.Collections.Generic;
using System.Globalization;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>What one run of the program does: the live check, its duel steps alone, the bots' run with its number of bots, or the week's close.</summary>
    public abstract record CheckRun
    {
        private CheckRun()
        {
        }

        /// <summary>
        /// The live check (docs/unity-cloud-lead-part.md section 5, docs/daily-lot-server.md section 4,
        /// docs/league-server.md section 8, docs/duel-server.md section 12): the win's steps, the access probes, the Daily
        /// Lot's steps with two test players, the league's steps with two more, and the duels' steps.
        /// </summary>
        public sealed record Live : CheckRun;

        /// <summary>
        /// The live check's duel steps alone (docs/duel-server.md section 12), each with two test players of its own. They
        /// join no league, so they run while bots are kept for their week's close.
        /// </summary>
        public sealed record Duels : CheckRun;

        /// <summary>
        /// The bots' run (docs/daily-lot-server.md section 3, docs/league-server.md section 8): this many test players play
        /// today's board as bots and join the league. With a close file, the bots are kept for their week's close in it
        /// when every expectation held, and deleted otherwise.
        /// </summary>
        public sealed record Bots(int Count, Option<string> CloseFile) : CheckRun;

        /// <summary>The week's close (docs/league-server.md section 8) as the test players the close file keeps meet it.</summary>
        public sealed record LeagueClose(string CloseFile) : CheckRun;
    }

    /// <summary>
    /// The run's settings, each named on the command line that tools/cloud-check.sh gives (<see cref="Usage"/>): the
    /// project, the player file and the item file, required once each; --bots, once at most, for the bots' run, and
    /// --close-file with it to keep the bots for their week's close; --league-close, alone, for the close's run; or --only
    /// duels, alone, for the live check's duel steps.
    /// </summary>
    public sealed class CheckOptions
    {
        public const string Usage =
            "usage: CoveredLotCloud.Check --project-id <id> --player-file <path> --item-file <path>"
            + " [--bots <count> [--close-file <path>] | --league-close <path> | --only duels]";

        /// <summary>The fewest bots a run takes: one that plays alone first, then at least one more.</summary>
        public const int FewestBots = 2;

        /// <summary>The most bots a run takes.</summary>
        public const int MostBots = 100;

        private const string ProjectIdName = "--project-id";
        private const string PlayerFileName = "--player-file";
        private const string ItemFileName = "--item-file";
        private const string BotsName = "--bots";
        private const string CloseFileName = "--close-file";
        private const string LeagueCloseName = "--league-close";
        private const string OnlyName = "--only";
        private const string OnlyDuels = "duels";

        private static readonly string[] Names = { ProjectIdName, PlayerFileName, ItemFileName, BotsName, CloseFileName, LeagueCloseName, OnlyName };

        private CheckOptions(string projectId, string playerFile, string itemFile, CheckRun run)
        {
            ProjectId = projectId;
            PlayerFile = playerFile;
            ItemFile = itemFile;
            Run = run;
        }

        /// <summary>The Unity Cloud project, whose production environment the run reaches.</summary>
        public string ProjectId { get; }

        /// <summary>The file each test player's id is written to, a line each, before the run uses the player.</summary>
        public string PlayerFile { get; }

        /// <summary>The file the id of each item of the run's duels is written to, a line each, as soon as an answer names the duel (<see cref="MadeItems"/>).</summary>
        public string ItemFile { get; }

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
                bool known = System.Array.IndexOf(Names, name) >= 0;
                if (!known || value.Length == 0 || !values.TryAdd(name, value))
                {
                    return Option.None<CheckOptions>();
                }
            }

            if (!values.TryGetValue(ProjectIdName, out string? projectId)
                || !values.TryGetValue(PlayerFileName, out string? playerFile)
                || !values.TryGetValue(ItemFileName, out string? itemFile))
            {
                return Option.None<CheckOptions>();
            }

            return RunOf(values).TryGet(out CheckRun? run)
                ? Option.Some(new CheckOptions(projectId, playerFile, itemFile, run))
                : Option.None<CheckOptions>();
        }

        /// <summary>
        /// The run the names give: the duel steps' or the close's alone, the bots' with or without a close file, or the live
        /// check with none of them.
        /// </summary>
        private static Option<CheckRun> RunOf(IReadOnlyDictionary<string, string> values)
        {
            bool hasBots = values.TryGetValue(BotsName, out string? bots);
            bool hasCloseFile = values.TryGetValue(CloseFileName, out string? closeFile);
            bool hasLeagueClose = values.TryGetValue(LeagueCloseName, out string? leagueClose);
            if (values.TryGetValue(OnlyName, out string? only))
            {
                return only != OnlyDuels || hasBots || hasCloseFile || hasLeagueClose
                    ? Option.None<CheckRun>()
                    : Option.Some<CheckRun>(new CheckRun.Duels());
            }

            if (hasLeagueClose)
            {
                return hasBots || hasCloseFile ? Option.None<CheckRun>() : Option.Some<CheckRun>(new CheckRun.LeagueClose(leagueClose!));
            }

            if (!hasBots)
            {
                return hasCloseFile ? Option.None<CheckRun>() : Option.Some<CheckRun>(new CheckRun.Live());
            }

            bool counted = int.TryParse(bots, NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count >= FewestBots && count <= MostBots;
            return counted
                ? Option.Some<CheckRun>(new CheckRun.Bots(count, hasCloseFile ? Option.Some(closeFile!) : Option.None<string>()))
                : Option.None<CheckRun>();
        }
    }
}
