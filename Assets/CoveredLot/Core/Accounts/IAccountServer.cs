using System;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// The game's servers as the player's account itself needs them: they sign the player in to it, and delete it with their data
    /// (Q115). Each deletion answers once, on the game's thread: whether what it deletes is gone, now or before, or false when it
    /// had no answer or was not done. Either may be asked for again, and goes on where it stopped. None of these calls makes an
    /// account: with none there is nothing left to delete.
    /// </summary>
    public interface IAccountServer
    {
        /// <summary>
        /// Signs the player in to the account that the phone has, by the gate that the game's other calls go out by. When that one
        /// is no more, the phone hears of it (<see cref="AccountDesk.FoundNone"/>).
        /// </summary>
        void SignIn();

        /// <summary>Deletes what the servers hold of the player: their entries in the league, their duels and their own records.</summary>
        void DeleteData(Action<bool> answered);

        /// <summary>Deletes the account itself, by which alone the rest is found.</summary>
        void DeleteAccount(Action<bool> answered);
    }
}
