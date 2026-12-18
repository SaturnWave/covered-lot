using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>A test player kept for its week's close: its id, its session token, and the week's result it must be shown.</summary>
    public sealed record KeptPlayer(string Id, string Session, LeagueResult Expected);

    /// <summary>
    /// The test players a bots' run kept for their week's close (docs/league-server.md section 8), as the close file holds
    /// them: the week, and for each player its id, its session token, with which the close's run signs it in again once
    /// the week is final, and the result its week's standings gave it at the end of the run. The close file,
    /// artifacts/local/cloud/league-close.json, which git ignores, is the only file a run writes a token to, and only test
    /// players' session tokens; tools/cloud-check.sh deletes it once every kept player is gone. Its shape is
    /// <c>{"v":1,"week":"2026-12-14","players":[{"id":…,"session":…,"place":3,"size":31,"points":3,"band":"third"}]}</c>,
    /// and only the check writes it, so the reader refuses any other shape with <see cref="FormatException"/>.
    /// </summary>
    public sealed class KeptPlayers
    {
        private const string What = "The close file";
        private const string VersionField = "v";
        private const int Version = 1;
        private const string WeekField = "week";
        private const string PlayersField = "players";
        private const string IdField = "id";
        private const string SessionField = "session";
        private const string PlaceField = "place";
        private const string SizeField = "size";
        private const string PointsField = "points";
        private const string BandField = "band";
        private const int FileFieldCount = 3;
        private const int PlayerFieldCount = 6;

        public KeptPlayers(LeaguePeriod week, IReadOnlyList<KeptPlayer> players)
        {
            if (week.Kind != LeagueKind.Weekly)
            {
                throw new ArgumentException("Test players are kept for a week's close.", nameof(week));
            }

            if (players.Any(player => player.Expected.Kind != LeagueKind.Weekly || player.Expected.Period != week.Key))
            {
                throw new ArgumentException("A kept player's result is of the week it is kept for.", nameof(players));
            }

            Week = week;
            Players = players;
        }

        /// <summary>The week whose close the players are kept for.</summary>
        public LeaguePeriod Week { get; }

        public IReadOnlyList<KeptPlayer> Players { get; }

        /// <summary>The players, the one with the id holding the session token a sign-in gave it in place of the one it had.</summary>
        public KeptPlayers WithSession(string id, string session) =>
            new(Week, Players.Select(player => player.Id == id ? player with { Session = session } : player).ToList());

        public JObject ToJson() => new()
        {
            [VersionField] = Version,
            [WeekField] = Week.Key,
            [PlayersField] = new JArray(Players.Select(ToJson)),
        };

        /// <summary>The players the close file holds; throws <see cref="FormatException"/> on any shape the check does not write.</summary>
        public static KeptPlayers FromJson(JToken stored)
        {
            if (stored is not JObject file || file.Count != FileFieldCount || CountIn(file, VersionField) != Version)
            {
                throw new FormatException(What + " is not an object of v 1, its week and its players.");
            }

            LeaguePeriod week = LeaguePeriod.Parse(LeagueKind.Weekly, TextIn(file, WeekField)).TryGet(out LeaguePeriod? period)
                ? period
                : throw new FormatException(What + " names no week.");
            if (file[PlayersField] is not JArray { Count: > 0 } players)
            {
                throw new FormatException(What + " lists no player.");
            }

            List<KeptPlayer> kept = players.Select(player => PlayerOf(player, week)).ToList();
            if (kept.Select(player => player.Id).Distinct(StringComparer.Ordinal).Count() != kept.Count)
            {
                throw new FormatException(What + " lists a player twice.");
            }

            return new KeptPlayers(week, kept);
        }

        private static JObject ToJson(KeptPlayer player) => new()
        {
            [IdField] = player.Id,
            [SessionField] = player.Session,
            [PlaceField] = player.Expected.Place.Value,
            [SizeField] = player.Expected.Size,
            [PointsField] = player.Expected.Points.Value,
            [BandField] = LeagueAnswerJson.NameOf(player.Expected.Band),
        };

        private static KeptPlayer PlayerOf(JToken stored, LeaguePeriod week)
        {
            if (stored is not JObject player || player.Count != PlayerFieldCount)
            {
                throw new FormatException(What + " has a player that is not an object of its six fields.");
            }

            string id = TextIn(player, IdField);
            string session = TextIn(player, SessionField);
            int place = CountIn(player, PlaceField);
            int size = CountIn(player, SizeField);
            int points = CountIn(player, PointsField);
            Option<LeagueBand> band = LeagueAnswerJson.BandNamed(TextIn(player, BandField));
            bool possible = id.Length > 0 && session.Length > 0 && place >= 1 && size >= place
                && points <= LeagueRules.MostPoints(LeagueKind.Weekly).Value
                && band.TryGet(out LeagueBand named) && named == LeagueRules.BandOf(new LeaguePlace(place));
            if (!possible)
            {
                throw new FormatException(What + " has a player whose id, session token, place, size, points or band cannot be.");
            }

            var placed = new LeaguePlace(place);
            return new KeptPlayer(id, session, new LeagueResult(LeagueKind.Weekly, week.Key, placed, size, new LeaguePoints(points), LeagueRules.BandOf(placed)));
        }

        /// <summary>The field as a whole number from 0 up.</summary>
        private static int CountIn(JObject owner, string field) =>
            owner[field] is JValue { Type: JTokenType.Integer, Value: long count } && count >= 0 && count <= int.MaxValue
                ? (int)count
                : throw new FormatException(What + " has no " + field + " from 0 up.");

        private static string TextIn(JObject owner, string field) =>
            owner[field] is JValue { Type: JTokenType.String, Value: string text }
                ? text
                : throw new FormatException(What + " has no " + field + " text.");
    }
}
