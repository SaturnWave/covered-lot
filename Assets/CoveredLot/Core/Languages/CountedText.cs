namespace CoveredLot.Core.Languages
{
    /// <summary>A text that goes by a count, in the forms its language has for one: "1 bay free" and "{0} bays free".</summary>
    internal sealed class CountedText
    {
        /// <summary>What is put after a counted text's key for each of its forms.</summary>
        internal const string OneSuffix = ".one";
        internal const string OtherSuffix = ".other";

        private readonly Language _language;
        private readonly string _one;
        private readonly string _other;

        private CountedText(Language language, string one, string other)
        {
            _language = language;
            _one = one;
            _other = other;
        }

        /// <summary>The text of the key as the words have it, which reads <paramref name="one"/> and <paramref name="other"/> in English.</summary>
        internal static CountedText Of(IWords words, string key, string one, string other) =>
            new(words.Language, words.TextOf(key + OneSuffix, one), words.TextOf(key + OtherSuffix, other));

        /// <summary>The text for the count, with the parts in its places: the first is the count's own.</summary>
        internal string For(int count, params string[] parts) =>
            Pattern.Fill(LanguageRules.FormFor(_language, count) == CountForm.One ? _one : _other, parts);
    }
}
