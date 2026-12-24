using CoveredLot.Client;
using CoveredLot.Core.Lives;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The book of the player's lives in a leg's folder, which the bot writes while no game is loaded over it, through the
    /// game's own desk and file: a player who lost lives a while ago, and a wait that is nearly over. The desk takes the
    /// time from a clock, so the bot hands it one that stands where it needs it.
    /// </summary>
    internal static class BotLives
    {
        /// <summary>How long ago the lives went, in seconds: the next is then twenty minutes away, longer than a leg plays.</summary>
        private const int LostAgo = 10 * 60;

        /// <summary>The player has lost so many lives of the most, ten minutes ago.</summary>
        public static void Lose(string folder, int lives)
        {
            LivesDesk desk = DeskAt(folder, -LostAgo);
            for (int lost = 0; lost < lives; lost++)
            {
                desk.TakeOne();
            }
        }

        /// <summary>
        /// Brings the next life as near as these seconds, as if the time before that had passed while the app was closed. The
        /// desk's own rule for a clock that was put back does it: nobody waits longer than one life takes, so under a clock
        /// that stands one such wait before the moment wanted, the next life comes at that moment. The rest of the book stays.
        /// </summary>
        public static void BringTheNextWithin(string folder, int seconds) => DeskAt(folder, seconds - LifeCounter.RefillSeconds).InShort();

        /// <summary>The lives the book holds; None while the folder has no book the game can read.</summary>
        public static Option<int> HeldIn(string folder) =>
            new FileLivesBooks(folder).Read().TryGet(out LivesBook? book) ? Option.Some(book.Lives.Held) : Option.None<int>();

        /// <summary>The desk over the folder's book, by a clock that stands these seconds after the phone's, or before it.</summary>
        private static LivesDesk DeskAt(string folder, int after)
        {
            var now = new UtcInstant(PhoneClock.Now().UnixSeconds + after);

            return new LivesDesk(new FileLivesBooks(folder), () => now);
        }
    }
}
