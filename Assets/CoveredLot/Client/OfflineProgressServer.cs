using System;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// A server for the copy of the player's progress that answers every call at once with no answer, as an offline phone's calls
    /// end, for the same games as <see cref="OfflineDailyServer"/>: the PlayMode tests' and the development bot's, which never
    /// reach Unity Cloud.
    /// </summary>
    internal sealed class OfflineProgressServer : IProgressServer
    {
        private OfflineProgressServer()
        {
        }

        public static OfflineProgressServer Instance { get; } = new();

        public void GetProgress(Action<Option<ProgressAnswer>> answered) => answered(Option.None<ProgressAnswer>());

        public void KeepProgress(ProgressCopy copy, Action<Option<ProgressAnswer>> answered) => answered(Option.None<ProgressAnswer>());
    }
}
