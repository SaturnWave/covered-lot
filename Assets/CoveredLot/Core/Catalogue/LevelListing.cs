using PuzzleCore.Records;
using PuzzleCore.Search;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// What a listed level's presentation entry gives the records and the analytics (P12 item 8): the level's reference
    /// (its form's pack, its id and its fingerprint) and its grades. The Example has none.
    /// </summary>
    public sealed class LevelListing
    {
        public LevelListing(LevelRef reference, LevelGrade grade)
        {
            Reference = reference;
            Grade = grade;
        }

        public LevelRef Reference { get; }

        public LevelGrade Grade { get; }
    }
}
