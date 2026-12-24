namespace CoveredLot.Core.Languages
{
    /// <summary>The words the game speaks: their language, and each text by its key.</summary>
    public interface IWords
    {
        Language Language { get; }

        /// <summary>The text of the key, which reads <paramref name="english"/> in English.</summary>
        string TextOf(string key, string english);
    }
}
