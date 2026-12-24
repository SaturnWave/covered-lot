namespace CoveredLot.Core.Languages
{
    /// <summary>One of the game's texts in another language, with the English it was made from.</summary>
    public sealed class TranslatedText
    {
        /// <param name="key">What the game knows the text by (<see cref="IWords.TextOf"/>).</param>
        /// <param name="english">The English it was made from.</param>
        /// <param name="text">What the language says.</param>
        public TranslatedText(string key, string english, string text)
        {
            Key = key;
            English = english;
            Text = text;
        }

        public string Key { get; }

        public string English { get; }

        public string Text { get; }
    }
}
