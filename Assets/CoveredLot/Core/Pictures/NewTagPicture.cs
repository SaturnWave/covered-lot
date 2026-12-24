using System.Linq;
using CoveredLot.Core.Tags;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The card that explains a kind of tag on the first lot that has one (Q230, Q234; docs/design-q198/pick/tag.html): what the
    /// lot's own tag says, in words, as the list under the lot has it, and as a small lot of its own.
    /// </summary>
    public sealed class NewTagPicture
    {
        private NewTagPicture(LotClue tag, ClueRow row)
        {
            Kind = TagKinds.Of(tag);
            Row = row;
            Heading = Kind == TagKind.NotAColour ? Copy.UnderATarp : Copy.ANewTag;
            Title = Copy.NewTagTitle(tag);
            Clue = Copy.TagParts(tag);
            Meaning = Copy.NewTagMeaning(tag);
            Lot = NewTagLot.Of(tag);
        }

        public TagKind Kind { get; }

        /// <summary>The row of the list that the tag is in, which stays lit beside the card where there is room for it.</summary>
        public ClueRow Row { get; }

        /// <summary>The number on the tag, which its piece on the lot has too: "1".</summary>
        public string Number => Row.Badge.Text;

        /// <summary>The red line at the top: "UNDER A TARP" on the first kind's card, "A NEW TAG" on the others'.</summary>
        public string Heading { get; }

        /// <summary>The large print, in its two lines: "Same as" and "ahead.".</summary>
        public ReadOnlyArray<string> Title { get; }

        /// <summary>The tag as the list prints it, without the others of its row: "not " and the colour red.</summary>
        public ReadOnlyArray<TagPart> Clue { get; }

        /// <summary>What the tag means, in two lines.</summary>
        public ReadOnlyArray<string> Meaning { get; }

        /// <summary>Whether those are two sentences, the second in lighter print, rather than one.</summary>
        public bool MeaningIsInTwo => Kind == TagKind.NotAColour;

        public NewTagLot Lot { get; }

        /// <summary>The card's one plate.</summary>
        public string Plate { get; } = Copy.GotIt;

        /// <summary>The card for this tag of the level.</summary>
        public static NewTagPicture Of(LotLevel level, LotClue tag) => new(tag, CluePicture.Of(level).Rows.First(row => row.Piece == tag.On));
    }
}
