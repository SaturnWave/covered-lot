using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud
{
    /// <summary>
    /// What a friend duel's code leads to, as the code's item keeps it (<see cref="DuelItems.OfCode"/>): the duel,
    /// <c>{"v":1,"duel":"…"}</c>. The duel's own state holds the code, so that the item is deleted with the duel.
    /// </summary>
    public sealed record FriendCodeDuel(DuelId Duel)
    {
        private const string DuelField = "duel";

        private const int FieldCount = 2;

        private const string What = "A friend duel's code";

        public JObject ToJson() => new() { [StoredJson.VersionField] = StoredJson.Version, [DuelField] = Duel.Hex };

        /// <summary>Reads the stored value. Throws <see cref="System.FormatException"/> for any other shape than <see cref="ToJson"/> writes.</summary>
        public static FriendCodeDuel FromJson(JToken stored) =>
            new(DuelJson.DuelIn(StoredJson.ObjectOf(stored, FieldCount, What), DuelField, What));
    }
}
