using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// Step 6's Cloud Save part (docs/unity-cloud-lead-part.md section 5), for each test player a run made: DeleteMyData,
    /// then no item in any access class a player reads. A failed expectation here means the player may still hold Cloud
    /// Save data, so the run ends with exit code 3 and tools/cloud-check.sh keeps the accounts.
    /// </summary>
    public static class CloudSaveDeletion
    {
        /// <summary>The access classes a player reads its own items in, as paths: Default, Protected and Public.</summary>
        private static readonly string[] AccessClassPaths = { "", "protected/", "public/" };

        public static async Task RunAsync(UgsRest ugs, TestPlayer player, CheckReport report)
        {
            var left = new List<string>();
            Reply deleted = await ugs.CallAsync(player, ModuleCall.DeleteMyDataFunction, new JObject());
            if (deleted.Status != HttpStatusCode.OK)
            {
                left.Add("DeleteMyData answered " + deleted.Describe());
            }

            foreach (string accessClass in AccessClassPaths)
            {
                Reply items = await ugs.ItemsAsync(player, accessClass);
                if (items.Status != HttpStatusCode.OK || items.ItemCount() != 0)
                {
                    left.Add("the " + Named(accessClass) + " items answered " + items.Describe());
                }
            }

            report.Expect(left.Count == 0, player + " holds no Cloud Save item after DeleteMyData", string.Join("; ", left));
        }

        private static string Named(string accessClass) => accessClass.Length == 0 ? "Default" : accessClass.TrimEnd('/');
    }
}
