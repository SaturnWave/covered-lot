using System;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// The game's servers as the deletion of a player's data reaches them (Q115). Each call answers once, on the game's thread:
    /// whether what it deletes is gone, now or before, or false when it had no answer or was not done. Either may be asked for
    /// again, and goes on where it stopped. None makes an account: with none there is nothing left to delete.
    /// </summary>
    public interface IAccountServer
    {
        /// <summary>Deletes what the servers hold of the player: their entries in the league, their duels and their own records.</summary>
        void DeleteData(Action<bool> answered);

        /// <summary>Deletes the account itself, by which alone the rest is found.</summary>
        void DeleteAccount(Action<bool> answered);
    }
}
