using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud.Check
{
    /// <summary>The module's functions that only a schedule's trigger calls (<see cref="ScheduledCall"/>).</summary>
    public static class ScheduledFunctions
    {
        /// <summary>Calls the function as the player, which its access rule must deny.</summary>
        public static async Task ExpectDeniedAsync(UgsRest ugs, TestPlayer player, string function, CheckReport report)
        {
            Reply denied = await ugs.CallAsync(player, function, new JObject());
            report.Expect(denied.IsDeniedByAccessRule, "a player's call to " + function + " is denied by its access rule (403, code 56)", denied.StatusAndCode());
        }
    }
}
