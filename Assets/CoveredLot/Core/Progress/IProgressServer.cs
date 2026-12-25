using System;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Progress
{
    /// <summary>The game's server as the phone keeps up the copy of the player's progress over it (docs/play-games.md). Each call answers once: with nothing when no answer came.</summary>
    public interface IProgressServer
    {
        /// <summary>Asks what is kept of the player.</summary>
        void GetProgress(Action<Option<ProgressAnswer>> answered);

        /// <summary>Sends the phone's copy, which the server joins with the one it keeps; the answer has what they come to.</summary>
        void KeepProgress(ProgressCopy copy, Action<Option<ProgressAnswer>> answered);
    }
}
