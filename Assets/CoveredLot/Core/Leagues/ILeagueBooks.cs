using PuzzleCore;

namespace CoveredLot.Core.Leagues
{
    /// <summary>Where the phone keeps the player's league, beside the save.</summary>
    public interface ILeagueBooks
    {
        /// <summary>The book kept, or None when there is none or it does not read.</summary>
        Option<LeagueBook> Read();

        /// <summary>Keeps the book in place of the one before.</summary>
        void Write(LeagueBook book);
    }
}
