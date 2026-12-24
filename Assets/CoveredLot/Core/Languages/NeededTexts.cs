using System;

namespace CoveredLot.Core.Languages
{
    /// <summary>
    /// Which texts a language's table has to have. A counted text and a place's end are asked for in the forms the language has
    /// for them (<see cref="LanguageRules"/>), so the others are never said: Japanese has none of its own for 1, and English
    /// alone has one for a second place.
    /// </summary>
    public static class NeededTexts
    {
        /// <summary>Whether the game ever says the text of this key in the language.</summary>
        public static bool Needs(Language language, string key)
        {
            int form = key.IndexOf('.', StringComparison.Ordinal);
            if (form < 0)
            {
                return true;
            }

            string suffix = key.Substring(form);
            return suffix switch
            {
                OrdinalText.FirstSuffix => LanguageRules.PlaceFormFor(language, 1) == PlaceForm.First,
                OrdinalText.SecondSuffix => LanguageRules.PlaceFormFor(language, 2) == PlaceForm.Second,
                OrdinalText.ThirdSuffix => LanguageRules.PlaceFormFor(language, 3) == PlaceForm.Third,
                _ => !suffix.EndsWith(CountedText.OneSuffix, StringComparison.Ordinal) || LanguageRules.FormFor(language, 1) == CountForm.One,
            };
        }
    }
}
