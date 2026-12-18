using System;
using System.Security.Cryptography;

namespace CoveredLotCloud
{
    /// <summary>
    /// The module's spread of the writes of a count kept in parts (Q185), the day's figures' or a league period's join
    /// count's: every part as likely as another, first and after a conflict, and a wait drawn at random below a bound that
    /// doubles with each conflict, from 25 ms up to 200 ms, so that calls that met at one part seldom meet again at the
    /// next (the "full jitter" of capped exponential backoff). A call's waits come to less than 1.375 s over its tries,
    /// against Cloud Code's 15 s to a call. The numbers come from the system's cryptographic generator, which any thread
    /// may draw from at once; System.Random stays out, as design section 10.4 keeps it out of the game's assemblies.
    /// </summary>
    public sealed class RandomPartSpread : IPartSpread
    {
        /// <summary>The bound of the wait after the first conflict, in milliseconds.</summary>
        public const int FirstBoundMilliseconds = 25;

        /// <summary>The bound no wait reaches, in milliseconds: the first bound doubled three times.</summary>
        public const int LongestBoundMilliseconds = FirstBoundMilliseconds << MostDoublings;

        private const int MostDoublings = 3;

        private readonly Func<int, int> _below;

        /// <param name="below">Draws a number at random from 0 up to the given bound, which it never reaches.</param>
        public RandomPartSpread(Func<int, int> below) => _below = below;

        /// <summary>The spread on the system's cryptographic generator.</summary>
        public static RandomPartSpread Shared { get; } = new(RandomNumberGenerator.GetInt32);

        public PartNumber FirstPart() => PartNumber.Of(_below(PartNumber.Count));

        public PartNumber PartAfter(PartNumber busy) => busy.Plus(1 + _below(PartNumber.Count - 1));

        public TimeSpan PauseAfter(int conflicts) => TimeSpan.FromMilliseconds(_below(BoundAfter(conflicts)));

        /// <summary>
        /// The bound of the wait after the given number of conflicts, in milliseconds: the first bound, doubled for each
        /// conflict after the first, up to the longest. Throws when no conflict came first.
        /// </summary>
        public static int BoundAfter(int conflicts) =>
            conflicts >= 1
                ? FirstBoundMilliseconds << Math.Min(conflicts - 1, MostDoublings)
                : throw new ArgumentOutOfRangeException(nameof(conflicts), conflicts, "A wait follows a conflict.");
    }
}
