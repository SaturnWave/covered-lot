using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud
{
    /// <summary>
    /// A member's entry in a league group, the value of their key in the group's item, <c>{"v":1,"name":[12,345],"points":12}</c>:
    /// their name, and their period's points as of their last GetLeague, a copy of what their daily record gives. Each member
    /// writes only their own key, and the close ranks from the daily records, not from these copies.
    /// </summary>
    public sealed record LeagueEntry(LeagueName Name, LeaguePoints Points)
    {
        private const int FieldCount = 3;

        private const string What = "A league entry";

        public JObject ToJson() => new()
        {
            [StoredJson.VersionField] = StoredJson.Version,
            [LeagueAnswerJson.NameMember] = StoredJson.ArrayOf(Name),
            [LeagueAnswerJson.PointsMember] = Points.Value,
        };

        /// <summary>Reads a stored entry. Throws <see cref="System.FormatException"/> for any other shape than <see cref="ToJson"/> writes.</summary>
        public static LeagueEntry FromJson(JToken stored)
        {
            JObject entry = StoredJson.ObjectOf(stored, FieldCount, What);
            return new LeagueEntry(StoredJson.NameIn(entry, What), new LeaguePoints(StoredJson.CountIn(entry, LeagueAnswerJson.PointsMember, MostPoints, What)));
        }

        /// <summary>The most points an entry holds: a month's (Q189), the larger of the two kinds'.</summary>
        private static int MostPoints => LeagueRules.MostPoints(LeagueKind.Monthly).Value;
    }
}
