using PuzzleCore;

namespace CoveredLot.Client.Fail
{
    /// <summary>What a press on the fail card with the rescues does (<see cref="RescueCard"/>).</summary>
    internal interface IFailCardChoices
    {
        /// <summary>RETRY: the level again from its start.</summary>
        void PlayAgain();

        /// <summary>+1 BAY.</summary>
        void TakeTheBay();

        /// <summary>One of REWIND's lengths.</summary>
        void GoBack(MoveCount moves);

        /// <summary>The ad.</summary>
        void WatchTheAd();

        /// <summary>HOME, or LEVELS.</summary>
        void LeaveTheLevel();
    }
}
