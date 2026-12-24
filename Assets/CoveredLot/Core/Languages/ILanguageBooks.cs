using PuzzleCore;

namespace CoveredLot.Core.Languages
{
    /// <summary>Where the phone keeps the language the player chose (<see cref="LanguageBook"/>).</summary>
    public interface ILanguageBooks
    {
        /// <summary>The book kept; None while there is none, or when it does not read.</summary>
        Option<LanguageBook> Read();

        void Write(LanguageBook book);
    }
}
