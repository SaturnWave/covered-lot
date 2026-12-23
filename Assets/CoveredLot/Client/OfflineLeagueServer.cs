using System;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// A league server that answers every call at once with no answer, as an offline phone's calls end, for the same games as
    /// <see cref="OfflineDailyServer"/>: the PlayMode tests' and the development bot's, which never reach Unity Cloud.
    /// </summary>
    internal sealed class OfflineLeagueServer : ILeagueServer
    {
        private OfflineLeagueServer()
        {
        }

        public static OfflineLeagueServer Instance { get; } = new();

        public void GetLeague(bool withMonth, Action<Option<LeagueAnswer>> answered) => answered(Option.None<LeagueAnswer>());

        public void LeaveLeague(Action<bool> answered) => answered(false);

        public void ChooseSign(Option<PlayerSign> sign, Action<bool> answered) => answered(false);
    }
}
