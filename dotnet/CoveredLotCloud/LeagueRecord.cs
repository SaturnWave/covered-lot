using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A player's league record, the Protected Cloud Save item <see cref="Key"/> beside their daily record, which the player
    /// can read and only a server can write (docs/league-server.md): their badge, its name drawn at their first join and its
    /// sign chosen by them; the groups they joined, one for each period, which stay listed when they leave the league, so that
    /// coming back puts them in the same groups, and which the close takes off when it writes the period's result; and their
    /// closed periods' results, each with whether GetLeague has answered it.
    /// <c>{"v":1,"name":[12,345],"sign":"snail","groups":[{"kind":"weekly","period":"2026-12-14","group":3}],"results":[{"kind":"weekly","period":"2026-12-07","place":3,"size":30,"points":12,"band":"third","seen":true}]}</c>,
    /// "sign" only while the player stands one beside their name.
    /// A record is first written at its player's first join, first duel or first choice of a sign (<see cref="Named"/>), so
    /// every stored record has a name. Only the module writes it, so a stored value of another shape does not read.
    /// </summary>
    public sealed class LeagueRecord
    {
        /// <summary>The Protected Cloud Save key. "test-" because only test players and bots play before the release (U30).</summary>
        public const string Key = "test-league";

        private const string GroupsField = "groups";
        private const string ResultsField = "results";
        private const string GroupField = "group";
        private const string SeenField = "seen";

        /// <summary>The version, the name, the groups and the results, which every record holds; a sign comes beside them.</summary>
        private const int LeastRecordFieldCount = 4;

        private const int GroupFieldCount = 3;
        private const int ResultFieldCount = 7;
        private const string What = "The player's league record";

        private LeagueRecord(Option<PlayerBadge> badge, IReadOnlyList<LeagueGroup> groups, IReadOnlyList<KeptResult> results)
        {
            if (!badge.HasValue && (groups.Count > 0 || results.Count > 0))
            {
                throw new ArgumentException("A player in a group, or with a result, was named at their first join.", nameof(badge));
            }

            Badge = badge;
            Groups = groups;
            Results = results;
        }

        /// <summary>The record of a player who never joined a group.</summary>
        public static LeagueRecord None { get; } = new(Option.None<PlayerBadge>(), Array.Empty<LeagueGroup>(), Array.Empty<KeptResult>());

        /// <summary>The player's badge: their name, and the sign they chose; None before a call names them (<see cref="Named"/>).</summary>
        public Option<PlayerBadge> Badge { get; }

        /// <summary>The groups the player joined and the close has not taken off yet, in the order they joined them.</summary>
        public IReadOnlyList<LeagueGroup> Groups { get; }

        /// <summary>The player's closed periods' results, in the order the closes wrote them.</summary>
        public IReadOnlyList<KeptResult> Results { get; }

        /// <summary>The results GetLeague has not answered yet, in their order.</summary>
        public IReadOnlyList<LeagueResult> Unseen => Results.Where(kept => !kept.Seen).Select(kept => kept.Result).ToList();

        /// <summary>Whether the player has been in the league for longer than the periods that are open: a period they were in has closed.</summary>
        public bool HasSeenAPeriodClose => Results.Count > 0;

        /// <summary>The group the player joined in the period; None before they join it.</summary>
        public Option<LeagueGroup> GroupIn(LeaguePeriod period)
        {
            LeagueGroup? group = Groups.FirstOrDefault(listed => listed.Period == period);
            return group is null ? Option.None<LeagueGroup>() : Option.Some(group);
        }

        /// <summary>
        /// This record with the player in the group, named with the name given when they had none. Throws when they are in a
        /// group of the period already: a period has one group for each player.
        /// </summary>
        public LeagueRecord Joining(LeagueGroup group, LeagueName drawn)
        {
            if (GroupIn(group.Period).HasValue)
            {
                throw new InvalidOperationException("The player is in a group of the period already.");
            }

            return new LeagueRecord(Named(drawn).Badge, Groups.Append(group).ToList(), Results);
        }

        /// <summary>
        /// This record with the name given, and no sign, when it has none, as a duel call names a player who has not joined the
        /// league yet (docs/duel-server.md section 8); this same record when it has a name.
        /// </summary>
        public LeagueRecord Named(LeagueName drawn) =>
            Badge.HasValue ? this : new LeagueRecord(Option.Some(PlayerBadge.Plain(drawn)), Groups, Results);

        /// <summary>
        /// This record with the sign, or none, beside the player's name; this same record when it stands there already. Throws
        /// for a player never named.
        /// </summary>
        public LeagueRecord WithSign(Option<PlayerSign> sign)
        {
            if (!Badge.TryGet(out PlayerBadge badge))
            {
                throw new InvalidOperationException("A sign stands beside a name, and the player has none yet.");
            }

            return badge.Sign == sign ? this : new LeagueRecord(Option.Some(new PlayerBadge(badge.Name, sign)), Groups, Results);
        }

        /// <summary>This record with every result answered.</summary>
        public LeagueRecord WithEveryResultSeen() =>
            new(Badge, Groups, Results.Select(kept => kept with { Seen = true }).ToList());

        /// <summary>The player's result of the period; None before a close writes it.</summary>
        public Option<LeagueResult> ResultIn(LeaguePeriod period)
        {
            KeptResult? kept = Results.FirstOrDefault(listed => listed.Result.Kind == period.Kind && listed.Result.Period == period.Key);
            return kept is null ? Option.None<LeagueResult>() : Option.Some(kept.Result);
        }

        /// <summary>
        /// This record with the group's result, not shown yet, in place of the group: the close of a period that the player
        /// stood in to its end (<see cref="LeagueClose"/>). Throws when the record does not list the group, or when the result
        /// is of another period.
        /// </summary>
        public LeagueRecord Closing(LeagueGroup group, LeagueResult result)
        {
            if (!Groups.Contains(group))
            {
                throw new InvalidOperationException("Only a group the record lists closes into it.");
            }

            if (result.Kind != group.Period.Kind || result.Period != group.Period.Key)
            {
                throw new ArgumentException("The result is of another period than the group's.", nameof(result));
            }

            return new LeagueRecord(Badge, Groups.Where(listed => listed != group).ToList(), Results.Append(new KeptResult(result, false)).ToList());
        }

        /// <summary>
        /// This record without those of the groups given that it lists: groups that closed without the player in them,
        /// because they had left the league or their entry was never written. The record itself when it lists none of them.
        /// </summary>
        public LeagueRecord Without(IReadOnlyCollection<LeagueGroup> closed) =>
            Groups.Any(listed => closed.Contains(listed))
                ? new LeagueRecord(Badge, Groups.Where(listed => !closed.Contains(listed)).ToList(), Results)
                : this;

        /// <summary>
        /// The player's entry in their group of the period, with the points given: their badge, and the band of their result of
        /// the period just before, once a close has written it. Throws for a player never named, who is in no group.
        /// </summary>
        public LeagueEntry EntryIn(LeaguePeriod period, LeaguePoints points)
        {
            if (!Badge.TryGet(out PlayerBadge badge))
            {
                throw new InvalidOperationException("Only a player in a group has an entry, and their first join named them.");
            }

            Option<LeagueBand> tag = ResultIn(period.Previous()).TryGet(out LeagueResult? before) ? Option.Some(before.Band) : Option.None<LeagueBand>();
            return new LeagueEntry(badge, tag, points);
        }

        /// <summary>The record as stored. Throws for the record of a player never named, which is never written.</summary>
        public JObject ToJson()
        {
            if (!Badge.TryGet(out PlayerBadge badge))
            {
                throw new InvalidOperationException("A league record is first written by a call that names its player.");
            }

            var record = new JObject { [StoredJson.VersionField] = StoredJson.Version };
            StoredJson.AddBadge(record, badge);
            record[GroupsField] = new JArray(Groups.Select(GroupJson));
            record[ResultsField] = new JArray(Results.Select(ResultJson));
            return record;
        }

        /// <summary>
        /// Reads a stored record. Throws <see cref="FormatException"/> for any other shape than <see cref="ToJson"/> writes,
        /// or one that lists two groups of a period.
        /// </summary>
        public static LeagueRecord FromJson(JToken stored)
        {
            bool hasSign = stored is JObject held && held.ContainsKey(LeagueAnswerJson.SignMember);
            JObject record = StoredJson.ObjectOf(stored, LeastRecordFieldCount + (hasSign ? 1 : 0), What);
            if (!(record[GroupsField] is JArray groups) || !(record[ResultsField] is JArray results))
            {
                throw new FormatException(What + " has no groups and results arrays.");
            }

            List<LeagueGroup> read = groups.Select(GroupOf).ToList();
            if (read.Select(group => group.Period).Distinct().Count() != read.Count)
            {
                throw new FormatException(What + " lists two groups of one period.");
            }

            return new LeagueRecord(Option.Some(StoredJson.BadgeIn(record, What)), read, results.Select(ResultOf).ToList());
        }

        private static JObject GroupJson(LeagueGroup group) => new()
        {
            [LeagueAnswerJson.KindMember] = LeagueAnswerJson.NameOf(group.Period.Kind),
            [LeagueAnswerJson.PeriodMember] = group.Period.Key,
            [GroupField] = group.Number,
        };

        private static LeagueGroup GroupOf(JToken stored)
        {
            JObject group = ObjectOf(stored, GroupFieldCount, "A group of the player's league record");
            LeaguePeriod period = PeriodIn(group);
            return new LeagueGroup(period, StoredJson.CountIn(group, GroupField, int.MaxValue, What));
        }

        private static JObject ResultJson(KeptResult kept) => new()
        {
            [LeagueAnswerJson.KindMember] = LeagueAnswerJson.NameOf(kept.Result.Kind),
            [LeagueAnswerJson.PeriodMember] = kept.Result.Period,
            [LeagueAnswerJson.PlaceMember] = kept.Result.Place.Value,
            [LeagueAnswerJson.SizeMember] = kept.Result.Size,
            [LeagueAnswerJson.PointsMember] = kept.Result.Points.Value,
            [LeagueAnswerJson.BandMember] = LeagueAnswerJson.NameOf(kept.Result.Band),
            [SeenField] = kept.Seen,
        };

        private static KeptResult ResultOf(JToken stored)
        {
            const string what = "A result of the player's league record";
            JObject result = ObjectOf(stored, ResultFieldCount, what);
            LeaguePeriod period = PeriodIn(result);
            int place = StoredJson.CountIn(result, LeagueAnswerJson.PlaceMember, int.MaxValue, what);
            int size = StoredJson.CountIn(result, LeagueAnswerJson.SizeMember, int.MaxValue, what);
            int points = StoredJson.CountIn(result, LeagueAnswerJson.PointsMember, LeagueRules.MostPoints(period.Kind).Value, what);
            LeagueBand band = StoredJson.NamedIn(result, LeagueAnswerJson.BandMember, LeagueAnswerJson.BandNamed, what);
            if (place < 1 || size < place)
            {
                throw new FormatException(what + " has a place below 1 or above its group's size.");
            }

            var read = new LeagueResult(period.Kind, period.Key, new LeaguePlace(place), size, new LeaguePoints(points), band);
            return new KeptResult(read, StoredJson.FlagIn(result, SeenField, what));
        }

        /// <summary>
        /// The value as an object of exactly the fields counted, with no version field: a group's and a result's are parts of
        /// the record, whose own version covers them.
        /// </summary>
        private static JObject ObjectOf(JToken value, int fieldCount, string what) =>
            value is JObject fields && fields.Count == fieldCount ? fields : throw new FormatException(what + " is not an object of its fields.");

        /// <summary>The period that the object's kind and key name.</summary>
        private static LeaguePeriod PeriodIn(JObject owner)
        {
            LeagueKind kind = StoredJson.NamedIn(owner, LeagueAnswerJson.KindMember, LeagueAnswerJson.KindNamed, What);
            return LeaguePeriod.Parse(kind, StoredJson.TextIn(owner, LeagueAnswerJson.PeriodMember, What)).TryGet(out LeaguePeriod? period)
                ? period
                : throw new FormatException(What + " has a period that is not a key of its kind.");
        }
    }

    /// <summary>A closed period's result as a league record keeps it: the result, and whether GetLeague has answered it.</summary>
    public sealed record KeptResult(LeagueResult Result, bool Seen);
}
