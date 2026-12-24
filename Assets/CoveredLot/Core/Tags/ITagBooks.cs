using PuzzleCore;

namespace CoveredLot.Core.Tags
{
    /// <summary>Where the phone keeps the book of the kinds of tags the player knows (<see cref="TagBook"/>).</summary>
    public interface ITagBooks
    {
        /// <summary>The book kept; None while there is none, or when it does not read.</summary>
        Option<TagBook> Read();

        void Write(TagBook book);
    }
}
