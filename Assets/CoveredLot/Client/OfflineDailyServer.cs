using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLot.Client
{
    /// <summary>
    /// A Daily Lot server that answers every call at once with no answer, as an offline phone's calls end: the game's
    /// PlayMode tests and the development bot's legs, which open the game over a folder of their own
    /// (<see cref="GameRoot.SaveFolderForTests"/>), take it, so that they never reach Unity Cloud.
    /// </summary>
    internal sealed class OfflineDailyServer : IDailyServer
    {
        private OfflineDailyServer()
        {
        }

        public static OfflineDailyServer Instance { get; } = new();

        public void GetDaily(Action<Option<DailyAnswer>> answered) => answered(Option.None<DailyAnswer>());

        public void LookAtDaily(Action<Option<DailyAnswer>> answered) => answered(Option.None<DailyAnswer>());

        public void SubmitDaily(ActionRecord<Exit> record, Action<Option<DailyRecordAnswer>> answered) => answered(Option.None<DailyRecordAnswer>());
    }
}
