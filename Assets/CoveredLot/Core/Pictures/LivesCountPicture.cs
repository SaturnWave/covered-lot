using CoveredLot.Core.Lives;

namespace CoveredLot.Core.Pictures
{
    /// <summary>The player's lives on home's bar, beside their gold: a heart and how many they hold.</summary>
    public sealed class LivesCountPicture
    {
        private LivesCountPicture(int held)
        {
            Held = Copy.LivesNumber(held);
            HoldsNone = held == 0;
        }

        public string Held { get; }

        /// <summary>Whether the player holds none, which leaves the heart an outline.</summary>
        public bool HoldsNone { get; }

        public static LivesCountPicture Of(LivesInShort lives) => new(lives.Held);
    }
}
