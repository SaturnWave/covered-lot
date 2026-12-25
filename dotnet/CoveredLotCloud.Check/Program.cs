using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLotCloud;
using CoveredLotCloud.Check;

// The live check, the check of the players' module, the bots' runs and the week's close against production
// (tools/cloud-check.sh; docs/unity-cloud-lead-part.md section 5, docs/daily-lot-server.md sections 3 and 4,
// docs/league-server.md section 8, docs/duel-server.md section 12, docs/live-server.md). All but the second are the tests'
// module's. Each test player's id goes to the player file before the player is used, and the id
// of each item its duels make to the item file. The live check runs the win's steps, the access probes, a player's call
// to the website's deletions, calls to what the module does not have, the Daily Lot's steps, the league's steps, those
// for the copy of a player's progress, the duels' steps and the friend duel's steps, or the last two alone; the bots'
// run plays today's test board with the number of bots given and joins them to the league; the duel bots' run has the
// number of bots given play rated duels against each other, and the friend duels' run two players the number of friend
// duels given; the week's close signs in again the bots a run kept for it. Then every player's Cloud Save data is
// deleted, one player after another, the time each takes shown, even when a step failed, broke off or ended the run with
// a defect, except after a bots' run that keeps its bots for their week's close, when every expectation held, and after
// a week's close that did not sign in every kept bot again: the close file then holds them. Afterwards the script looks
// that no item of the duels is left, and deletes the board scores and the accounts, with the UGS tool.
// Exit codes: 0 every expectation held; 1 one failed, a step broke off or no player was made, and no player's Cloud
// Save data is left, but the kept bots' when a run keeps them; 2 wrong arguments; 3 a player's Cloud Save data may be
// left, as it is after a week's close that did not sign in every kept bot again, which then deletes none of them.
if (!CheckOptions.Parse(args).TryGet(out CheckOptions? options))
{
    Console.Error.WriteLine(CheckOptions.Usage);
    return 2;
}

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
var ugs = new UgsRest(http, options.ProjectId);
var players = new TestPlayers(ugs, options.PlayerFile);
var items = new MadeItems(options.ItemFile);
var report = new CheckReport(players);
var brokeOff = new List<string>();
var deletion = new CheckReport(players);
var cloudSave = options.Run is CheckRun.PlayersModule
    ? new CloudSaveDeletion(ugs, deletion, new[] { GameModule.Players, GameModule.Tests })
    : new CloudSaveDeletion(ugs, deletion);
var deletionBrokeOff = new List<string>();
bool keptForClose = false;
KeptPlayers? closing = null;
try
{
    switch (options.Run)
    {
        case CheckRun.Live:
            await RunTheLiveCheckAsync();
            break;
        case CheckRun.Duels:
            await RunTheDuelStepsAsync();
            break;
        case CheckRun.PlayersModule:
            await RunStepAsync("the check of the players' module", () =>
            {
                TestRecords records = TestRecords.OfLevelOne(new EmbeddedLevelTexts());
                return new PlayersModuleCheck(ugs, players, report).RunAsync(records.Won);
            }, brokeOff);
            break;
        case CheckRun.Bots bots:
            await RunStepAsync("the bots' run", () => RunTheBotsAsync(bots), brokeOff);
            break;
        case CheckRun.DuelBots bots:
            await RunStepAsync("the duel bots' run", () => new DuelBotsRun(ugs, players, items, report).RunAsync(bots.Count), brokeOff);
            break;
        case CheckRun.FriendDuels duels:
            await RunStepAsync("the friend duels' run", () => new FriendDuelsRun(ugs, players, items, report).RunAsync(duels.Count), brokeOff);
            break;
        case CheckRun.LeagueClose close:
            await RunStepAsync("the week's close", async () =>
            {
                closing = LeagueCloseCheck.Read(close.CloseFile);
                await new LeagueCloseCheck(ugs, players, report).RunAsync(close.CloseFile, closing);
            }, brokeOff);
            break;
        default:
            throw new InvalidOperationException("The options give no run this program knows.");
    }
}
finally
{
    if (!keptForClose && !CloseUnfinished())
    {
        foreach (TestPlayer player in players.Made)
        {
            await RunStepAsync("the Cloud Save deletion of " + player, () => cloudSave.RunAsync(player), deletionBrokeOff);
        }

        Console.WriteLine(cloudSave.Times);
    }
}

foreach (string failure in report.Failures)
{
    Console.WriteLine("failure: " + failure);
}

foreach (string failure in deletion.Failures)
{
    Console.WriteLine("failure: " + failure);
}

if (deletion.Failures.Count > 0 || deletionBrokeOff.Count > 0)
{
    return 3;
}

if (CloseUnfinished())
{
    Console.WriteLine("FAILED: the close did not sign in every kept test player, so none is deleted; run it again");
    return 3;
}

if (players.Made.Count == 0)
{
    Console.WriteLine("FAILED: no test player was made");
    return 1;
}

return report.Failures.Count == 0 && brokeOff.Count == 0 ? 0 : 1;

// The live check: the first test player is made once the records are, then the steps run in turn, each one even when
// the one before broke off.
async Task RunTheLiveCheckAsync()
{
    TestRecords records = TestRecords.OfLevelOne(new EmbeddedLevelTexts());
    var judge = new WinCheck(ServerLevels.Load(new EmbeddedLevelTexts()));
    TestPlayer? signedUp = null;
    await RunStepAsync("the sign-up", async () => signedUp = await players.SignUpAsync(), brokeOff);
    if (signedUp is not TestPlayer first)
    {
        return;
    }

    await RunStepAsync("the win's steps", () => new LiveCheck(ugs, first, records, judge, report).RunAsync(), brokeOff);
    await RunStepAsync("the access probes", () => new GameDataProbes(ugs, report).RunAsync(first, DailyDay.Today(TimeProvider.System)), brokeOff);
    await RunStepAsync("the website's deletions", () => ScheduledFunctions.ExpectDeniedAsync(ugs, first, GameModule.Tests, RequestedDeletions.FunctionName, report), brokeOff);
    await RunStepAsync("the steps for a game that is too old", () => OldGameCheck.RunAsync(ugs, first, report), brokeOff);
    await RunStepAsync("the Daily Lot's steps", () => new DailyCheck(ugs, players, report).RunAsync(first), brokeOff);
    await RunStepAsync("the league's steps", () => new LeagueCheck(ugs, players, report).RunAsync(first), brokeOff);
    await RunStepAsync("the steps for the copy of a player's progress", () => new ProgressCheck(ugs, report).RunAsync(first), brokeOff);
    await RunTheDuelStepsAsync();
}

// The live check's duel steps, each of which makes its own test players and joins no league.
async Task RunTheDuelStepsAsync()
{
    await RunStepAsync("the duels' steps", () => new DuelCheck(ugs, players, items, report).RunAsync(), brokeOff);
    await RunStepAsync("the friend duel's steps", () => new FriendDuelCheck(ugs, players, items, report).RunAsync(), brokeOff);
}

// The bots' run, then the bots' league. With a close file, when every expectation held and every bot was kept, the first
// bot signs in again with its session token, as the week's close signs in each, so that no run keeps bots the close could
// not reach; then the bots are written to the close file, and their Cloud Save data stays for their week's close.
async Task RunTheBotsAsync(CheckRun.Bots bots)
{
    IReadOnlyList<PlayedBot> played = await new BotsRun(ugs, players, report).RunAsync(bots.Count);
    KeptPlayers kept = await new LeagueBots(ugs, report).RunAsync(played);
    if (bots.CloseFile.TryGet(out string? closeFile) && report.Failures.Count == 0 && kept.Players.Count == players.Made.Count)
    {
        TestPlayer again = await players.SignInAsync(kept.Players[0]);
        kept = kept.WithSession(again.Id, again.Session);
        LeagueCloseCheck.Write(closeFile, kept);
        keptForClose = true;
        Console.WriteLine("kept " + kept.Players.Count.ToString(CultureInfo.InvariantCulture) + " bots for the close of the week "
            + kept.Week.Key + ", final at " + kept.Week.FinalAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC");
    }
}

// Whether the week's close left a kept test player it did not sign in again: then it deletes none of them.
bool CloseUnfinished() => options.Run is CheckRun.LeagueClose && (closing is null || players.Made.Count < closing.Players.Count);

// Runs a step and, when it broke off, shows why and adds that to the list.
async Task RunStepAsync(string name, Func<Task> step, List<string> brokeOffSteps)
{
    if (await BrokeOffAsync(step) is string reason)
    {
        string line = name + " broke off: " + players.Mask(reason);
        Console.WriteLine("FAILED: " + line);
        brokeOffSteps.Add(line);
    }
}

// Runs a step: the reason it broke off (a step after which it cannot go on, a network failure or a timeout), or null when
// it ran to its end. Every other exception is a defect of the check and ends the run.
static async Task<string?> BrokeOffAsync(Func<Task> step)
{
    try
    {
        await step();
        return null;
    }
    catch (CheckBrokeOffException broke)
    {
        return broke.Message;
    }
    catch (HttpRequestException broke)
    {
        return "network: " + broke.Message;
    }
    catch (TaskCanceledException broke)
    {
        return "timed out: " + broke.Message;
    }
}
