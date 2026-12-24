using System;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud
{
    /// <summary>
    /// A request on the website that a player's online data be deleted (Q115, docs/online-data.md). tools/cloud-delete-player.sh
    /// writes it into the Private custom item <see cref="Item"/>, under the player's id, and deletes their account:
    /// <c>{"v":1,"due":1798128000}</c>, the moment from which the data may go, as its Unix seconds. A token that the phone was
    /// given before still reaches the module for up to an hour, and what it had the module write after the deletion would stay
    /// for good, so the request falls due once no such token is left.
    /// </summary>
    public sealed record DeletionRequest(string Player, DateTimeOffset DueAt)
    {
        /// <summary>The Private custom item of the open requests. "test-" because only test players and bots play before the release (U30).</summary>
        public const string Item = "test-deletions";

        private const string DueField = "due";

        private const int FieldCount = 2;

        private const string What = "A request for a deletion";

        /// <summary>Reads the request stored under the player's id. Throws <see cref="FormatException"/> for any other shape than the script writes.</summary>
        public static DeletionRequest FromJson(string player, JToken stored) =>
            new(player, DuelJson.MomentIn(StoredJson.ObjectOf(stored, FieldCount, What), DueField, What));
    }
}
