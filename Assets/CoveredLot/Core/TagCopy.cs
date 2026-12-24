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
        internal const string UnderATarp = "UNDER A TARP";
        internal const string ANewTag = "A NEW TAG";

        /// <summary>The card's plate.</summary>
        internal const string GotIt = "GOT IT";

        /// <summary>The card's title: "Read" and "its tag.", or what the tag says, as in "Touches" and "2 yellow.".</summary>
        internal static ReadOnlyArray<string> NewTagTitle(LotClue tag) => tag switch
        {
            LotClue.Not => ReadOnlyArray.Of("Read", "its tag."),
            LotClue.Ahead { Relation: AheadRelation.Same } => ReadOnlyArray.Of("Same as", "ahead."),
            LotClue.Ahead { Relation: AheadRelation.Differs } => ReadOnlyArray.Of("Differs", "from ahead."),
            LotClue.Touch touch => ReadOnlyArray.Of("Touches", CountOrNo(touch.Count) + " " + NameOf(touch.Colour) + "."),
            _ => throw new UnknownEngineCaseException(tag),
        };

        /// <summary>What the tag means, in two lines: for "not R" a sentence each, and else one sentence.</summary>
        internal static ReadOnlyArray<string> NewTagMeaning(LotClue tag) => tag switch
        {
            LotClue.Not not => ReadOnlyArray.Of("Its colour is hidden.", "This tag says it is not " + NameOf(not.Colour) + "."),
            LotClue.Ahead { Relation: AheadRelation.Same } => ReadOnlyArray.Of("At the start, the first piece", "in its way has the same colour."),
            LotClue.Ahead { Relation: AheadRelation.Differs } => ReadOnlyArray.Of("At the start, the first piece", "in its way has another colour."),
            LotClue.Touch { Count: 0 } none => ReadOnlyArray.Of("At the start,", "no " + NameOf(none.Colour) + " piece touches it."),
            LotClue.Touch { Count: 1 } one => ReadOnlyArray.Of("At the start, exactly", "1 " + NameOf(one.Colour) + " piece touches it."),
            LotClue.Touch more => ReadOnlyArray.Of("At the start, exactly", Number(more.Count) + " " + NameOf(more.Colour) + " pieces touch it."),
            _ => throw new UnknownEngineCaseException(tag),
        };

        private static string CountOrNo(int count) => count == 0 ? "no" : Number(count);
    }
}
