using CoveredLot.Client.Paper;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// What is copied and shared stays in the game: for the tests and the captures run, which must neither read nor change
    /// what the person at the computer has copied.
    /// </summary>
    public sealed class GameOnlySharing : IPhoneSharing
    {
        public string Copied { get; private set; } = string.Empty;

        /// <summary>The text shared last; empty before any is.</summary>
        public string Shared { get; private set; } = string.Empty;

        /// <summary>The card shared last; None before any is.</summary>
        public Option<SharedDayCard> SharedCard { get; private set; }

        public void Copy(string text) => Copied = text;

        public void Share(string title, string text) => Shared = text;

        public void Share(string title, SharedDayCard card) => SharedCard = Option.Some(card);
    }
}
