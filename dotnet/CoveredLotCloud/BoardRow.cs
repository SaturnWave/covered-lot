using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A player's row of the rating board (Q194, docs/duel-server.md section 3): their name, their shown rating, and when their
    /// last rated duel ended. The player's duel record gives it (<see cref="DuelRecord.BoardRow"/>), and the write that changes
    /// the record writes it into keys of its own in the same item, which the board's index can search:
    /// <c>"rating":1840,"last-duel":1797782400,"name":[12,345]</c>. A player who goes off the board keeps a rating of
    /// <see cref="OffTheBoard"/>.
    /// </summary>
    public sealed record BoardRow(LeagueName Name, int Rating, DateTimeOffset LastDuel)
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
                    new JProperty(DuelItems.NameKey, StoredJson.ArrayOf(row.Name)),
                }
                : new[] { new JProperty(DuelItems.RatingKey, OffTheBoard) };

        /// <summary>The row that the keys of a player's item hold; None off the board. Throws <see cref="FormatException"/> for other values than a row's.</summary>
        public static Option<BoardRow> Of(JObject keys)
        {
            int rating = StoredJson.CountIn(keys, DuelItems.RatingKey, int.MaxValue, What);
            return rating == OffTheBoard
                ? Option.None<BoardRow>()
                : Option.Some(new BoardRow(StoredJson.NameIn(keys, What), rating, DuelJson.MomentIn(keys, DuelItems.LastDuelKey, What)));
        }
    }
}
