using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The live check's steps for a game that is too old for its server (docs/server-versions.md): Cloud Code still refuses a
    /// call to a function, and to a module, that are not there in the way by which the phone knows that it needs an update.
    /// </summary>
    public static class OldGameCheck
    {
        /// <summary>Names of a function and of a module that the game never has.</summary>
        private const string NoFunction = "TestOfNoFunction";
        private const string NoModule = "TestOfNoModule";

        public static async Task RunAsync(UgsRest ugs, TestPlayer player, CheckReport report)
        {
            Reply noFunction = await ugs.CallAsync(player, NoFunction, new JObject());
            report.Expect(SaysTooOld(noFunction), "a function that is not there tells the phone that the game is too old", noFunction);

            Reply noModule = await ugs.CallAsync(player, NoModule, ModuleCall.GetDailyFunction, new JObject());
            report.Expect(SaysTooOld(noModule), "a module that is not there tells the phone that the game is too old", noModule);
        }

        private static bool SaysTooOld(Reply reply) => ModuleRefusal.SaysTooOld((long)reply.Status, reply.Text);
    }
}
