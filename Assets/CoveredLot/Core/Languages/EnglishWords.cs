namespace CoveredLot.Core.Languages
{
    /// <summary>The game's own words, as its code has them.</summary>
    public sealed class EnglishWords : IWords
    {
        private EnglishWords()
        {
        }

        public static EnglishWords Instance { get; } = new();

        public Language Language => Language.English;

        public string TextOf(string key, string english) => english;
    }
}
