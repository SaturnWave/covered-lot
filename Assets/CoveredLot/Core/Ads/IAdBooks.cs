using PuzzleCore;

namespace CoveredLot.Core.Ads
{
    /// <summary>Where the phone keeps what the ads between levels are decided from, beside the save.</summary>
    public interface IAdBooks
    {
        /// <summary>The book kept, or None when there is none or it does not read.</summary>
        Option<AdBook> Read();

        /// <summary>Keeps the book in place of the one before.</summary>
        void Write(AdBook book);
    }
}
