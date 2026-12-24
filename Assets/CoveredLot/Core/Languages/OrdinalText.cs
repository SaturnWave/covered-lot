using System;

namespace CoveredLot.Core.Languages
{
    /// <summary>What ends the number of a place, in the forms its language has for one (<see cref="PlaceForm"/>).</summary>
    internal sealed class OrdinalText
    {
        /// <summary>What is put after the key for each of its forms.</summary>
        internal const string FirstSuffix = ".first";
        internal const string SecondSuffix = ".second";
        internal const string ThirdSuffix = ".third";
        private const string OtherSuffix = ".other";

        private readonly Language _language;
        private readonly string _first;
        private readonly string _second;
        private readonly string _third;
        private readonly string _other;

        private OrdinalText(Language language, string first, string second, string third, string other)
        {
            _language = language;
            _first = first;
            _second = second;
            _third = third;
            _other = other;
        }

        /// <summary>The ends of the key as the words have them, which read as given in English.</summary>
        internal static OrdinalText Of(IWords words, string key, string first, string second, string third, string other) => new(
            words.Language,
            words.TextOf(key + FirstSuffix, first),
            words.TextOf(key + SecondSuffix, second),
            words.TextOf(key + ThirdSuffix, third),
            words.TextOf(key + OtherSuffix, other));

        /// <summary>What ends the number of this place: "ST" for 1 in English.</summary>
        internal string For(int place) => LanguageRules.PlaceFormFor(_language, place) switch
        {
            PlaceForm.First => _first,
            PlaceForm.Second => _second,
            PlaceForm.Third => _third,
            PlaceForm.Other => _other,
            _ => throw new ArgumentOutOfRangeException(nameof(place), place, "There is no end for this place's form."),
        };
    }
}
