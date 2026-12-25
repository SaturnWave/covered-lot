using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud.Check
{
    /// <summary>The functions of the game's modules that only a schedule's trigger calls (<see cref="ScheduledCall"/>).</summary>
    public static class ScheduledFunctions
    {
        /// <summary>Calls the module's function as the player, which its access rule must deny.</summary>
        public static async Task ExpectDeniedAsync(UgsRest ugs, TestPlayer player, GameModule module, string function, CheckReport report)
        {
            Reply denied = await ugs.CallAsync(player, module, function, new JObject());
            report.Expect(
                denied.IsDeniedByAccessRule,
                "a player's call to " + function + " of " + GameModules.NameOf(module) + " is denied by its access rule (403, code 56)",
                denied.StatusAndCode());
        }
    }
}
