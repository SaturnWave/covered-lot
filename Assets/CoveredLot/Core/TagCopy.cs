using CoveredLot.Core.Languages;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core
{
    /// <summary>
    /// The words of the cards that explain a new kind of tag (Q230, Q234; docs/design-q198/STATES-Q230.md, 2.2). Their lines are
    /// broken by hand, and they name the colour and the count of the level's own tag.
    /// </summary>
    public static partial class Copy
    {
        /// <summary>The heading of the first kind's card, which comes with the first covered pieces, and of the others'.</summary>
        internal static string UnderATarp => Say("UNDER A TARP");
        internal static string ANewTag => Say("A NEW TAG");

        /// <summary>The card's plate.</summary>
        internal static string GotIt => Say("GOT IT");

        /// <summary>The card's title: "Read" and "its tag.", or what the tag says, as in "Touches" and "2 yellow.".</summary>
        internal static ReadOnlyArray<string> NewTagTitle(LotClue tag) => tag switch
        {
            LotClue.Not => ReadItsTag,
            LotClue.Ahead { Relation: AheadRelation.Same } => SameAsAheadTitle,
            LotClue.Ahead { Relation: AheadRelation.Differs } => DiffersFromAheadTitle,
            LotClue.Touch { Count: 0 } none => LinesOf(TouchesNoneTitle.For(Palette.SwatchOf(none.Colour))),
            LotClue.Touch some => LinesOf(TouchesTitle.For(some.Count, Palette.SwatchOf(some.Colour), Number(some.Count))),
            _ => throw new UnknownEngineCaseException(tag),
        };

        /// <summary>Over the first tag's picture.</summary>
        private static ReadOnlyArray<string> ReadItsTag => SayLines("Read\nits tag.");

        /// <summary>Over the picture of a tag that says "same as ahead".</summary>
        private static ReadOnlyArray<string> SameAsAheadTitle => SayLines("Same as\nahead.");

        /// <summary>Over the picture of one that says "differs from ahead".</summary>
        private static ReadOnlyArray<string> DiffersFromAheadTitle => SayLines("Differs\nfrom ahead.");

        /// <summary>Over the picture of one that says "touches 0" and a colour.</summary>
        private static ColouredText TouchesNoneTitle => SayOfColour("Touches\nno {colour}.");

        /// <summary>Over the picture of one that says "touches 1" or more and a colour.</summary>
        private static ColouredCountedText TouchesTitle => SayCountedOfColour("Touches\n1 {colour}.", "Touches\n{0} {colour}.");

        /// <summary>What the tag means, in two lines: for "not R" a sentence each, and else one sentence.</summary>
        internal static ReadOnlyArray<string> NewTagMeaning(LotClue tag) => tag switch
        {
            LotClue.Not not => LinesOf(NotMeans.For(Palette.SwatchOf(not.Colour))),
            LotClue.Ahead { Relation: AheadRelation.Same } => SameAsAheadMeans,
            LotClue.Ahead { Relation: AheadRelation.Differs } => DiffersFromAheadMeans,
            LotClue.Touch { Count: 0 } none => LinesOf(TouchesNoneMeans.For(Palette.SwatchOf(none.Colour))),
            LotClue.Touch some => LinesOf(TouchesMeans.For(some.Count, Palette.SwatchOf(some.Colour), Number(some.Count))),
            _ => throw new UnknownEngineCaseException(tag),
        };

        /// <summary>What the tag says about the covered piece it hangs on: "not" and a colour.</summary>
        private static ColouredText NotMeans => SayOfColour("Its colour is hidden.\nThis tag says it is not {colour}.");

        private static ReadOnlyArray<string> SameAsAheadMeans => SayLines("At the start, the first piece\nin its way has the same colour.");

        private static ReadOnlyArray<string> DiffersFromAheadMeans => SayLines("At the start, the first piece\nin its way has another colour.");

        /// <summary>What "touches 0" and a colour says.</summary>
        private static ColouredText TouchesNoneMeans => SayOfColour("At the start,\nno {colour} piece touches it.");

        /// <summary>What "touches 1" or more and a colour says.</summary>
        private static ColouredCountedText TouchesMeans => SayCountedOfColour(
            "At the start, exactly\n1 {colour} piece touches it.", "At the start, exactly\n{0} {colour} pieces touch it.");
    }
}
