using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duels' rating board (Q194, docs/duel-server.md section 3), on a Cloud Save kept in memory. On it are the players
    /// whose rating is settled and whose last rated duel ended in the last 7 days, 7 days ago to the second among them. The
    /// answer shows the 100 highest ratings, equal ones sharing a place in the order of their names, and where the player
    /// stands: in that top, their row marked; below it, between the 5 just above and the 5 just below, whose rows have a place
    /// only when the top has their rating; or not on the board, unsettled or inactive, with the top all the same. Their own
    /// row comes from their record. A rated duel that settles a rating puts the player on the board, with their name in it and
    /// its moment; DeleteMyData's part takes them off. Reading the board writes nothing, and every answer reads with the
    /// phone's reader.
    /// </summary>
    public sealed class RatingBoardTests : DuelServerTests
    {
        private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

        [Fact]
        public async Task A_player_who_never_duelled_sees_the_empty_board_unsettled_at_1500_and_the_call_writes_nothing()
        {
            string answer = await BoardAsync(One, Noon);

            Assert.Equal("{\"rating\":1500,\"provisional\":true,\"standing\":\"unsettled\",\"top\":[]}", answer);
            Assert.Equal(new[] { "read record " + One, TopSearch(Noon) }, Cloud.Calls);
        }

        [Fact]
        public async Task The_top_holds_the_settled_players_of_the_last_7_days_from_the_highest_rating_down_equal_ratings_sharing_a_place()
        {
            Put("player-high", 2100, new LeagueName(9, 9), Noon - Hour);
            Put("player-same", 1840, new LeagueName(3, 0), Noon - Day);
            Put(One, 1840, new LeagueName(3, 1), Noon - 2 * Day);
            Put("player-same-too", 1840, new LeagueName(2, 7), Noon - 3 * Day);
            Put("player-a-week-ago", 1790, new LeagueName(1, 1), Noon - Week);
            Put("player-longer-ago", 2500, new LeagueName(2, 2), Noon - Week - Second);
            Cloud.ChangeRecord("player-unsettled", _ => Rated(2400, Noon - Hour, 75.5, new LeagueName(4, 4)));

            string answer = await BoardAsync(One, Noon);

            Assert.Equal(
                BoardText(1840, "top", RowText(new LeagueName(9, 9), 2100, 1), RowText(new LeagueName(2, 7), 1840, 2), RowText(new LeagueName(3, 0), 1840, 2),
                    RowText(new LeagueName(3, 1), 1840, 2, isYou: true), RowText(new LeagueName(1, 1), 1790, 5)),
                answer);
        }

        [Fact]
        public async Task A_player_below_the_top_sees_the_5_just_above_them_and_the_5_just_below_without_a_place()
        {
            PutEach(100, 2001);
            PutEach(7, 1801);
            PutEach(7, 1793);
            Put(One, 1800, new LeagueName(0, 2), Noon - Hour);
            Put(Two, 1800, new LeagueName(0, 1), Noon - Hour);

            string answer = await BoardAsync(One, Noon);

            string top = string.Join(",", Enumerable.Range(1, 100).Select(place => RowText(NameAt(2101 - place), 2101 - place, place)));
            string above = string.Join(",", new[] { 1805, 1804, 1803, 1802, 1801 }.Select(rating => RowText(NameAt(rating), rating)));
            string below = string.Join(",", new[] { 1799, 1798, 1797, 1796 }.Select(rating => RowText(NameAt(rating), rating)));
            Assert.Equal(
                "{\"rating\":1800,\"provisional\":false,\"standing\":\"below\",\"top\":[" + top + "],\"around\":[" + above + ","
                + RowText(new LeagueName(0, 2), 1800, isYou: true) + "," + RowText(new LeagueName(0, 1), 1800) + "," + below + "]}",
                answer);
            string since = Seconds(Noon - Week);
            Assert.Equal(
                new[] { "read record " + One, TopSearch(Noon), "search rated above 1800 since " + since + " most 6", "search rated up to 1800 since " + since + " most 6" },
                Cloud.Calls);
        }

        [Fact]
        public async Task A_player_the_top_leaves_out_at_its_last_rating_still_shows_that_rating_s_place_and_the_name_before_is_the_one_in_the_top()
        {
            PutEach(99, 2001);
            Put(One, 2000, new LeagueName(0, 2), Noon - Hour);
            Put(Two, 2000, new LeagueName(0, 1), Noon - Minute);
            Put(Three, 1999, new LeagueName(0, 3), Noon - Hour);

            string one = await BoardAsync(One, Noon);
            string two = await BoardAsync(Two, Noon);

            Assert.EndsWith(
                RowText(new LeagueName(0, 1), 2000, 100) + "],\"around\":["
                + string.Join(",", new[] { 2005, 2004, 2003, 2002, 2001 }.Select(rating => RowText(NameAt(rating), rating, 2100 - rating))) + ","
                + RowText(new LeagueName(0, 2), 2000, 100, isYou: true) + "," + RowText(new LeagueName(0, 1), 2000, 100) + ","
                + RowText(new LeagueName(0, 3), 1999) + "]}",
                one,
                StringComparison.Ordinal);
            Assert.StartsWith("{\"rating\":2000,\"provisional\":false,\"standing\":\"top\",", two, StringComparison.Ordinal);
            Assert.EndsWith("," + RowText(new LeagueName(0, 1), 2000, 100, isYou: true) + "]}", two, StringComparison.Ordinal);
        }

        [Fact]
        public async Task A_player_whose_last_rated_duel_ended_more_than_7_days_ago_is_inactive_and_their_rating_turns_provisional_with_the_years()
        {
            Put(One, 1840, new LeagueName(1, 2), Noon - Week - Second);
            Put(Two, 1700, new LeagueName(3, 4), Noon - Week);

            string now = await BoardAsync(One, Noon);
            string exactlyAWeek = await BoardAsync(Two, Noon);
            string twoYearsLater = await BoardAsync(One, Noon + 730 * Day);

            Assert.Equal(BoardText(1840, "inactive", RowText(new LeagueName(3, 4), 1700, 1)), now);
            Assert.Equal(BoardText(1700, "top", RowText(new LeagueName(3, 4), 1700, 1, isYou: true)), exactlyAWeek);
            Assert.Equal("{\"rating\":1840,\"provisional\":true,\"standing\":\"inactive\",\"top\":[]}", twoYearsLater);
        }

        [Fact]
        public async Task A_player_whose_rating_has_changed_but_not_settled_sees_it_with_the_top_and_is_not_on_the_board()
        {
            Cloud.ChangeRecord(One, _ => Rated(1840, Noon - Hour, 75.5, new LeagueName(1, 2)));
            Put(Two, 1700, new LeagueName(3, 4), Noon - Hour);

            Assert.Equal(BoardText(1840, "unsettled", RowText(new LeagueName(3, 4), 1700, 1)), await BoardAsync(One, Noon));
        }

        [Fact]
        public async Task The_rated_duel_that_settles_a_rating_puts_the_player_on_the_board_with_their_name_in_it_and_its_moment()
        {
            Cloud.ChangeRecord(One, _ => Rated(1500, Noon - Day, 75.2, new LeagueName(1, 2)));
            Assert.Contains("\"standing\":\"unsettled\"", await BoardAsync(One, Noon), StringComparison.Ordinal);

            await PlayToAnEndAsync(One, Two, Noon);

            BoardRow row = Some(Cloud.RecordOf(One).BoardRow);
            Assert.Equal((NameOf(One), Noon + 2 * Hour), (row.Name, row.LastDuel));
            Assert.NotEqual(new LeagueName(1, 2), row.Name);
            Assert.True(row.Rating > 1500, "The winner's shown rating is " + N(row.Rating) + ".");
            Assert.Equal(BoardText(row.Rating, "top", RowText(row.Name, row.Rating, 1, isYou: true)), await BoardAsync(One, Noon + 3 * Hour));
            Assert.False(Cloud.RecordOf(Two).BoardRow.HasValue);
        }

        [Fact]
        public async Task DeleteMyData_s_part_takes_the_player_s_record_and_their_row_and_a_second_one_finds_nothing_to_do()
        {
            Put(One, 1840, new LeagueName(1, 2), Noon - Hour);
            Put(Two, 1700, new LeagueName(3, 4), Noon - Hour);

            await DuelsOf(One, Noon).DeleteRecordAsync();
            await DuelsOf(One, Noon).DeleteRecordAsync();

            Assert.False(Cloud.HasRecord(One));
            Assert.Equal(BoardText(1700, "top", RowText(new LeagueName(3, 4), 1700, 1, isYou: true)), await BoardAsync(Two, Noon));
        }

        private void Put(string player, int rating, LeagueName name, DateTimeOffset lastDuel) => Cloud.ChangeRecord(player, _ => Rated(rating, lastDuel, 60, name));

        /// <summary>As many players as asked for, rated from the lowest rating up, a point apart, each named after their rating.</summary>
        private void PutEach(int count, int lowest)
        {
            foreach (int rating in Enumerable.Range(lowest, count))
            {
                Put("player-rated-" + N(rating), rating, NameAt(rating), Noon - Hour);
            }
        }

        private static LeagueName NameAt(int rating) => new(1, rating);

        /// <summary>The answer for a rating without a "?" that stands so, with the top's rows and no others.</summary>
        private static string BoardText(int rating, string standing, params string[] top) =>
            "{\"rating\":" + N(rating) + ",\"provisional\":false,\"standing\":\"" + standing + "\",\"top\":[" + string.Join(",", top) + "]}";

        private static string RowText(LeagueName name, int rating, int? place = null, bool isYou = false) =>
            "{\"name\":[" + N(name.First) + "," + N(name.Second) + "],\"rating\":" + N(rating) + (place is int known ? ",\"place\":" + N(known) : string.Empty)
            + (isYou ? ",\"you\":true" : string.Empty) + "}";

        private static string TopSearch(DateTimeOffset now) => "search rated up to 2147483647 since " + Seconds(now - Week) + " most 100";

        private static string Seconds(DateTimeOffset moment) => moment.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
    }
}
