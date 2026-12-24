using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Tags
{
    /// <summary>The kinds of tags, and which of them a level's tag is.</summary>
    public static class TagKinds
    {
        /// <summary>Every kind, in the order the player's book keeps them.</summary>
        public static ReadOnlyArray<TagKind> All { get; } = ReadOnlyArray.Of(
            TagKind.NotAColour, TagKind.SameAsAhead, TagKind.DiffersFromAhead, TagKind.TouchesAColour);

        public static TagKind Of(LotClue tag) => tag switch
        {
            LotClue.Not => TagKind.NotAColour,
            LotClue.Ahead { Relation: AheadRelation.Same } => TagKind.SameAsAhead,
            LotClue.Ahead { Relation: AheadRelation.Differs } => TagKind.DiffersFromAhead,
            LotClue.Touch => TagKind.TouchesAColour,
            _ => throw new UnknownEngineCaseException(tag),
        };
    }
}
