using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A player's row of the rating board (Q194, docs/duel-server.md section 3): their badge, their shown rating, and when their
    /// last rated duel ended. The player's duel record gives it (<see cref="DuelRecord.BoardRow"/>), and the write that changes
    /// the record writes it into keys of its own in the same item, which the board's index can search:
    /// <c>"rating":1840,"last-duel":1797782400,"name":[12,345],"sign":"snail"</c>, the sign "none" for a player who stands none
    /// beside their name, since a key once written stays. A player who goes off the board keeps a rating of
    /// <see cref="OffTheBoard"/>.
    /// </summary>
    public sealed record BoardRow(PlayerBadge Badge, int Rating, DateTimeOffset LastDuel)
    {
        /// <summary>The rating key of a player who is not on the board: below every rating, the lowest of which is 400.</summary>
        public const int OffTheBoard = 0;

        private const string What = "A row of the rating board";

        /// <summary>The keys that hold the row, with their values; for no row, the rating key that takes the player off the board.</summary>
        public static IEnumerable<JProperty> KeysOf(Option<BoardRow> board) =>
            board.TryGet(out BoardRow? row)
                ? new[]
                {
                    new JProperty(DuelItems.RatingKey, row.Rating),
                    new JProperty(DuelItems.LastDuelKey, DuelJson.MomentJson(row.LastDuel)),
                    new JProperty(DuelItems.NameKey, StoredJson.ArrayOf(row.Badge.Name)),
                    new JProperty(DuelItems.SignKey, LeagueAnswerJson.ChoiceOf(row.Badge.Sign)),
                }
                : new[] { new JProperty(DuelItems.RatingKey, OffTheBoard) };

        /// <summary>
        /// The row that the keys of a player's item hold; None off the board. A row written before there were signs has no key
        /// of one. Throws <see cref="FormatException"/> for other values than a row's.
        /// </summary>
        public static Option<BoardRow> Of(JObject keys)
        {
            int rating = StoredJson.CountIn(keys, DuelItems.RatingKey, int.MaxValue, What);
            if (rating == OffTheBoard)
            {
                return Option.None<BoardRow>();
            }

            Option<PlayerSign> sign = keys[DuelItems.SignKey] is null
                ? Option.None<PlayerSign>()
                : StoredJson.ChoiceNamed(StoredJson.TextIn(keys, DuelItems.SignKey, What), What);
            var badge = new PlayerBadge(StoredJson.NameIn(keys, What), sign);
            return Option.Some(new BoardRow(badge, rating, DuelJson.MomentIn(keys, DuelItems.LastDuelKey, What)));
        }
    }
}
