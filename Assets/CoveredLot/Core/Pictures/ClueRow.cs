using System.Collections.Generic;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// One row of the tags list (design section 9): a vehicle that carries tags, its badge, and what each of its tags says,
    /// in the level's order of its tags, which is canonical for every shipped level, as in "not R" and "not Y"; and the same
    /// tags as the design's runs of words and colours (<see cref="Parts"/>).
    /// </summary>
    public sealed class ClueRow
    {
        internal ClueRow(PieceId piece, ClueNumber badge, ReadOnlyArray<LotClue> clues)
        {
            var tags = new List<string>();
            var parts = new List<TagPart>();
            foreach (LotClue clue in clues)
            {
                if (tags.Count > 0)
                {
                    parts.Add(new TagPart.Words(Copy.TagSeparatorText));
                }

                tags.Add(Copy.TagText(clue));
                parts.AddRange(Copy.TagParts(clue));
            }

            Piece = piece;
            Badge = badge;
            Tags = ReadOnlyArray.CopyOf(tags);
            Parts = ReadOnlyArray.CopyOf(parts);
            Line = Copy.TagLine(tags);
        }

        /// <summary>The vehicle the row is about.</summary>
        public PieceId Piece { get; }

        /// <summary>The vehicle's number, which its tile and its ghost show too.</summary>
        public ClueNumber Badge { get; }

        /// <summary>What each of the vehicle's tags says, one or more.</summary>
        public ReadOnlyArray<string> Tags { get; }

        /// <summary>The tags as the row shows them after its badge: "not R, not Y".</summary>
        public string Line { get; }

        /// <summary>
        /// The tags as the design's runs: the words "not ", the colour red, the words ", ", the words "not " and the colour
        /// yellow for "not R, not Y". Their words and letters, read in order, give <see cref="Line"/>.
        /// </summary>
        public ReadOnlyArray<TagPart> Parts { get; }
    }
}
