using PuzzleCore;

namespace CoveredLot.Core.Accounts
{
    /// <summary>What Google Play Games answers to the question who plays on the phone (<see cref="IPlayGames"/>).</summary>
    public sealed class PlayGamesAnswer
    {
        internal PlayGamesAnswer(Option<PlayGamesCode> code) => Code = code;

        /// <summary>A new code of the player's, who is signed in there; None when they are not.</summary>
        public Option<PlayGamesCode> Code { get; }
    }
}
