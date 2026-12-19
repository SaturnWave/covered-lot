using System;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' items in Cloud Save (docs/duel-server.md section 1): one Private custom item for each duel,
    /// <c>test-duel-{id}</c>, which only a server reaches. Its keys: the state (<see cref="DuelState"/>), the board
    /// (<see cref="PoolBoard"/>), the waiting key, which the index searches (<see cref="DuelState.WaitingKey"/>), and the
    /// record each seat sent. "test-" because only test players and bots play before the release (U30). The pool's items,
    /// <c>test-duel-pool-…</c>, share the start, but no duel's id is "pool-…".
    /// </summary>
    public static class DuelItems
    {
        public const string Prefix = "test-duel-";

        public const string StateKey = "duel";

        public const string BoardKey = "board";

        /// <summary>The key the index searches; its only indexed key (docs/duel-server.md section 1).</summary>
        public const string WaitingKey = "waiting";

        public const string FirstRecordKey = "record-first";

        public const string SecondRecordKey = "record-second";

        /// <summary>The most waiting duels one search reads: Cloud Save's most for a query.</summary>
        public const int MostWaitingRead = 100;

        public static string Of(DuelId duel) => Prefix + duel.Hex;

        /// <summary>The duel whose item the custom id names; None for any other item.</summary>
        public static Option<DuelId> DuelOf(string customId) =>
            customId.StartsWith(Prefix, StringComparison.Ordinal) ? DuelId.Parse(customId.Substring(Prefix.Length)) : Option.None<DuelId>();

        /// <summary>The key of the record the seat sent.</summary>
        public static string RecordKeyOf(DuelSeat seat) => seat switch
        {
            DuelSeat.First => FirstRecordKey,
            DuelSeat.Second => SecondRecordKey,
            _ => throw new ArgumentOutOfRangeException(nameof(seat), seat, "Not a seat of a duel."),
        };
    }
}
