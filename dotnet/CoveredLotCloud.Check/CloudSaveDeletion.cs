using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// Step 6's Cloud Save part (docs/unity-cloud-lead-part.md section 5), for each test player a run made: DeleteMyData,
    /// timed, then no item in any access class a player reads. A deletion that failed on the way goes on where it stopped when
    /// it is asked for again (docs/duel-server.md section 9), so a failed call is made again, as the phone makes it, up to
    /// <see cref="MostCalls"/> times; the expectation fails all the same. A failed expectation here means the player may still
    /// hold Cloud Save data, so the run ends with exit code 3 and tools/cloud-check.sh keeps the accounts.
    /// </summary>
    public sealed class CloudSaveDeletion
    {
        /// <summary>The most calls of DeleteMyData for one player.</summary>
        public const int MostCalls = 3;

        /// <summary>The access classes a player reads its own items in, as paths: Default, Protected and Public.</summary>
        private static readonly string[] AccessClassPaths = { "", "protected/", "public/" };

        private readonly UgsRest _ugs;
        private readonly CheckReport _report;
        private readonly TimedCalls _deletions = new(ModuleCall.DeleteMyDataFunction);

        public CloudSaveDeletion(UgsRest ugs, CheckReport report)
        {
            _ugs = ugs;
            _report = report;
        }

        /// <summary>How the DeleteMyData calls answered and how long they took, for the console.</summary>
        public string Times => _deletions.ToString();

        public async Task RunAsync(TestPlayer player)
        {
            var left = new List<string>();
            double milliseconds = await DeleteAsync(player, left);
            Reply[] listed = await Task.WhenAll(AccessClassPaths.Select(path => _ugs.ItemsAsync(player, path)));
            foreach ((string accessClass, Reply items) in AccessClassPaths.Zip(listed))
            {
                if (items.Status != HttpStatusCode.OK || items.ItemCount() != 0)
                {
                    left.Add("the " + Named(accessClass) + " items answered " + items.Describe());
                }
            }

            _report.Expect(
                left.Count == 0, player + " holds no Cloud Save item after DeleteMyData (" + TimedCalls.Shown(milliseconds) + ")", string.Join("; ", left));
        }

        /// <summary>DeleteMyData for the player until a call succeeds, each failed one noted; how long the last call took.</summary>
        private async Task<double> DeleteAsync(TestPlayer player, List<string> failed)
        {
            double milliseconds = 0;
            for (int call = 1; call <= MostCalls; call++)
            {
                (Reply deleted, milliseconds) = await _deletions.TimedAsync(() => _ugs.CallAsync(player, ModuleCall.DeleteMyDataFunction, new JObject()));
                if (deleted.Status == HttpStatusCode.OK)
                {
                    break;
                }

                failed.Add("DeleteMyData answered " + deleted.Describe() + " after " + TimedCalls.Shown(milliseconds));
            }

            return milliseconds;
        }

        private static string Named(string accessClass) => accessClass.Length == 0 ? "Default" : accessClass.TrimEnd('/');
    }
}
