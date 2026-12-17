using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using CoveredLotCloud;
using CoveredLotCloud.Check;

// The live check and the bots' run against production (tools/cloud-check.sh; docs/unity-cloud-lead-part.md section 5,
// docs/daily-lot-server.md sections 3 and 4). Each test player's id goes to the player file before the player is used.
// The live check runs the win's steps, the access probes and the Daily Lot's steps; the bots' run plays today's test
// board with the number of bots given. Then every player's Cloud Save data is deleted, even when a step failed, broke off
// or ended the run with a defect; the script deletes the board scores and the accounts afterwards, with the UGS tool.
// Exit codes: 0 every expectation held; 1 one failed, a step broke off or no player was made, and no player's Cloud Save
// data is left; 2 wrong arguments; 3 a player's Cloud Save data may be left.
if (!CheckOptions.Parse(args).TryGet(out CheckOptions? options))
{
    Console.Error.WriteLine(CheckOptions.Usage);
    return 2;
}

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
var ugs = new UgsRest(http, options.ProjectId);
var players = new TestPlayers(ugs, options.PlayerFile);
var report = new CheckReport(players);
var brokeOff = new List<string>();
var deletion = new CheckReport(players);
var deletionBrokeOff = new List<string>();
try
{
    switch (options.Run)
    {
        case CheckRun.Live:
            await RunTheLiveCheckAsync();
            break;
        case CheckRun.Bots bots:
            await RunStepAsync("the bots' run", () => new BotsRun(ugs, players, report).RunAsync(bots.Count), brokeOff);
            break;
        default:
            throw new InvalidOperationException("The options give no run this program knows.");
    }
}
finally
{
    foreach (TestPlayer player in players.Made)
    {
        await RunStepAsync("the Cloud Save deletion of " + player, () => CloudSaveDeletion.RunAsync(ugs, player, deletion), deletionBrokeOff);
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
    await RunStepAsync("the Daily Lot's steps", () => new DailyCheck(ugs, players, report).RunAsync(first), brokeOff);
}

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
