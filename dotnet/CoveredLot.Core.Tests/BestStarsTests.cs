using System;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Records;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The best stars the module keeps for a player (Q171): none at first; a level's best only rises, and its total is the
    /// stars of every level's best added up; the stored text lists the levels in ordinal order whatever the order of the
    /// wins, and reads back to the same bests; and a stored value of another shape does not read.
    /// </summary>
    public sealed class BestStarsTests
    {
        private static readonly LevelId First = Id("greybox-jam-1-a-0000");
        private static readonly LevelId Second = Id("greybox-jam-1-b-0003");

        [Fact]
        public void A_player_with_no_win_has_no_best_and_a_total_of_none()
        {
            Assert.Equal(0, BestStars.None.Total);
            Assert.Equal(Option.None<StarRating>(), BestStars.None.For(First));
            Assert.Equal("{\"levels\":{}}", Text(BestStars.None));
        }

        [Fact]
        public void A_level_s_best_only_rises_and_the_total_adds_every_level_s_best()
        {
            BestStars best = BestStars.None.With(First, StarRating.Two).With(First, StarRating.One).With(Second, StarRating.One);

            Assert.Equal(Option.Some(StarRating.Two), best.For(First));
            Assert.Equal(3, best.Total);
            Assert.False(best.Improves(First, StarRating.Two));
            Assert.True(best.Improves(First, StarRating.Three));
            Assert.Same(best, best.With(First, StarRating.One));
            Assert.Equal(Option.Some(StarRating.Three), best.With(First, StarRating.Three).For(First));
            Assert.Equal(4, best.With(First, StarRating.Three).Total);
        }

        [Fact]
        public void The_stored_text_lists_the_levels_in_ordinal_order_whatever_the_order_of_the_wins()
        {
            BestStars firstWonFirst = BestStars.None.With(First, StarRating.Three).With(Second, StarRating.One);
            BestStars secondWonFirst = BestStars.None.With(Second, StarRating.One).With(First, StarRating.Three);

            Assert.Equal("{\"levels\":{\"greybox-jam-1-a-0000\":3,\"greybox-jam-1-b-0003\":1}}", Text(firstWonFirst));
            Assert.Equal(Text(firstWonFirst), Text(secondWonFirst));
        }

        [Fact]
        public void The_stored_text_reads_back_to_the_same_bests()
        {
            BestStars best = BestStars.None.With(First, StarRating.Two).With(Second, StarRating.Three);

            BestStars read = BestStars.FromJson(JToken.Parse(Text(best)));

            Assert.Equal(Text(best), Text(read));
            Assert.Equal(5, read.Total);
        }

        [Theory]
        [InlineData("[]")]
        [InlineData("3")]
        [InlineData("{}")]
        [InlineData("{\"levels\":[]}")]
        [InlineData("{\"levels\":{},\"total\":0}")]
        [InlineData("{\"levels\":{\"Not A Level\":3}}")]
        [InlineData("{\"levels\":{\"greybox-jam-1-a-0000\":0}}")]
        [InlineData("{\"levels\":{\"greybox-jam-1-a-0000\":4}}")]
        [InlineData("{\"levels\":{\"greybox-jam-1-a-0000\":2.5}}")]
        [InlineData("{\"levels\":{\"greybox-jam-1-a-0000\":\"3\"}}")]
        [InlineData("{\"levels\":{\"greybox-jam-1-a-0000\":null}}")]
        public void A_stored_value_of_another_shape_does_not_read(string stored)
        {
            Assert.Throws<FormatException>(() => BestStars.FromJson(JToken.Parse(stored)));
        }

        private static string Text(BestStars best) => best.ToJson().ToString(Formatting.None);

        private static LevelId Id(string text) => LevelId.Parse(text).TryGet(out LevelId id) ? id : throw new XunitException(text + " is no level id.");
    }
}
