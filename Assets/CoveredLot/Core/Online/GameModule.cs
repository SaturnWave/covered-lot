using System;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The game's two modules on Unity Cloud, built from the same code, each of which keeps data of its own
    /// (docs/live-server.md). Closed set.
    /// </summary>
    public enum GameModule
    {
        /// <summary>The tests': the trial and development builds, the bots and the live checks call it (U30).</summary>
        Tests,

        /// <summary>The players': the version in the store calls it.</summary>
        Players,
    }

    /// <summary>The modules' names, which Cloud Code takes from their archives, CoveredLotCloud.ccm and CoveredLotLive.ccm.</summary>
    public static class GameModules
    {
        public const string TestsName = "CoveredLotCloud";

        public const string PlayersName = "CoveredLotLive";

        public static string NameOf(GameModule module) => module switch
        {
            GameModule.Tests => TestsName,
            GameModule.Players => PlayersName,
            _ => throw new ArgumentOutOfRangeException(nameof(module), module, "Not a module of the game's."),
        };
    }
}
