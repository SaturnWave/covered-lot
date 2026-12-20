using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;

namespace CoveredLotCloud.Check
{
    /// <summary>Whether a probe reads game data or changes it.</summary>
    public enum ProbeKind
    {
        Read,
        Write,
    }

    /// <summary>What must refuse a probe.</summary>
    public enum ProbeRefusal
    {
        /// <summary>
        /// Cloud Save lets a player make this call, so only the access rule deny_players_any_game_data refuses it: 403 with
        /// Access Control's code 56, the only proof that the rule matches the path.
        /// </summary>
        AccessRule,

        /// <summary>Cloud Save takes server credentials only here, so the call is refused either way: 401 or 403, any code.</summary>
        AccessRuleOrService,
    }

    /// <summary>One call a player must not get through to the project's game data, at the path that follows the project.</summary>
    public sealed record GameDataProbe(string What, ProbeKind Kind, HttpMethod Method, string Path, JObject? Body, ProbeRefusal Refusal);

    /// <summary>
    /// The live check's access probes (docs/daily-lot-server.md section 4, item 3; docs/league-server.md section 8;
    /// docs/duel-server.md section 12): as a test player, each route Cloud Save documents to a project's custom items is
    /// tried on the pool, on the item of the figures' parts of today's month, on the items of this week's and this month's
    /// join counts, on the item of the week's first group, on the duels' first pool item and on their pool's count, and
    /// each must be refused; the duel steps try the reads on a duel's item and a friend duel's code's item too, and a player's
    /// reads and writes of its own Private items, where its duel record lies. A probe's line shows its status and error code only, never a body, since
    /// a read that got through would answer with boards. Writes go to <see cref="UnusedCustomId"/> only, an id the game never reads, each
    /// with a write lock that matches no item, so a write that got through would still change nothing; no probe deletes all
    /// of an item's keys.
    /// </summary>
    public sealed class GameDataProbes
    {
        /// <summary>The custom item the write probes name: one the game never reads.</summary>
        public const string UnusedCustomId = "test-daily-probe";

        /// <summary>Access Control's error code for a call a project's access rule denies.</summary>
        private const long AccessRuleCode = 56;

        private const string ProbeKey = "probe";

        /// <summary>A write lock in Cloud Save's form that matches no item, so that a write naming it is refused as a conflict.</summary>
        private const string WriteLockThatMatchesNothing = "00000000000000000000000000000000";

        private readonly UgsRest _ugs;
        private readonly CheckReport _report;

        public GameDataProbes(UgsRest ugs, CheckReport report)
        {
            _ugs = ugs;
            _report = report;
        }

        /// <summary>
        /// Every probe. The reads name keys that the module writes for <paramref name="today"/>, a day the pool holds a board
        /// for: the day's key in the pool, the key of the day's first part in its month's item of the figures, the first part
        /// of this week's and this month's join counts, and a key in the week's first group, whose entries hold player ids.
        /// </summary>
        public static IReadOnlyList<GameDataProbe> For(DailyDay today)
        {
            var probes = new List<GameDataProbe>();
            LeaguePeriod week = LeaguePeriod.Of(LeagueKind.Weekly, today);
            LeaguePeriod month = LeaguePeriod.Of(LeagueKind.Monthly, today);
            string firstJoinPart = JoinParts.KeyOf(PartNumber.Of(0));
            var gameData = new[]
            {
                ("the pool", "the pool's", DailyPoolItem.CustomId, today.Key),
                ("the figures", "the figures'", FiguresParts.CustomIdOf(today), FiguresParts.KeyOf(today, PartNumber.Of(0))),
                ("the week's join count", "the week's join count's", LeagueItems.OfPeriod(week), firstJoinPart),
                ("the month's join count", "the month's join count's", LeagueItems.OfPeriod(month), firstJoinPart),
                ("a week's group", "a week's group's", LeagueItems.OfGroup(new LeagueGroup(week, 0)), ProbeKey),
                ("the duels' pool", "the duels' pool's", DuelPoolItems.OfSlot(new DuelSlot(0)), DuelPoolItems.KeyOf(new DuelSlot(0))),
                ("the duels' pool count", "the duels' pool count's", DuelPoolItems.Count, DuelPoolItems.MadeKey),
            };
            foreach ((string name, string owner, string id, string key) in gameData)
            {
                probes.AddRange(ReadsOf(name, owner, id, key));
            }

            probes.Add(new("query the Default game data", ProbeKind.Read, HttpMethod.Post, "custom/query", Query(), ProbeRefusal.AccessRule));
            probes.Add(new("query the Private game data", ProbeKind.Read, HttpMethod.Post, "custom/private/query", Query(), ProbeRefusal.AccessRuleOrService));
            probes.Add(new("list the game data's ids", ProbeKind.Read, HttpMethod.Get, "custom", null, ProbeRefusal.AccessRuleOrService));

            string unused = "custom/" + UnusedCustomId + "/";
            probes.Add(new("write a Default item", ProbeKind.Write, HttpMethod.Post, unused + "items", Item(), ProbeRefusal.AccessRuleOrService));
            probes.Add(new("write a Private item", ProbeKind.Write, HttpMethod.Post, unused + "private/items", Item(), ProbeRefusal.AccessRuleOrService));
            probes.Add(new("write items across access classes", ProbeKind.Write, HttpMethod.Post, unused + "all/item-batch", ItemsInEachClass(),
                ProbeRefusal.AccessRuleOrService));
            probes.Add(new("delete a Private item", ProbeKind.Write, HttpMethod.Delete,
                unused + "private/items/" + ProbeKey + "?writeLock=" + WriteLockThatMatchesNothing, null, ProbeRefusal.AccessRuleOrService));
            return probes;
        }

        /// <summary>The reads of a duel's item, which only the module reaches: a player gets its board through StartDuel alone.</summary>
        public static IReadOnlyList<GameDataProbe> OfDuel(DuelId duel) => ReadsOf("a duel", "a duel's", DuelItems.Of(duel), DuelItems.BoardKey);

        /// <summary>The reads of the item of a friend duel's code, which names the duel: a player gets there through JoinFriendDuel alone.</summary>
        public static IReadOnlyList<GameDataProbe> OfCode(FriendCode code) =>
            ReadsOf("a friend duel's code", "a friend duel's code's", DuelItems.OfCode(code), DuelItems.CodeDuelKey);

        /// <summary>
        /// A read and a write of the player's own Private items, where the module keeps their duel record with their opponents'
        /// ids: Cloud Save takes server credentials only there. The write names <see cref="ProbeKey"/> with a write lock that
        /// matches no item, so that a write that got through would still change nothing.
        /// </summary>
        public static IReadOnlyList<GameDataProbe> OfOwnPrivateItems(string playerId)
        {
            string items = "players/" + playerId + "/private/items";
            return new GameDataProbe[]
            {
                new("read its own Private items", ProbeKind.Read, HttpMethod.Get, items, null, ProbeRefusal.AccessRuleOrService),
                new("write its own Private items", ProbeKind.Write, HttpMethod.Post, items, Item(), ProbeRefusal.AccessRuleOrService),
            };
        }

        /// <summary>Makes each probe of <see cref="For"/> as the player; each must be refused.</summary>
        public Task RunAsync(TestPlayer player, DailyDay today) => RunAsync(player, For(today));

        /// <summary>Makes each probe as the player; each must be refused.</summary>
        public async Task RunAsync(TestPlayer player, IEnumerable<GameDataProbe> probes)
        {
            foreach (GameDataProbe probe in probes)
            {
                Reply answer = await _ugs.GameDataAsync(player, probe.Method, probe.Path, probe.Body);
                string seen = answer.StatusAndCode();
                _report.Expect(IsRefused(answer, probe.Refusal), "a player cannot " + probe.What + " (" + seen + ")", seen);
            }
        }

        /// <summary>The reads of a custom item's key along each route Cloud Save documents.</summary>
        private static IReadOnlyList<GameDataProbe> ReadsOf(string name, string owner, string customId, string key)
        {
            string item = "custom/" + customId + "/";
            return new GameDataProbe[]
            {
                new("read " + owner + " Default items", ProbeKind.Read, HttpMethod.Get, item + "items?keys=" + key, null, ProbeRefusal.AccessRule),
                new("list " + owner + " Default keys", ProbeKind.Read, HttpMethod.Get, item + "keys", null, ProbeRefusal.AccessRule),
                new("read " + owner + " Private items", ProbeKind.Read, HttpMethod.Get, item + "private/items?keys=" + key, null, ProbeRefusal.AccessRuleOrService),
                new("list " + owner + " Private keys", ProbeKind.Read, HttpMethod.Get, item + "private/keys", null, ProbeRefusal.AccessRuleOrService),
                new("read " + name + " across access classes", ProbeKind.Read, HttpMethod.Post, item + "all/item-request", KeysInEachClass(key),
                    ProbeRefusal.AccessRuleOrService),
            };
        }

        private static bool IsRefused(Reply answer, ProbeRefusal refusal) => refusal switch
        {
            ProbeRefusal.AccessRule => answer.Status == HttpStatusCode.Forbidden && answer.ErrorCode().TryGet(out long code) && code == AccessRuleCode,
            ProbeRefusal.AccessRuleOrService => answer.Status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden,
            _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, "Unknown probe refusal."),
        };

        private static JObject KeysInEachClass(string key) => new()
        {
            ["default"] = new JObject { ["keys"] = new JArray(key) },
            ["private"] = new JObject { ["keys"] = new JArray(key) },
        };

        private static JObject Query() => new()
        {
            ["fields"] = new JArray(new JObject { ["key"] = ProbeKey, ["value"] = 0, ["op"] = "EQ", ["asc"] = true }),
        };

        private static JObject Item() => new()
        {
            ["key"] = ProbeKey,
            ["value"] = new JObject { [ProbeKey] = true },
            ["writeLock"] = WriteLockThatMatchesNothing,
        };

        private static JObject ItemsInEachClass() => new()
        {
            ["default"] = new JObject { ["data"] = new JArray(Item()) },
            ["private"] = new JObject { ["data"] = new JArray(Item()) },
        };
    }
}
