using System;
using System.Collections.Generic;
using CoveredLot.Core.Pictures;

namespace CoveredLot.Core.Languages
{
    /// <summary>
    /// A sentence about one of the lot's colours, whole for each of them: in many languages the words round a colour's name
    /// change with it, so no name is put into a sentence. Each has a key of its own, "SetCleared.blue".
    /// </summary>
    internal sealed class ColouredText
    {
        /// <summary>Where the English sentence has the colour's name.</summary>
        private const string ColourPlace = "{colour}";

        private readonly Dictionary<Swatch, string> _byColour;

        private ColouredText(Dictionary<Swatch, string> byColour) => _byColour = byColour;

        /// <summary>The sentence of the key as the words have it for each colour, which reads <paramref name="english"/> with the colour's name in English.</summary>
        internal static ColouredText Of(IWords words, string key, string english)
        {
            var byColour = new Dictionary<Swatch, string>();
            foreach (Swatch colour in Palette.Swatches)
            {
                byColour.Add(colour, words.TextOf(KeyOf(key, colour), InEnglish(english, colour)));
            }

            return new ColouredText(byColour);
        }

        /// <summary>The sentence about this colour, with the parts in its places.</summary>
        internal string For(Swatch colour, params string[] parts) => Pattern.Fill(_byColour[colour], parts);

        /// <summary>The key of a text's sentence about the colour.</summary>
        internal static string KeyOf(string key, Swatch colour) => key + "." + EnglishNameOf(colour);

        /// <summary>The English sentence with the colour's name in its place.</summary>
        internal static string InEnglish(string sentence, Swatch colour) => sentence.Replace(ColourPlace, EnglishNameOf(colour), StringComparison.Ordinal);

        private static string EnglishNameOf(Swatch colour) => colour switch
        {
            Swatch.Red => "red",
            Swatch.Blue => "blue",
            Swatch.Yellow => "yellow",
            Swatch.Green => "green",
            Swatch.Pink => "pink",
            Swatch.Orange => "orange",
            _ => throw new ArgumentOutOfRangeException(nameof(colour), colour, "The game has no name for this colour."),
        };
    }
}
