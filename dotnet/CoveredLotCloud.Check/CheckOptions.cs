using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// What one run of the program does: the live check, its duel steps alone, the check of the players' module, the bots' run or
    /// the duel bots' with its number of bots, the friend duels' run with its number of duels, or the week's close.
    /// </summary>
    public abstract record CheckRun
    {
        private CheckRun()
        {
        }

        /// <summary>
        /// The live check (docs/unity-cloud-lead-part.md section 5, docs/daily-lot-server.md section 4,
        /// docs/league-server.md section 8, docs/duel-server.md section 12): the win's steps, the access probes, the Daily
        /// Lot's steps with two test players, the league's steps with two more, those for the copy of a player's progress, and
        /// the duels' steps.
        /// </summary>
        public sealed record Live : CheckRun;

        /// <summary>
        /// The live check's duel steps alone (docs/duel-server.md section 12), each with two test players of its own. They
        /// join no league, so they run while bots are kept for their week's close.
        /// </summary>
        public sealed record Duels : CheckRun;

        /// <summary>The check of the players' module (docs/live-server.md), with one test player, who joins no league.</summary>
        public sealed record PlayersModule : CheckRun;

        /// <summary>
        /// The bots' run (docs/daily-lot-server.md section 3, docs/league-server.md section 8): this many test players play
        /// today's board as bots and join the league. With a close file, the bots are kept for their week's close in it
        /// when every expectation held, and deleted otherwise.
        /// </summary>
        public sealed record Bots(int Count, Option<string> CloseFile) : CheckRun;

        /// <summary>
        /// The duel bots' run (docs/duel-server.md section 12): this many test players play rated duels against each other as
        /// bots, all at once and then one after another. They join no league.
        /// </summary>
        public sealed record DuelBots(int Count) : CheckRun;

        /// <summary>
        /// The friend duels' run (docs/duel-server.md section 12): two test players play this many friend duels, so that their
        /// deletion shows how long that of a long duel record takes. They join no league.
        /// </summary>
        public sealed record FriendDuels(int Count) : CheckRun;

        /// <summary>The week's close (docs/league-server.md section 8) as the test players the close file keeps meet it.</summary>
        public sealed record LeagueClose(string CloseFile) : CheckRun;
    }

    /// <summary>
    /// The run's settings, each named on the command line that tools/cloud-check.sh gives (<see cref="Usage"/>): the
    /// project, the player file and the item file, required once each; and at most one run's own: --bots for the bots' run,
    /// with --close-file beside it to keep the bots for their week's close, --duel-bots for the duel bots' run,
    /// --friend-duels for the friend duels' run, --league-close for the close's run, --only duels for the live check's duel
    /// steps, or --only players-module for the check of the players' module.
    /// </summary>
    public sealed class CheckOptions
    {
        public const string Usage =
            "usage: CoveredLotCloud.Check --project-id <id> --player-file <path> --item-file <path>"
            + " [--bots <count> [--close-file <path>] | --duel-bots <count> | --friend-duels <count> | --league-close <path>"
            + " | --only duels | --only players-module]";

        /// <summary>The fewest bots a run takes: a daily run's first plays alone before the others, and a duel takes two.</summary>
        public const int FewestBots = 2;

        /// <summary>The most bots a run takes.</summary>
        public const int MostBots = 100;

        /// <summary>
        /// The most friend duels a run plays: one fewer than the results a player's record keeps. When the first of the two
        /// players deletes their data, the duel they left open becomes one more result of the other's, and a result that no
        /// longer fits would leave its duel's item behind until the cleanup deletes it.
        /// </summary>
        public const int MostFriendDuels = DuelRules.ResultsKept - 1;

        private const string ProjectIdName = "--project-id";
        private const string PlayerFileName = "--player-file";
        private const string ItemFileName = "--item-file";
        private const string BotsName = "--bots";
        private const string CloseFileName = "--close-file";
        private const string DuelBotsName = "--duel-bots";
        private const string FriendDuelsName = "--friend-duels";
        private const string LeagueCloseName = "--league-close";
        private const string OnlyName = "--only";
        private const string OnlyDuels = "duels";
        private const string OnlyPlayersModule = "players-module";

        /// <summary>The names that each choose a run, of which one at most is given.</summary>
        private static readonly string[] RunNames = { BotsName, DuelBotsName, FriendDuelsName, LeagueCloseName, OnlyName };

        private static readonly string[] Names = RunNames.Concat(new[] { ProjectIdName, PlayerFileName, ItemFileName, CloseFileName }).ToArray();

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

        /// <summary>The run the names give: the one a run's name chooses, or the live check without one; none when two are given or its value is not the usage's.</summary>
        private static Option<CheckRun> RunOf(IReadOnlyDictionary<string, string> values)
        {
            List<string> chosen = RunNames.Where(values.ContainsKey).ToList();
            Option<string> closeFile = values.TryGetValue(CloseFileName, out string? file) ? Option.Some(file) : Option.None<string>();
            string run = chosen.Count > 0 ? chosen[0] : "";
            if (chosen.Count > 1 || (closeFile.HasValue && run != BotsName))
            {
                return Option.None<CheckRun>();
            }

            return run switch
            {
                BotsName => Counted(values[run], FewestBots, MostBots, count => new CheckRun.Bots(count, closeFile)),
                DuelBotsName => Counted(values[run], FewestBots, MostBots, count => new CheckRun.DuelBots(count)),
                FriendDuelsName => Counted(values[run], 1, MostFriendDuels, count => new CheckRun.FriendDuels(count)),
                LeagueCloseName => Option.Some<CheckRun>(new CheckRun.LeagueClose(values[run])),
                OnlyName => OnlyRunOf(values[run]),
                _ => Option.Some<CheckRun>(new CheckRun.Live()),
            };
        }

        private static Option<CheckRun> OnlyRunOf(string value) => value switch
        {
            OnlyDuels => Option.Some<CheckRun>(new CheckRun.Duels()),
            OnlyPlayersModule => Option.Some<CheckRun>(new CheckRun.PlayersModule()),
            _ => Option.None<CheckRun>(),
        };

        /// <summary>The run with the count the value gives; none when it is no whole number from the fewest to the most.</summary>
        private static Option<CheckRun> Counted(string value, int fewest, int most, System.Func<int, CheckRun> run) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count >= fewest && count <= most
                ? Option.Some(run(count))
                : Option.None<CheckRun>();
    }
}
