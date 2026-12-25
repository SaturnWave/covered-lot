using System;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// The game's module on Unity Cloud, as the Daily Lot's desk asks it (Q182). Each call answers once, on the game's
    /// thread, and may take seconds; None is no answer, when the phone is offline, the sign-in failed or a service did.
    /// </summary>
    public interface IDailyServer
    {
        /// <summary>Asks for the lot of the server's day, which opens the player's first try at it unless it is open or counted.</summary>
        void GetDaily(Action<Option<DailyAnswer>> answered);

        /// <summary>
        /// Asks how the server's day stands for a player whose first try at it has been counted: with their result and everyone's
        /// figures. It opens nothing. Without such a try, as when the day has just turned over, the answer holds no lot.
        /// </summary>
        void LookAtDaily(Action<Option<DailyAnswer>> answered);

        /// <summary>Sends the record of a first try that has ended, for the server to count.</summary>
        void SubmitDaily(ActionRecord<Exit> record, Action<Option<DailyRecordAnswer>> answered);
    }
}
