using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The credits (Q234; docs/design-q198/pick/settings.html, "credits"): the game's name over a lot that is half covered, who
    /// made it, and whose type and icons it has.
    /// </summary>
    public sealed class CreditsPicture
    {
        private CreditsPicture()
        {
        }

        public static CreditsPicture OfTheGame { get; } = new();

        /// <summary>"CREDITS"</summary>
        public string Title { get; } = Copy.CreditsHead;

        /// <summary>The first word of the game's name; the second is drawn on its plate.</summary>
        public string Name { get; } = Copy.TitleCovered;

        /// <summary>"A GAME BY", over the maker's name.</summary>
        public string MakerHead { get; } = Copy.GameByHead;

        /// <summary>"SATURNWAVE"</summary>
        public string Maker { get; } = Copy.Maker;

        public CreditPicture Type { get; } = new(Copy.TypeHead, ReadOnlyArray.Of(Copy.TypeName, Copy.TypeAuthors, Copy.TypeLicence));

        public CreditPicture Icons { get; } = new(Copy.IconsHead, ReadOnlyArray.Of(Copy.IconsName, Copy.IconsLicence));

        /// <summary>"MADE WITH UNITY"</summary>
        public string Engine { get; } = Copy.MadeWithUnity;

        /// <summary>The numbers of the pieces on the lot that have covers of their own, the first one's first; the smaller lots have one of them.</summary>
        public ReadOnlyArray<string> CoverNumbers { get; } = ReadOnlyArray.Of(Copy.CoverNumber(1), Copy.CoverNumber(2));
    }

    /// <summary>One thing the game has from others: what it is, and on lines of its own its name, its authors and its licence.</summary>
    public sealed class CreditPicture
    {
        internal CreditPicture(string heading, ReadOnlyArray<string> lines)
        {
            Heading = heading;
            Lines = lines;
        }

        public string Heading { get; }

        public ReadOnlyArray<string> Lines { get; }
    }
}
