using PuzzleCore;

namespace CoveredLot.Core.Saves
{
    /// <summary>Where the install keeps its save of the campaign: a file on the phone in the game, memory in the tests.</summary>
    public interface ICampaignFile
    {
        /// <summary>The text kept; None before there is one.</summary>
        Option<string> Read();

        /// <summary>Keeps the text in place of the one before.</summary>
        void Write(string text);

        /// <summary>
        /// Moves the text kept out of the game's way, where no later one replaces it: the game cannot play on from it, but it
        /// is all that is left of the player's progress. From then on there is none.
        /// </summary>
        /// <param name="why">What stands in its way, for the log; it holds nothing of the player's.</param>
        void PutAside(string why);
    }
}
