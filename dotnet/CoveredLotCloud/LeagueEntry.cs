using System.Linq;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A member's entry in a league group, the value of their key in the group's item,
    /// <c>{"v":1,"name":[12,345],"sign":"snail","tag":"third","points":12}</c>, "sign" and "tag" only for a member who has one:
    /// their badge, the band of their place in the period just before, whose tag stands beside their name (Q199), and their
    /// period's points, all as of their last GetLeague: a copy of what their own records give. Each member writes only their
    /// own key, and the close ranks from the daily records, not from these copies.
    /// </summary>
    public sealed record LeagueEntry(PlayerBadge Badge, Option<LeagueBand> Tag, LeaguePoints Points)
    {
        /// <summary>The version, the name and the points, which every entry holds; a sign and a tag come beside them.</summary>
        private const int LeastFieldCount = 3;

        private const string What = "A league entry";

        public JObject ToJson()
        {
            var entry = new JObject { [StoredJson.VersionField] = StoredJson.Version };
            StoredJson.AddBadge(entry, Badge);
            if (Tag.TryGet(out LeagueBand band))
            {
                entry[LeagueAnswerJson.TagMember] = LeagueAnswerJson.NameOf(band);
            }

            entry[LeagueAnswerJson.PointsMember] = Points.Value;
            return entry;
        }

        /// <summary>Reads a stored entry. Throws <see cref="System.FormatException"/> for any other shape than <see cref="ToJson"/> writes.</summary>
        public static LeagueEntry FromJson(JToken stored)
        {
            string[] optional = { LeagueAnswerJson.SignMember, LeagueAnswerJson.TagMember };
            JObject entry = StoredJson.ObjectOf(stored, LeastFieldCount + optional.Count(field => stored is JObject held && held.ContainsKey(field)), What);
            Option<LeagueBand> tag = entry[LeagueAnswerJson.TagMember] is null
                ? Option.None<LeagueBand>()
                : Option.Some(StoredJson.NamedIn(entry, LeagueAnswerJson.TagMember, LeagueAnswerJson.BandNamed, What));
            return new LeagueEntry(
                StoredJson.BadgeIn(entry, What), tag, new LeaguePoints(StoredJson.CountIn(entry, LeagueAnswerJson.PointsMember, MostPoints, What)));
        }

        /// <summary>The most points an entry holds: a month's (Q189), the larger of the two kinds'.</summary>
        private static int MostPoints => LeagueRules.MostPoints(LeagueKind.Monthly).Value;
    }
}
