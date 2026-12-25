using System;
using PuzzleCore;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// Google Play Games on the phone, as the link of the player's account needs it (docs/play-games.md). It sleeps until it is
    /// asked for the first time, so that it hears nothing of a player who never presses CONNECT.
    /// </summary>
    public interface IPlayGames
    {
        /// <summary>
        /// Signs the player in to Google Play Games, in Google's own window when they are not signed in there yet, and answers
        /// once, on the game's thread, with a new code of theirs. None when it did not come to one: they closed the window, or
        /// Google did not answer.
        /// </summary>
        void SignIn(Action<Option<PlayGamesCode>> answered);
    }
}
