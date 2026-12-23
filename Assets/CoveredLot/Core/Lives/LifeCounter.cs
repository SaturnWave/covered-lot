using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Lives
{
    /// <summary>
    /// The player's lives at a moment (Q102, Q223): how many they hold, and when the next comes back while they hold fewer
    /// than the most. One comes back every half hour, counted from the moment they first held fewer; at the most, none is on
    /// its way. Immutable: each change gives the counter after it. The economy simulator, which the approved numbers come
    /// from, counts lives the same way.
    /// </summary>
    public sealed class LifeCounter
    {
        /// <summary>The most lives a player holds.</summary>
        public const int Most = 6;

        /// <summary>The seconds one life takes to come back.</summary>
        public const int RefillSeconds = 30 * 60;

        private LifeCounter(int held, Option<UtcInstant> nextAt)
        {
            Held = held;
            NextAt = nextAt;
        }

        /// <summary>The most lives, with none on its way.</summary>
        public static LifeCounter Full { get; } = new(Most, Option.None<UtcInstant>());

        public int Held { get; }

        /// <summary>When the next life comes back; None at the most.</summary>
        public Option<UtcInstant> NextAt { get; }

        /// <summary>The counter of a player who holds so many lives, fewer than the most, with the next on its way.</summary>
        internal static LifeCounter Refilling(int held, UtcInstant nextAt) => new(held, Option.Some(nextAt));

        /// <summary>
        /// The counter at this moment: every life whose time has come is back. A phone's clock that was put back makes nobody
        /// wait longer than one life takes: the next then comes half an hour from now.
        /// </summary>
        internal LifeCounter At(UtcInstant now)
        {
            if (!NextAt.TryGet(out UtcInstant next))
            {
                return this;
            }

            long wait = next.UnixSeconds - now.UnixSeconds;
            if (wait > RefillSeconds)
            {
                return Refilling(Held, OneRefillAfter(now));
            }

            if (wait > 0)
            {
                return this;
            }

            long back = 1 + (-wait / RefillSeconds);
            return Held + back >= Most ? Full : Refilling(Held + (int)back, new UtcInstant(next.UnixSeconds + (back * RefillSeconds)));
        }

        /// <summary>The counter after a life went at this moment; a player who holds none loses none.</summary>
        internal LifeCounter OneLost(UtcInstant now)
        {
            LifeCounter current = At(now);
            if (current.Held == 0)
            {
                return current;
            }

            return Refilling(current.Held - 1, current.NextAt.TryGet(out UtcInstant next) ? next : OneRefillAfter(now));
        }

        /// <summary>The counter after a life was given at this moment, never past the most. The life on its way keeps its time.</summary>
        internal LifeCounter OneGiven(UtcInstant now)
        {
            LifeCounter current = At(now);
            return current.Held + 1 < Most && current.NextAt.TryGet(out UtcInstant next) ? Refilling(current.Held + 1, next) : Full;
        }

        private static UtcInstant OneRefillAfter(UtcInstant now) => new(now.UnixSeconds + RefillSeconds);
    }
}
