namespace CoveredLot.Core.Languages
{
    /// <summary>The language the player chose, as the phone keeps it. Until they choose one there is no book, and the game follows their phone.</summary>
    public sealed class LanguageBook
    {
        public LanguageBook(Language chosen) => Chosen = chosen;

        public Language Chosen { get; }
    }
}
