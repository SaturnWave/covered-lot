using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' rating board for one player's call (Q194, docs/duel-server.md section 3). On the board are the players whose
    /// rating is settled and whose last rated duel ended in the last 7 days: the answer shows its 100 highest ratings, equal
    /// ratings sharing a place, and where the player stands, in that top, below it with the players just above and just below
    /// them, or not on the board. The other players' rows come from searches of the board's index, and the player's own from
    /// their duel record, so that the answer shows one rating of theirs everywhere. The record is read as it stands: a duel
    /// that ended since, with the player's record not following yet, changes it at GetDuels, as everywhere else.
    /// </summary>
    public sealed class RatingBoard
    {
        /// <summary>How many rows a search just above or just below the player asks for: the player's own may be one of them.</summary>
        private const int NeighboursAsked = DuelRules.BoardNeighbours + 1;

        private readonly IDuelStore _store;

        /// <summary>The caller's player id, which the endpoint took from their token.</summary>
        private readonly string _player;

        private readonly TimeProvider _clock;

        public RatingBoard(IDuelStore store, string player, TimeProvider clock)
        {
            _store = store;
            _player = player;
            _clock = clock;
        }

        public async Task<GetRatingBoardAnswer> GetAsync()
        {
            DateTimeOffset now = DuelTimes.Now(_clock);
            DateTimeOffset since = now - DuelDeadlines.BoardActivity;
            DuelRecord record = (await _store.RecordAsync(_player)).Value;
            int rating = record.ShownRating;
            bool isProvisional = record.IsProvisionalAt(now);
            IEnumerable<RatedPlayer> others = OthersOf(await _store.RatedUpToAsync(int.MaxValue, since, DuelRules.BoardTop));
            if (!record.BoardRow.TryGet(out BoardRow? row))
            {
                return GetRatingBoardAnswer.Unsettled(rating, isProvisional, RowsOf(InOrder(others)));
            }

            if (row.LastDuel < since)
            {
                return GetRatingBoardAnswer.Inactive(rating, isProvisional, RowsOf(InOrder(others)));
            }

            var own = new RatedPlayer(_player, row);
            List<RatedPlayer> top = InOrder(others.Append(own)).Take(DuelRules.BoardTop).ToList();
            if (top.Contains(own))
            {
                return GetRatingBoardAnswer.InTop(rating, isProvisional, RowsOf(top));
            }

            IEnumerable<RatedPlayer> above = OthersOf(await _store.RatedAboveAsync(rating, since, NeighboursAsked)).Take(DuelRules.BoardNeighbours);
            IEnumerable<RatedPlayer> below = OthersOf(await _store.RatedUpToAsync(rating, since, NeighboursAsked)).Take(DuelRules.BoardNeighbours);
            List<RatedPlayer> around = InOrder(above).Append(own).Concat(InOrder(below)).ToList();
            return GetRatingBoardAnswer.Below(rating, isProvisional, RowsOf(top), RowsOf(around, top));
        }

        /// <summary>The players found but the caller, whose own row their record gives.</summary>
        private IEnumerable<RatedPlayer> OthersOf(IReadOnlyList<RatedPlayer> found) => found.Where(player => !IsCaller(player));

        private bool IsCaller(RatedPlayer player) => string.Equals(player.Player, _player, StringComparison.Ordinal);

        /// <summary>From the highest rating down, equal ratings in the order of their names, then of their ids, so that every call shows one order.</summary>
        private static IEnumerable<RatedPlayer> InOrder(IEnumerable<RatedPlayer> players) =>
            players.OrderByDescending(player => player.Row.Rating)
                .ThenBy(player => player.Row.Badge.Name.First)
                .ThenBy(player => player.Row.Badge.Name.Second)
                .ThenBy(player => player.Player, StringComparer.Ordinal);

        /// <summary>The top's rows, each at the place its rating gives.</summary>
        private IReadOnlyList<RatingRowAnswer> RowsOf(IEnumerable<RatedPlayer> top)
        {
            List<RatedPlayer> players = top.ToList();
            return RowsOf(players, players);
        }

        /// <summary>The players' rows, each at the place its rating has in the top; without one when the top has no such rating, since nobody is counted below it.</summary>
        private IReadOnlyList<RatingRowAnswer> RowsOf(IReadOnlyList<RatedPlayer> players, IReadOnlyList<RatedPlayer> top)
        {
            List<int> ratings = top.Select(player => player.Row.Rating).ToList();
            Dictionary<int, LeaguePlace> places = ratings.Zip(DuelRules.PlacesOf(ratings))
                .DistinctBy(placed => placed.First)
                .ToDictionary(placed => placed.First, placed => placed.Second);
            return players.Select(player => RatingRowAnswer.Of(
                player.Row,
                places.TryGetValue(player.Row.Rating, out LeaguePlace place) ? Option.Some(place) : Option.None<LeaguePlace>(),
                IsCaller(player))).ToList();
        }
    }
}
