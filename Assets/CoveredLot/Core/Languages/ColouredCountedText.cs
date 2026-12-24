using System.Collections.Generic;
using CoveredLot.Core.Pictures;

namespace CoveredLot.Core.Languages
{
    /// <summary>A sentence about so many pieces of one of the lot's colours, whole for each colour (<see cref="ColouredText"/>) in each form of a count.</summary>
    internal sealed class ColouredCountedText
    {
        private readonly Dictionary<Swatch, CountedText> _byColour;

        private ColouredCountedText(Dictionary<Swatch, CountedText> byColour) => _byColour = byColour;

        /// <summary>The sentence of the key as the words have it for each colour, which reads <paramref name="one"/> and <paramref name="other"/> with the colour's name in English.</summary>
        internal static ColouredCountedText Of(IWords words, string key, string one, string other)
        {
            var byColour = new Dictionary<Swatch, CountedText>();
            foreach (Swatch colour in Palette.Swatches)
            {
                byColour.Add(colour, CountedText.Of(
                    words, ColouredText.KeyOf(key, colour), ColouredText.InEnglish(one, colour), ColouredText.InEnglish(other, colour)));
            }

            return new ColouredCountedText(byColour);
        }

        /// <summary>The sentence about so many pieces of this colour, with the parts in its places: the first is the count's own.</summary>
        internal string For(int count, Swatch colour, params string[] parts) => _byColour[colour].For(count, parts);
    }
}
