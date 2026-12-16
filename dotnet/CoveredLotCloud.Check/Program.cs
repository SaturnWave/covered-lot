using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using CoveredLotCloud;
using CoveredLotCloud.Check;

// The live check (tools/cloud-check.sh): makes an anonymous test player in production, writes its id to the player file
// before anything else, runs the steps, and deletes the player's Cloud Save data even when a step failed. The board score
// and the account are deleted afterwards by the script, with the UGS tool. Exit codes: 0 every expectation held; 1 one
// failed or no player was made, and no Cloud Save data is left; 2 wrong arguments; 3 the Cloud Save data may be left.
if (args.Length != 4 || args[0] != "--project-id" || args[2] != "--player-file")
{
    Console.Error.WriteLine("usage: CoveredLotCloud.Check --project-id <id> --player-file <path>");
    return 2;
}

string projectId = args[1];
string playerFile = args[3];
TestRecords records = TestRecords.OfLevelOne(new EmbeddedLevelTexts());
var judge = new WinCheck(ServerLevels.Load(new EmbeddedLevelTexts()));

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
var ugs = new UgsRest(http, projectId);
TestPlayer? player = null;
string? noPlayer = await RunStepAsync(async () => player = await ugs.SignUpAsync());
if (noPlayer is not null || player is null)
{
    Console.WriteLine("FAILED: no test player: " + noPlayer);
    return 1;
}

string? folder = Path.GetDirectoryName(Path.GetFullPath(playerFile));
if (folder is not null)
{
    Directory.CreateDirectory(folder);
}

File.WriteAllText(playerFile, player.Id + "\n");
Console.WriteLine("made " + player);

var check = new LiveCheck(ugs, player, records, judge);
string? brokeOff = await RunStepAsync(check.RunAsync);
string? deletionBrokeOff = await RunStepAsync(check.DeleteCloudSaveAsync);

foreach (string failure in check.Failures)
{
    Console.WriteLine("failure: " + failure);
}

if (deletionBrokeOff is not null)
{
    Console.WriteLine("FAILED: the Cloud Save deletion broke off: " + deletionBrokeOff);
    return 3;
}

if (brokeOff is not null)
{
    Console.WriteLine("FAILED: the steps broke off: " + brokeOff);
}

return brokeOff is null && check.Failures.Count == 0 ? 0 : 1;

// Runs a step: the reason it broke off (no player from the sign-up, a network failure or a timeout), or null when it ran
// to its end. Every other exception is a defect of the check and ends the run.
static async Task<string?> RunStepAsync(Func<Task> step)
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
