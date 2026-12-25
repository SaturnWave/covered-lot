using PuzzleCore.Packs;
using PuzzleCore.Records;
using PuzzleCore.Search;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// What the records and the analytics say of a listed level (P12 item 8): its reference (its pack, its id and its
    /// fingerprint), its pack's version and its grades. The Example has none.
    /// </summary>
    public sealed class LevelListing
    {
        public LevelListing(LevelRef reference, PackVersion packVersion, LevelGrade grade)
        {
            Reference = reference;
            PackVersion = packVersion;
            Grade = grade;
        }

        public LevelRef Reference { get; }

        /// <summary>The version of the pack that the level is from: an update may put another board under the same id (Q155).</summary>
        public PackVersion PackVersion { get; }

        public LevelGrade Grade { get; }
    }
}
