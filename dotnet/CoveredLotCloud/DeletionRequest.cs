using System;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud
{
    /// <summary>
    /// A request that a player's online data be deleted once no phone of theirs reaches the module any more (Q115,
    /// docs/online-data.md). It lies in the Private custom item <see cref="Item"/>, under the player's id:
    /// <c>{"v":1,"due":1798128000}</c>, the moment from which the data may go, as its Unix seconds. A token that a phone was
    /// given before the account's deletion still reaches the module for up to an hour, and what it had the module write would
    /// stay for good. tools/cloud-delete-player.sh writes one for a player who asked on the website, and then deletes their
    /// account. DeleteMyData writes one for a player who asked in the app, whose data it has just deleted: another phone that is
    /// signed in to the same account may be at play. Both leave the request with both of the game's modules, each of which
    /// deletes what it keeps itself (<see cref="StoredNames"/>).
    /// </summary>
    public sealed record DeletionRequest(string Player, DateTimeOffset DueAt)
    {
        /// <summary>The Private custom item of the open requests that this module closes.</summary>
        public const string Item = StoredNames.Start + ItemName;

        /// <summary>That of the requests that the other module closes.</summary>
        public const string OtherItem = StoredNames.OtherStart + ItemName;

        /// <summary>How long a request waits: twice the hour that a token of Unity's sign-in lives, as in the script.</summary>
        public static readonly TimeSpan Wait = TimeSpan.FromHours(2);

        private const string ItemName = "deletions";

        private const string DueField = "due";

        private const int FieldCount = 2;

        private const string What = "A request for a deletion";

        /// <summary>The value stored under the player's id.</summary>
        public JObject ToJson() => new() { [StoredJson.VersionField] = StoredJson.Version, [DueField] = DuelJson.MomentJson(DueAt) };

        /// <summary>Reads the request stored under the player's id. Throws <see cref="FormatException"/> for any other shape than <see cref="ToJson"/> writes.</summary>
        public static DeletionRequest FromJson(string player, JToken stored) =>
            new(player, DuelJson.MomentIn(StoredJson.ObjectOf(stored, FieldCount, What), DueField, What));
    }
}
