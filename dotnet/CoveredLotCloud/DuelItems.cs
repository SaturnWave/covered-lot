using System;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' items in Cloud Save (docs/duel-server.md section 1), Private custom items, which only a server reaches. One
    /// for each duel, <c>test-duel-{id}</c>, whose keys are the state (<see cref="DuelState"/>), the board
    /// (<see cref="PoolBoard"/>), the waiting key and the due key, which an index each searches
    /// (<see cref="DuelState.WaitingKey"/>, <see cref="DuelState.DueKey"/>), and the record each seat sent. One for each
    /// friend duel's code, <c>test-duel-code-{code}</c>, whose one key names the duel
    /// (<see cref="FriendCodeDuel"/>). And one for each player, <c>test-duel-player-{player id}</c>, whose keys are their duel
    /// record (<see cref="DuelRecord"/>) and, once their rating has settled, their row of the rating board, which the board's
    /// index searches (<see cref="BoardRow"/>). In the players' module the ids and the searched keys begin with "live-"
    /// (<see cref="StoredNames"/>). The codes' items, the players' and the pool's, <c>test-duel-pool-…</c>, share the start, but
    /// no duel's id is "code-…", "player-…" or "pool-…".
    /// </summary>
    public static class DuelItems
    {
        public const string Prefix = StoredNames.Start + "duel-";

        public const string CodePrefix = Prefix + "code-";

        public const string PlayerPrefix = Prefix + "player-";

        public const string StateKey = "duel";

        /// <summary>The one key of a code's item: the duel the code leads to.</summary>
        public const string CodeDuelKey = "duel";

        public const string BoardKey = "board";

        /// <summary>The key of a duel's item that the index of the waiting results searches (docs/duel-server.md section 1).</summary>
        public const string WaitingKey = StoredNames.IndexedStart + "waiting";

        /// <summary>The key of a duel's item that the index of the cleanup searches (docs/duel-server.md section 4).</summary>
        public const string DueKey = StoredNames.IndexedStart + "due";

        public const string FirstRecordKey = "record-first";

        public const string SecondRecordKey = "record-second";

        /// <summary>The key of the duel record in a player's item.</summary>
        public const string PlayerRecordKey = "record";

        /// <summary>The first key of the rating board's index: the player's shown rating, or <see cref="BoardRow.OffTheBoard"/>.</summary>
        public const string RatingKey = StoredNames.IndexedStart + "rating";

        /// <summary>The second key of the rating board's index: the second the player's last rated duel ended.</summary>
        public const string LastDuelKey = StoredNames.IndexedStart + "last-duel";

        /// <summary>The key of the player's name in their row of the rating board.</summary>
        public const string NameKey = LeagueAnswerJson.NameMember;

        /// <summary>The key of the sign beside the player's name in their row of the rating board, or the word for none.</summary>
        public const string SignKey = LeagueAnswerJson.SignMember;

        /// <summary>The most duels one search finds: Cloud Save's most for a query.</summary>
        public const int MostFound = 100;

        public static string Of(DuelId duel) => Prefix + duel.Hex;

        /// <summary>The item of a friend duel's code.</summary>
        public static string OfCode(FriendCode code) => CodePrefix + code.Text;

        /// <summary>The item of the player's duel record and their row of the rating board.</summary>
        public static string OfPlayer(string player) => PlayerPrefix + player;

        /// <summary>The duel whose item the custom id names; None for any other item.</summary>
        public static Option<DuelId> DuelOf(string customId) =>
            customId.StartsWith(Prefix, StringComparison.Ordinal) ? DuelId.Parse(customId.Substring(Prefix.Length)) : Option.None<DuelId>();

        /// <summary>The player whose item the custom id names; None for any other item.</summary>
        public static Option<string> PlayerOf(string customId) =>
            customId.StartsWith(PlayerPrefix, StringComparison.Ordinal) ? Option.Some(customId.Substring(PlayerPrefix.Length)) : Option.None<string>();

        /// <summary>The key of the record the seat sent.</summary>
        public static string RecordKeyOf(DuelSeat seat) => seat switch
        {
            DuelSeat.First => FirstRecordKey,
            DuelSeat.Second => SecondRecordKey,
            _ => throw new ArgumentOutOfRangeException(nameof(seat), seat, "Not a seat of a duel."),
        };
    }
}
