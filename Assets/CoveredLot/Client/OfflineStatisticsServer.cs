using System;
using CoveredLot.Core.Data;

namespace CoveredLot.Client
{
    /// <summary>
    /// Statistics that never answer, as an offline phone finds them: those of a game over a folder of the tests' or the bot's
    /// own (<see cref="GameRoot.SaveFolderForTests"/>), so that no test's play is ever counted.
    /// </summary>
    internal sealed class OfflineStatisticsServer : IStatisticsServer
    {
        private OfflineStatisticsServer()
        {
        }

        public static OfflineStatisticsServer Instance { get; } = new();

        public void Post(string body, Action<StatisticsAnswer> answered) => answered(StatisticsAnswer.NoAnswer);
    }
}
