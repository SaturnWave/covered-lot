namespace CoveredLot.Core.Languages
{
    /// <summary>The words of the languages the game has been translated into, which the build holds.</summary>
    public interface IWordTables
    {
        /// <summary>Whether the build holds this language's words. English is what the others are translated from, and has none here.</summary>
        bool Has(Language language);

        /// <summary>The words of a language it has.</summary>
        IWords WordsOf(Language language);
    }
}
