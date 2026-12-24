using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>The player's open attempt: the duel, and their seat in it.</summary>
    public sealed record OpenAttempt(DuelId Duel, DuelSeat Seat);

    /// <summary>A player of a duel as the other player knows them: their player id, which pairing and blocking read and no answer carries, and their badge.</summary>
    public sealed record DuelOpponent(string Player, PlayerBadge Badge);

    /// <summary>
    /// A duel's result as the player's record keeps it: the duel's kind, the stage it closed at (ended, or void: unanswered, or
    /// withdrawn because the opponent deleted their online data) and the moment it did, the player's play, the opponent's play
    /// (None for a void duel), the opponent (None for a duel nobody took, and once the opponent deleted their online data), the
    /// rating change (a rated duel that ended), and whether an answer has shown it.
    /// </summary>
    public sealed record KeptDuel(
        DuelId Duel, DuelKind Kind, DuelStage Stage, DateTimeOffset At, DuelPlay Mine, Option<DuelPlay> Theirs, Option<DuelOpponent> Opponent,
        Option<DuelRatingChange> Rating, bool Seen)
    {
        /// <summary>The player's line to the opponent (Q232); None while they have said none, and once the opponent deleted their online data.</summary>
        public Option<DuelLine> Said { get; init; } = Option.None<DuelLine>();

        /// <summary>The opponent's line to the player; None as the player's own is.</summary>
        public Option<DuelLine> Heard { get; init; } = Option.None<DuelLine>();

        /// <summary>The opponent as one a line can pass to and from: None unless both players sent a try, and once the opponent deleted their online data.</summary>
        public Option<DuelOpponent> Partner =>
            Theirs.TryGet(out DuelPlay? theirs) && DuelRules.BothPlayed(Mine, theirs) ? Opponent : Option.None<DuelOpponent>();
    }

    /// <summary>
    /// A player's duel record, in the player's own Private custom item (<see cref="DuelItems.OfPlayer"/>), which only a server
    /// reaches, since it holds other players' ids (docs/duel-server.md section 1): their rating with the moment of its last
    /// change, the badge the rating board shows them with, their open attempt (at most one), the duels whose first result is
    /// theirs and has not ended (at most 3, oldest first), their last 100 results (newest first), and the players they blocked
    /// (at most 200, oldest first).
    /// <c>{"v":1,"rating":{…},"changed":1797782400,"name":[12,345],"open":{"duel":"…","seat":"first"},"waiting":["…"],"results":[{"duel":"…","at":1797782400,"mine":{…},"theirs":{…},"opponent":{"player":"…","name":[12,345]},"rating":{"before":1500,"after":1662},"seen":true}],"blocked":["…"]}</c>,
    /// "changed" absent before the first change, "name" while the record holds no badge (<see cref="Badge"/>), "open" while no
    /// attempt is open, and "sign" beside a "name" there only for a player who stands one; a friend duel's result also has
    /// <c>"kind":"friend"</c>, which no rated duel's names, a withdrawn one's <c>"withdrawn":true</c>, and one after which a line
    /// was said its name, <c>"said":"good-duel"</c> or <c>"heard":"thanks"</c> (Q232). "opponent" is absent when the opponent
    /// deleted their online data, and the lines with it (<see cref="Forgetting"/>). A duel's end changes the record once:
    /// <see cref="Settling"/> moves the duel from the open attempt or the waiting results into the results. The record gives
    /// the player's row of the rating board (<see cref="BoardRow"/>), which is written with it. Only the module writes it, so
    /// a stored value reads only when writing it back gives the same value (<see cref="DuelJson.SameAsWritten"/>).
    /// </summary>
    public sealed class DuelRecord
    {
        /// <summary>The most players one player blocks: past these, the first blocked are unblocked.</summary>
        public const int MostBlocked = 200;

        private const string What = "The player's duel record";
        private const string RatingField = "rating";
        private const string ChangedField = "changed";
        private const string OpenField = "open";
        private const string WaitingField = "waiting";
        private const string ResultsField = "results";
        private const string BlockedField = "blocked";
        private const string DuelField = "duel";
        private const string KindField = "kind";
        private const string SeatField = "seat";
        private const string AtField = "at";
        private const string MineField = "mine";
        private const string TheirsField = "theirs";
        private const string OpponentField = "opponent";
        private const string PlayerField = "player";
        private const string BeforeField = "before";
        private const string AfterField = "after";
        private const string SaidField = "said";
        private const string HeardField = "heard";
        private const string WithdrawnField = "withdrawn";
        private const string SeenField = "seen";

        private DuelRecord(
            DuelRating rating, Option<DateTimeOffset> changed, Option<PlayerBadge> badge, Option<OpenAttempt> open, IReadOnlyList<DuelId> waiting,
            IReadOnlyList<KeptDuel> results, IReadOnlyList<string> blocked)
        {
            if (changed.HasValue && !badge.HasValue)
            {
                throw new ArgumentException("The first rated duel that changed the rating gave the player's badge.", nameof(badge));
            }

            if (waiting.Count > DuelRules.MostWaiting || results.Count > DuelRules.ResultsKept || blocked.Count > MostBlocked)
            {
                throw new ArgumentException("A duel record holds at most 3 waiting results, 100 results and 200 blocked players.");
            }

            if (open.TryGet(out OpenAttempt? attempt) && waiting.Contains(attempt.Duel))
            {
                throw new ArgumentException("A duel is the player's open attempt or one of their waiting results, never both.", nameof(open));
            }

            Rating = rating;
            Changed = changed;
            Badge = badge;
            Open = open;
            Waiting = waiting;
            Results = results;
            Blocked = blocked;
        }

        /// <summary>The record of a player who never duelled: the start rating (Q194), and nothing else.</summary>
        public static DuelRecord New { get; } = new(
            DuelRatings.Start, Option.None<DateTimeOffset>(), Option.None<PlayerBadge>(), Option.None<OpenAttempt>(), Array.Empty<DuelId>(),
            Array.Empty<KeptDuel>(), Array.Empty<string>());

        public DuelRating Rating { get; }

        /// <summary>The moment of the rating's last change, the end of the last rated duel; None before the first.</summary>
        public Option<DateTimeOffset> Changed { get; }

        /// <summary>
        /// The badge the rating board shows the player with: the one they had in the first rated duel that changed the rating,
        /// unless ChooseSign left another, which every later duel leaves as it is, so that a duel played under an older sign
        /// does not bring that sign back. None before either.
        /// </summary>
        public Option<PlayerBadge> Badge { get; }

        /// <summary>The rating as the phone shows it, a whole number (Q194).</summary>
        public int ShownRating => DuelRatings.Shown(Rating.Value);

        /// <summary>
        /// The player's row of the rating board (Q194); None while their rating is not settled, as it stood at its last change:
        /// the board shows nobody whose last rated duel is more than a week old, and in a week a settled deviation hardly grows.
        /// </summary>
        public Option<BoardRow> BoardRow =>
            Changed.TryGet(out DateTimeOffset lastDuel) && Badge.TryGet(out PlayerBadge badge) && DuelRatings.IsSettled(Rating.Deviation)
                ? Option.Some(new BoardRow(badge, ShownRating, lastDuel))
                : Option.None<BoardRow>();

        public Option<OpenAttempt> Open { get; }

        /// <summary>The duels whose first result is the player's and has not ended, oldest first.</summary>
        public IReadOnlyList<DuelId> Waiting { get; }

        /// <summary>The player's last results, the newest first.</summary>
        public IReadOnlyList<KeptDuel> Results { get; }

        /// <summary>The players this player blocked, the first blocked first.</summary>
        public IReadOnlyList<string> Blocked { get; }

        /// <summary>The duels a call reads to bring this record in line with them: the open attempt's and the waiting results'.</summary>
        public IReadOnlyList<DuelId> Unsettled =>
            (Open.TryGet(out OpenAttempt? attempt) ? new[] { attempt.Duel } : Array.Empty<DuelId>()).Concat(Waiting).ToList();

        /// <summary>Whether the phone shows the rating with a "?" at the moment (Q194), its deviation grown with the time since its last change.</summary>
        public bool IsProvisionalAt(DateTimeOffset now) => DuelRatings.IsProvisional(DuelRatings.DeviationAt(Rating, Changed, now));

        /// <summary>This record with the attempt open. Throws when one is open already (Q193: at most one).</summary>
        public DuelRecord Opening(OpenAttempt attempt) =>
            Open.HasValue
                ? throw new InvalidOperationException("The player has an attempt open already.")
                : new DuelRecord(Rating, Changed, Badge, Option.Some(attempt), Waiting, Results, Blocked);

        /// <summary>This record with the badge for the rating board (<see cref="Badge"/>); the same record when it holds that one already.</summary>
        public DuelRecord Showing(PlayerBadge badge) =>
            Badge == Option.Some(badge) ? this : new DuelRecord(Rating, Changed, Option.Some(badge), Open, Waiting, Results, Blocked);

        /// <summary>
        /// This record in line with the duel's stored state, the player being in the seat: once the first result is in, the
        /// player's first attempt moves to the waiting results; once the duel ended or went void, it moves from the open
        /// attempt or the waiting results into the results, marked seen as given, and a rated duel that ended changes the
        /// rating, at the moment it ended; one that ended before the last rated duel leaves that moment as it is. The same record
        /// when the duel is neither open nor waiting here, so that a duel's end changes the record once.
        /// </summary>
        public DuelRecord Settling(DuelId duel, DuelState stored, DuelSeat seat, bool seen)
        {
            bool isOpen = Open.TryGet(out OpenAttempt? attempt) && attempt.Duel.Equals(duel);
            if (!isOpen && !Waiting.Contains(duel))
            {
                return this;
            }

            if (!stored.Progress.ClosedAt.TryGet(out DateTimeOffset at))
            {
                bool firstResultIn = stored.Progress.Stage is DuelStage.Waiting or DuelStage.SecondPlaying;
                return isOpen && seat == DuelSeat.First && firstResultIn
                    ? new DuelRecord(Rating, Changed, Badge, Option.None<OpenAttempt>(), Waiting.Append(duel).ToList(), Results, Blocked)
                    : this;
            }

            DuelSeat other = DuelState.OtherSeat(seat);
            Option<DuelOpponent> opponent = stored.SideIn(other).TryGet(out DuelSide? side) ? side.Who : Option.None<DuelOpponent>();
            DuelPlay mine = stored.PlayOf(seat).Or(new DuelPlay.Unsent());
            DuelRating rating = Rating;
            Option<DateTimeOffset> changed = Changed;
            Option<PlayerBadge> badge = Badge;
            Option<DuelRatingChange> change = Option.None<DuelRatingChange>();
            Option<DuelPlay> theirs = Option.None<DuelPlay>();
            if (stored.Progress is DuelProgress.Ended ended && side is not null)
            {
                theirs = stored.PlayOf(other);
                if (ended.Kind == DuelKind.Rated)
                {
                    rating = DuelRatings.After(Rating, Changed, Glicko2Game.Against(side.Rating, ended.OutcomeFor(seat)), at);
                    change = Option.Some(new DuelRatingChange(ShownRating, DuelRatings.Shown(rating.Value)));
                    changed = Changed.TryGet(out DateTimeOffset lastDuel) && lastDuel > at ? Changed : Option.Some(at);
                    badge = Badge.HasValue ? Badge : Option.Some(BadgeIn(stored, seat));
                }
            }

            var kept = new KeptDuel(duel, stored.Progress.Kind, stored.Progress.Stage, at, mine, theirs, opponent, change, seen);
            List<KeptDuel> results = Results.Prepend(kept).OrderByDescending(result => result.At).Take(DuelRules.ResultsKept).ToList();
            return new DuelRecord(
                rating, changed, badge, isOpen ? Option.None<OpenAttempt>() : Open, Waiting.Where(waiting => !waiting.Equals(duel)).ToList(), results, Blocked);
        }

        /// <summary>This record without the duel in its open attempt or waiting results, for a duel whose item is gone.</summary>
        public DuelRecord Dropping(DuelId duel) => new(
            Rating, Changed, Badge, Open.TryGet(out OpenAttempt? attempt) && attempt.Duel.Equals(duel) ? Option.None<OpenAttempt>() : Open,
            Waiting.Where(waiting => !waiting.Equals(duel)).ToList(), Results, Blocked);

        /// <summary>This record with every result shown.</summary>
        public DuelRecord WithEveryResultSeen() =>
            new(Rating, Changed, Badge, Open, Waiting, Results.Select(result => result with { Seen = true }).ToList(), Blocked);

        /// <summary>This record with the player blocked, the first blocked unblocked past <see cref="MostBlocked"/>; the same record when they are blocked already.</summary>
        public DuelRecord Blocking(string player) =>
            HasBlocked(player)
                ? this
                : new DuelRecord(Rating, Changed, Badge, Open, Waiting, Results, Blocked.Append(player).TakeLast(MostBlocked).ToList());

        public bool HasBlocked(string player) => Blocked.Contains(player, StringComparer.Ordinal);

        /// <summary>The player's result of the duel; None when the record keeps none.</summary>
        public Option<KeptDuel> ResultIn(DuelId duel) =>
            Results.FirstOrDefault(result => result.Duel.Equals(duel)) is { } kept ? Option.Some(kept) : Option.None<KeptDuel>();

        /// <summary>This record with the player's line to the opponent of the duel's result (Q232).</summary>
        public DuelRecord Saying(DuelId duel, DuelLine line) => WithResult(duel, result => result with { Said = Option.Some(line) });

        /// <summary>
        /// This record with the line the opponent of the duel's result said to the player (Q232). The same record when it holds
        /// their line already, as the first one stands; when it keeps no result of the duel with them; and when the player has
        /// blocked them.
        /// </summary>
        public DuelRecord Hearing(DuelId duel, DuelLine line, string from)
        {
            bool hears = !HasBlocked(from)
                && ResultIn(duel).TryGet(out KeptDuel? result) && !result.Heard.HasValue
                && result.Partner.TryGet(out DuelOpponent? partner) && string.Equals(partner.Player, from, StringComparison.Ordinal);
            return hears ? WithResult(duel, kept => kept with { Heard = Option.Some(line) }) : this;
        }

        private DuelRecord WithResult(DuelId duel, Func<KeptDuel, KeptDuel> change) =>
            new(Rating, Changed, Badge, Open, Waiting, Results.Select(result => result.Duel.Equals(duel) ? change(result) : result).ToList(), Blocked);

        /// <summary>
        /// This record without the player, who deleted their online data (Q115): no result keeps them as its opponent, nor a line
        /// said by or to them, and they are no longer blocked. The same record when it does not name them.
        /// </summary>
        public DuelRecord Forgetting(string player)
        {
            bool IsAgainst(KeptDuel result) =>
                result.Opponent.TryGet(out DuelOpponent? opponent) && string.Equals(opponent.Player, player, StringComparison.Ordinal);

            return HasBlocked(player) || Results.Any(IsAgainst)
                ? new DuelRecord(
                    Rating, Changed, Badge, Open, Waiting,
                    Results.Select(result => IsAgainst(result) ? WithoutOpponent(result) : result).ToList(),
                    Blocked.Where(blocked => !string.Equals(blocked, player, StringComparison.Ordinal)).ToList())
                : this;
        }

        private static KeptDuel WithoutOpponent(KeptDuel result) =>
            result with { Opponent = Option.None<DuelOpponent>(), Said = Option.None<DuelLine>(), Heard = Option.None<DuelLine>() };

        /// <summary>The opponents of the results that ended or went void at the moment given or later.</summary>
        public IEnumerable<string> OpponentsSince(DateTimeOffset from) =>
            Results.Where(result => result.At >= from).SelectMany(result => result.Opponent.TryGet(out DuelOpponent? opponent)
                ? new[] { opponent.Player }
                : Array.Empty<string>());

        public JObject ToJson()
        {
            var record = new JObject
            {
                [StoredJson.VersionField] = StoredJson.Version,
                [RatingField] = DuelJson.RatingJson(Rating),
            };
            if (Changed.TryGet(out DateTimeOffset lastDuel))
            {
                record[ChangedField] = DuelJson.MomentJson(lastDuel);
            }

            if (Badge.TryGet(out PlayerBadge badge))
            {
                StoredJson.AddBadge(record, badge);
            }

            if (Open.TryGet(out OpenAttempt? attempt))
            {
                record[OpenField] = new JObject { [DuelField] = attempt.Duel.Hex, [SeatField] = DuelAnswerJson.NameOf(attempt.Seat) };
            }

            record[WaitingField] = new JArray(Waiting.Select(duel => duel.Hex));
            record[ResultsField] = new JArray(Results.Select(ResultJson));
            record[BlockedField] = new JArray(Blocked);
            return record;
        }

        /// <summary>Reads a stored record. Throws <see cref="FormatException"/> for any value that <see cref="ToJson"/> would not write.</summary>
        public static DuelRecord FromJson(JToken stored)
        {
            if (!(stored is JObject record) || StoredJson.CountIn(record, StoredJson.VersionField, StoredJson.Version, What) != StoredJson.Version)
            {
                throw new FormatException(What + " is not an object of v 1.");
            }

            Option<DateTimeOffset> changed = record[ChangedField] is null
                ? Option.None<DateTimeOffset>()
                : Option.Some(DuelJson.MomentIn(record, ChangedField, What));
            Option<PlayerBadge> badge = !changed.HasValue && record[LeagueAnswerJson.NameMember] is null
                ? Option.None<PlayerBadge>()
                : Option.Some(StoredJson.BadgeIn(record, What));
            Option<OpenAttempt> open = record[OpenField] is null ? Option.None<OpenAttempt>() : Option.Some(OpenOf(record));
            List<DuelId> waiting = ArrayIn(record, WaitingField).Select(DuelOf).ToList();
            List<KeptDuel> results = ArrayIn(record, ResultsField).Select(ResultOf).ToList();
            List<string> blocked = ArrayIn(record, BlockedField).Select(TextOf).ToList();
            bool openAndWaiting = open.TryGet(out OpenAttempt? attempt) && waiting.Contains(attempt.Duel);
            if (waiting.Count > DuelRules.MostWaiting || results.Count > DuelRules.ResultsKept || blocked.Count > MostBlocked || openAndWaiting)
            {
                throw new FormatException(What + " holds more than its limits, or a duel both open and waiting.");
            }

            var read = new DuelRecord(DuelJson.RatingIn(record, RatingField, What), changed, badge, open, waiting, results, blocked);
            if (!DuelJson.SameAsWritten(read.ToJson(), record))
            {
                throw new FormatException(What + " holds other fields than its rating, attempts, results and blocked players.");
            }

            return read;
        }

        /// <summary>The badge the player had when their attempt in the duel opened, which names them for as long as they have a record to follow it.</summary>
        private static PlayerBadge BadgeIn(DuelState stored, DuelSeat seat) =>
            stored.SideIn(seat).TryGet(out DuelSide? own) && own.Who.TryGet(out DuelOpponent? me)
                ? me.Badge
                : throw new InvalidOperationException("The duel does not name the player whose record follows it.");

        private static JObject ResultJson(KeptDuel result)
        {
            var json = new JObject
            {
                [DuelField] = result.Duel.Hex,
                [AtField] = DuelJson.MomentJson(result.At),
                [MineField] = DuelJson.PlayJson(result.Mine),
            };
            if (result.Kind != DuelKind.Rated)
            {
                json[KindField] = DuelAnswerJson.NameOf(result.Kind);
            }

            if (result.Theirs.TryGet(out DuelPlay? theirs))
            {
                json[TheirsField] = DuelJson.PlayJson(theirs);
            }

            if (result.Opponent.TryGet(out DuelOpponent? opponent))
            {
                var named = new JObject { [PlayerField] = opponent.Player };
                StoredJson.AddBadge(named, opponent.Badge);
                json[OpponentField] = named;
            }

            if (result.Rating.TryGet(out DuelRatingChange change))
            {
                json[RatingField] = new JObject { [BeforeField] = change.Before, [AfterField] = change.After };
            }

            if (result.Said.TryGet(out DuelLine said))
            {
                json[SaidField] = DuelAnswerJson.NameOf(said);
            }

            if (result.Heard.TryGet(out DuelLine heard))
            {
                json[HeardField] = DuelAnswerJson.NameOf(heard);
            }

            if (result.Stage == DuelStage.Withdrawn)
            {
                json[WithdrawnField] = true;
            }

            json[SeenField] = result.Seen;
            return json;
        }

        private static KeptDuel ResultOf(JToken stored)
        {
            const string what = "A result of the player's duel record";
            if (!(stored is JObject result))
            {
                throw new FormatException(what + " is not an object.");
            }

            Option<DuelPlay> theirs = result[TheirsField] is null ? Option.None<DuelPlay>() : Option.Some(DuelJson.PlayIn(result, TheirsField, what));
            Option<DuelOpponent> opponent = result[OpponentField] is JObject named
                ? Option.Some(new DuelOpponent(StoredJson.TextIn(named, PlayerField, what), StoredJson.BadgeIn(named, what)))
                : Option.None<DuelOpponent>();
            Option<DuelRatingChange> change = result[RatingField] is JObject rating
                ? Option.Some(new DuelRatingChange(
                    StoredJson.CountIn(rating, BeforeField, int.MaxValue, what), StoredJson.CountIn(rating, AfterField, int.MaxValue, what)))
                : Option.None<DuelRatingChange>();
            DuelStage voidAt = result[WithdrawnField] is null ? DuelStage.Unanswered : DuelStage.Withdrawn;
            var kept = new KeptDuel(
                DuelJson.DuelIn(result, DuelField, what),
                result[KindField] is null ? DuelKind.Rated : StoredJson.NamedIn(result, KindField, DuelAnswerJson.KindNamed, what),
                theirs.HasValue ? DuelStage.Ended : voidAt,
                DuelJson.MomentIn(result, AtField, what),
                DuelJson.PlayIn(result, MineField, what),
                theirs,
                opponent,
                change,
                StoredJson.FlagIn(result, SeenField, what))
            {
                Said = LineIn(result, SaidField, what),
                Heard = LineIn(result, HeardField, what),
            };
            return kept.Partner.HasValue || !(kept.Said.HasValue || kept.Heard.HasValue)
                ? kept
                : throw new FormatException(what + " holds a line that no two players can have said.");
        }

        /// <summary>The ready-made line the field names; None when the result has no such field.</summary>
        private static Option<DuelLine> LineIn(JObject result, string field, string what) =>
            result[field] is null ? Option.None<DuelLine>() : Option.Some(StoredJson.NamedIn(result, field, DuelAnswerJson.LineNamed, what));

        private static OpenAttempt OpenOf(JObject record)
        {
            const string what = "The open attempt of the player's duel record";
            JObject open = record[OpenField] as JObject ?? throw new FormatException(what + " is not an object.");
            return new OpenAttempt(DuelJson.DuelIn(open, DuelField, what), StoredJson.NamedIn(open, SeatField, DuelAnswerJson.SeatNamed, what));
        }

        private static JArray ArrayIn(JObject record, string field) =>
            record[field] as JArray ?? throw new FormatException(What + " has no " + field + " array.");

        private static DuelId DuelOf(JToken stored) =>
            stored is JValue { Type: JTokenType.String, Value: string hex } && DuelId.Parse(hex).TryGet(out DuelId? duel)
                ? duel
                : throw new FormatException(What + " lists a waiting result that is no duel's id.");

        private static string TextOf(JToken stored) =>
            stored is JValue { Type: JTokenType.String, Value: string text } ? text : throw new FormatException(What + " lists a blocked player that is no text.");
    }
}
