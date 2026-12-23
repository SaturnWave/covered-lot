using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// GetRatingBoard's answer as the phone reads it from Cloud Code's reply (Q194, docs/duel-server.md). Each answer the
    /// module writes reads back to the same one, each row with the sign beside its name or with none: the player in the
    /// top, below it with the rows around theirs, unsettled, or inactive. A reply out of the contract is invalid at the
    /// path of its fault: a member missing, unknown or of another type; a standing no player has; rows around the player
    /// that their standing does not have, or that it lacks; a top of more than 100 rows, out of order, or at places their
    /// ratings do not give; the player's own row missing, doubled, with another rating or where they do not stand; and
    /// around them, more than 5 rows on a side, a row with their rating above them, or a place other than the one the top
    /// gives the rating.
    /// </summary>
    public sealed class RatingBoardJsonTests
    {
        private const int Mine = 1840;

        /// <summary>The player's own row in the top, at its first place.</summary>
        private static readonly string Own = Row(Mine, 1, isYou: true);

        [Fact]
        public void An_answer_in_the_top_reads_back_as_the_module_wrote_it()
        {
            RatingBoardAnswer answer = Loaded(GetRatingBoardAnswer.InTop(Mine, false, new[]
            {
                Answered(Badges.Of(7, 9), 2214, 1),
                Answered(Badges.Of(0, 65535, PlayerSign.Moon), Mine, 2, isYou: true),
                Answered(Badges.Of(12, 345), Mine, 2),
                Answered(Badges.Of(4, 4), 1502, 4),
            }));

            Assert.Equal((Mine, false), (answer.Rating, answer.IsProvisional));
            Assert.IsType<RatingBoardStanding.InTop>(answer.Standing);
            Assert.Equal(
                new[]
                {
                    (Badges.Of(7, 9), 2214, 1, false), (Badges.Of(0, 65535, PlayerSign.Moon), Mine, 2, true), (Badges.Of(12, 345), Mine, 2, false),
                    (Badges.Of(4, 4), 1502, 4, false),
                },
                answer.Top.Select(row => (row.Badge, row.Rating, Some(row.Place).Value, row.IsYou)));
        }

        [Fact]
        public void An_answer_below_the_top_reads_back_with_the_rows_around_the_player_s_own()
        {
            RatingBoardAnswer answer = Loaded(GetRatingBoardAnswer.Below(
                Mine,
                false,
                new[] { Answered(Badges.Of(7, 9), 2214, 1), Answered(Badges.Of(8, 8), 1900, 2) },
                new[]
                {
                    Answered(Badges.Of(8, 8), 1900, 2),
                    Answered(Badges.Of(5, 5), 1850, null),
                    Answered(Badges.Of(0, 65535), Mine, null, isYou: true),
                    Answered(Badges.Of(6, 6), Mine, null),
                }));

            RatingBoardStanding.Below below = Assert.IsType<RatingBoardStanding.Below>(answer.Standing);
            Assert.Equal(2, answer.Top.Count);
            Assert.Equal(
                new[] { (1900, Option.Some(new LeaguePlace(2)), false), (1850, NoPlace, false), (Mine, NoPlace, true), (Mine, NoPlace, false) },
                below.Around.Select(row => (row.Rating, row.Place, row.IsYou)));
        }

        [Fact]
        public void Unsettled_and_inactive_answers_read_back_with_the_top_and_the_player_s_rating()
        {
            RatingBoardAnswer unsettled = Loaded(GetRatingBoardAnswer.Unsettled(1500, true, Array.Empty<RatingRowAnswer>()));
            RatingBoardAnswer inactive = Loaded(GetRatingBoardAnswer.Inactive(Mine, false, new[] { Answered(Badges.Of(7, 9), 2214, 1) }));

            Assert.IsType<RatingBoardStanding.Unsettled>(unsettled.Standing);
            Assert.Equal((1500, true, 0), (unsettled.Rating, unsettled.IsProvisional, unsettled.Top.Count));
            Assert.IsType<RatingBoardStanding.Inactive>(inactive.Standing);
            Assert.Equal((Mine, false, 2214), (inactive.Rating, inactive.IsProvisional, Assert.Single(inactive.Top).Rating));
        }

        /// <summary>Replies out of the contract, each with the path of its one fault.</summary>
        public static TheoryData<string, string> Faults() => new()
        {
            { "{\"provisional\":true,\"standing\":\"unsettled\",\"top\":[]}", "$.output.rating" },
            { "{\"rating\":1500.5,\"provisional\":true,\"standing\":\"unsettled\",\"top\":[]}", "$" },
            { "{\"rating\":-1,\"provisional\":true,\"standing\":\"unsettled\",\"top\":[]}", "$.output.rating" },
            { "{\"rating\":1500,\"standing\":\"unsettled\",\"top\":[]}", "$.output.provisional" },
            { "{\"rating\":1500,\"provisional\":1,\"standing\":\"unsettled\",\"top\":[]}", "$.output.provisional" },
            { "{\"rating\":1500,\"provisional\":true,\"top\":[]}", "$.output.standing" },
            { "{\"rating\":1500,\"provisional\":true,\"standing\":\"middle\",\"top\":[]}", "$.output.standing" },
            { "{\"rating\":1500,\"provisional\":true,\"standing\":\"unsettled\"}", "$.output.top" },
            { "{\"rating\":1500,\"provisional\":true,\"standing\":\"unsettled\",\"top\":{}}", "$.output.top" },
            { "{\"rating\":1500,\"provisional\":true,\"standing\":\"unsettled\",\"top\":[],\"more\":1}", "$.output.more" },
            { "{\"rating\":1500,\"provisional\":true,\"standing\":\"unsettled\",\"top\":[],\"around\":[]}", "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }), "$.output.around" },
            { Board("top", Array.Empty<string>()), "$.output.top" },
            { Board("top", new[] { Row(1900, 1) }), "$.output.top" },
            { Board("top", new[] { Row(1841, 1, isYou: true) }), "$.output.top" },
            { Board("top", new[] { Own, Own }), "$.output.top" },
            { Board("inactive", new[] { Own }), "$.output.top" },
            { Board("top", new[] { Own, Row(1900, 1) }), "$.output.top" },
            { Board("top", new[] { Row(Mine, 2, isYou: true), Row(1900, 1) }), "$.output.top" },
            { Board("top", new[] { Row(1900, 1), Row(Mine, 3, isYou: true) }), "$.output.top" },
            { Board("top", new[] { Row(Mine, null, isYou: true) }), "$.output.top" },
            { Board("unsettled", Enumerable.Repeat(Row(1900, 1), 101)), "$.output.top" },
            { Board("top", new[] { Own.Replace("[1,2]", "[1,2,3]", StringComparison.Ordinal) }), "$.output.top[0].name" },
            { Board("top", new[] { Own.Replace("[1,2]", "[1,65536]", StringComparison.Ordinal) }), "$.output.top[0].name[1]" },
            { Board("top", new[] { Own.Replace("[1,2]", "[1,2],\"sign\":\"dog\"", StringComparison.Ordinal) }), "$.output.top[0].sign" },
            { Board("top", new[] { Own.Replace("[1,2]", "[1,2],\"sign\":\"none\"", StringComparison.Ordinal) }), "$.output.top[0].sign" },
            { Board("top", new[] { Own.Replace("\"you\":true", "\"you\":false", StringComparison.Ordinal) }), "$.output.top[0].you" },
            { Board("top", new[] { Own.Replace("\"place\":1", "\"place\":0", StringComparison.Ordinal) }), "$.output.top[0].place" },
            { Board("top", new[] { Own.Replace("\"rating\":1840,", string.Empty, StringComparison.Ordinal) }), "$.output.top[0].rating" },
            { Board("top", new[] { Own.Replace("\"you\"", "\"player\":\"p\",\"you\"", StringComparison.Ordinal) }), "$.output.top[0].player" },
            { Board("below", new[] { Own }, new[] { Row(Mine, 1, isYou: true) }), "$.output.top" },
            { Board("below", new[] { Row(1900, 1) }, Array.Empty<string>()), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, new[] { Row(1850, null), Row(1830, null) }), "$.output.around" },
            { Board("below", Array.Empty<string>(), new[] { Row(Mine, null, isYou: true) }), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, new[] { Row(1839, null, isYou: true) }), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, new[] { Row(Mine, null, isYou: true), Row(Mine, null, isYou: true) }), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, new[] { Row(Mine, null, isYou: true), Row(1850, null) }), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, new[] { Row(Mine, null), Row(Mine, null, isYou: true) }), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, Enumerable.Repeat(Row(1850, null), 6).Append(Row(Mine, null, isYou: true))), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, Enumerable.Repeat(Row(1800, null), 6).Prepend(Row(Mine, null, isYou: true))), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, new[] { Row(1900, null), Row(Mine, null, isYou: true) }), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, new[] { Row(1850, 2), Row(Mine, null, isYou: true) }), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, new[] { Row(1900, 2), Row(Mine, null, isYou: true) }), "$.output.around" },
            { Board("below", new[] { Row(1900, 1) }, new[] { Row(1850, 0), Row(Mine, null, isYou: true) }), "$.output.around[0].place" },
        };

        [Theory]
        [MemberData(nameof(Faults))]
        public void A_GetRatingBoard_reply_out_of_the_contract_is_invalid_at_the_path_of_its_fault(string answer, string path)
        {
            FileLoadResult<RatingBoardAnswer>.Invalid invalid =
                Assert.IsType<FileLoadResult<RatingBoardAnswer>.Invalid>(RatingBoardJson.ReadBoard("{\"output\":" + answer + "}"));

            Assert.Equal(new[] { path }, invalid.Problems.Select(problem => problem.Path));
        }

        [Fact]
        public void The_board_s_full_top_and_five_rows_on_each_side_of_the_player_s_read()
        {
            IEnumerable<string> top = Enumerable.Range(1, DuelRules.BoardTop).Select(place => Row(2101 - place, place));
            IEnumerable<string> around = Enumerable.Range(1841, 5).Reverse().Select(rating => Row(rating, null))
                .Append(Row(Mine, null, isYou: true))
                .Concat(Enumerable.Range(1836, 5).Reverse().Select(rating => Row(rating, null)));

            RatingBoardAnswer answer = Loaded("{\"output\":" + Board("below", top, around) + "}");

            Assert.Equal((100, 11), (answer.Top.Count, Assert.IsType<RatingBoardStanding.Below>(answer.Standing).Around.Count));
        }

        private static Option<LeaguePlace> NoPlace => Option.None<LeaguePlace>();

        /// <summary>The answer of a player rated <see cref="Mine"/> who stands so.</summary>
        private static string Board(string standing, IEnumerable<string> top, IEnumerable<string>? around = null) =>
            "{\"rating\":1840,\"provisional\":false,\"standing\":\"" + standing + "\",\"top\":[" + string.Join(",", top) + "]"
            + (around is null ? string.Empty : ",\"around\":[" + string.Join(",", around) + "]") + "}";

        private static string Row(int rating, int? place, bool isYou = false) =>
            "{\"name\":[1,2],\"rating\":" + rating.ToString(CultureInfo.InvariantCulture)
            + (place is int known ? ",\"place\":" + known.ToString(CultureInfo.InvariantCulture) : string.Empty) + (isYou ? ",\"you\":true" : string.Empty) + "}";

        private static RatingRowAnswer Answered(PlayerBadge badge, int rating, int? place, bool isYou = false) => RatingRowAnswer.Of(
            new BoardRow(badge, rating, DateTimeOffset.UnixEpoch), place is int known ? Option.Some(new LeaguePlace(known)) : NoPlace, isYou);

        private static RatingBoardAnswer Loaded(GetRatingBoardAnswer answer) => Loaded("{\"output\":" + JsonConvert.SerializeObject(answer) + "}");

        private static RatingBoardAnswer Loaded(string reply) =>
            RatingBoardJson.ReadBoard(reply) switch
            {
                FileLoadResult<RatingBoardAnswer>.Loaded loaded => loaded.Value,
                FileLoadResult<RatingBoardAnswer>.Invalid invalid => throw new XunitException(
                    reply + " does not read: " + string.Join("; ", invalid.Problems.Select(problem => problem.Path + " " + problem.Message))),
                var other => throw new XunitException(reply + " reads as " + other.GetType().Name + "."),
            };

        private static T Some<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new XunitException("There is no value.");
    }
}
