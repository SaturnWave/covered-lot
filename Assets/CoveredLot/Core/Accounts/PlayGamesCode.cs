using System.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// The code by which Google Play Games vouches for the player to the game's sign-in service. It is good for one sign-in and
    /// for a short while, and until then it is a key to their account: so it is kept nowhere and written into no log.
    /// </summary>
    public sealed class PlayGamesCode
    {
        /// <summary>The most characters taken for a code, many more than Google's have.</summary>
        private const int MostCharacters = 2048;

        private PlayGamesCode(string text) => Text = text;

        /// <summary>The code as Google gave it, for the sign-in service alone.</summary>
        public string Text { get; }

        /// <summary>The code in the text that Google gave; None when that is none, being empty, endless or not of printed characters alone.</summary>
        public static Option<PlayGamesCode> Parse(string text) =>
            text.Length > 0 && text.Length <= MostCharacters && text.All(character => character > ' ' && character <= '~')
                ? Option.Some(new PlayGamesCode(text))
                : Option.None<PlayGamesCode>();
    }
}
