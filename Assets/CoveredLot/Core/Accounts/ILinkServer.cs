using System;
using CoveredLot.Core.Progress;
using PuzzleCore;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// The game's servers as the link of the player's account with their Google Play Games needs them (docs/play-games.md): the
    /// phone's own account, here, and the one that Google Play Games is linked with, there. Each call answers once, on the
    /// game's thread. <see cref="ConnectDesk"/> makes them alone with the servers, as they settle which account the phone goes
    /// on with.
    /// </summary>
    public interface ILinkServer
    {
        /// <summary>
        /// Links the phone's account with the Google Play Games of the code's player. A phone without an account is signed in to
        /// the one that is linked with it, or to a new one that is.
        /// </summary>
        void Link(PlayGamesCode code, Action<LinkAnswer> answered);

        /// <summary>Shows the phone's own account; None without an answer.</summary>
        void LookHere(Action<Option<SeenAccount>> answered);

        /// <summary>
        /// Reaches, beside the phone's own account, the one that is linked with the Google Play Games of the code's player, and
        /// shows it. None without an answer, or when there is none.
        /// </summary>
        void LookThere(PlayGamesCode code, Action<Option<SeenAccount>> answered);

        /// <summary>Joins this copy of the player's progress with what the phone's own account keeps of it, and says whether that is done.</summary>
        void BringHere(ProgressCopy copy, Action<bool> answered);

        /// <summary>Deletes the account that was looked at there, with all that the servers hold of it, and says whether it is gone.</summary>
        void DeleteThere(Action<bool> answered);

        /// <summary>The phone is done with the account there, and keeps no way back to it.</summary>
        void LeaveThere();
    }
}
