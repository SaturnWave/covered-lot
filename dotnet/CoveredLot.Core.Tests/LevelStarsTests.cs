using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The stars of each level won (P12 item 5's win screen): none at first; a win gives its level its one to three
    /// stars, and a later win keeps the most of the level's wins; the highest level won counts them, and the first level
    /// not won is the one the owner's home screen plays next (Q179), and the total counts the stars of every level, as
    /// the home's CAMPAIGN ticket shows them (Q180). Two are equal by
    /// the stars they hold, and hash alike, however many levels are won. How the save writes and reads them,
    /// TestSaveTests.
    /// </summary>
    public sealed class LevelStarsTests
    {
        private static readonly LevelNumber Two = new(2);
        private static readonly LevelNumber Five = new(5);

        [Fact]
        public void No_level_is_won_at_first()
        {
            Assert.False(LevelStars.None.HighestWon.HasValue);
            Assert.False(LevelStars.None.Of(new LevelNumber(1)).HasValue);
        }

        [Fact]
        public void The_first_level_not_won_is_the_first_gap_or_the_one_after_the_highest_won_and_none_once_all_are()
        {
            LevelStars won = LevelStars.None.Won(new LevelNumber(1), StarRating.Three).Won(Two, StarRating.One).Won(new LevelNumber(4), StarRating.Two);
            LevelStars upToFour = won.Won(new LevelNumber(3), StarRating.One);

            Assert.Equal(Option.Some(new LevelNumber(1)), LevelStars.None.FirstNotWon(91));
            Assert.Equal(Option.Some(new LevelNumber(3)), won.FirstNotWon(91));
            Assert.Equal(Option.Some(Five), upToFour.FirstNotWon(91));
            Assert.False(upToFour.FirstNotWon(4).HasValue);
            Assert.False(LevelStars.None.FirstNotWon(0).HasValue);
        }

        [Fact]
        public void A_win_gives_its_level_its_stars_and_a_later_win_keeps_the_most()
        {
            LevelStars won = LevelStars.None.Won(Five, StarRating.Two);
            LevelStars fewer = won.Won(Five, StarRating.One);
            LevelStars more = won.Won(Five, StarRating.Three);

            Assert.Equal(Option.Some(StarRating.Two), won.Of(Five));
            Assert.False(won.Of(Two).HasValue);
            Assert.Equal(Option.Some(Five), won.HighestWon);
            Assert.Equal(Option.Some(StarRating.Two), fewer.Of(Five));
            Assert.Equal(Option.Some(StarRating.Three), more.Of(Five));
            Assert.False(won.Of(new LevelNumber(6)).HasValue);
        }

        [Fact]
        public void The_total_counts_the_stars_every_level_keeps()
        {
            LevelStars won = LevelStars.None.Won(new LevelNumber(1), StarRating.Two).Won(Two, StarRating.One).Won(Five, StarRating.Three);

            Assert.Equal(0, LevelStars.None.Total);
            Assert.Equal(6, won.Total);
            Assert.Equal(6, won.Won(Five, StarRating.One).Total);
            Assert.Equal(7, won.Won(Two, StarRating.Two).Total);
        }

        [Fact]
        public void The_levels_are_counted_by_the_stars_they_keep()
        {
            LevelStars won = LevelStars.None.Won(new LevelNumber(1), StarRating.Three).Won(Two, StarRating.One).Won(Five, StarRating.One).Won(new LevelNumber(6), StarRating.Three);
            LevelStars better = won.Won(Five, StarRating.Two);

            Assert.Equal((0, 0, 0), CountsOf(LevelStars.None));
            Assert.Equal((2, 0, 2), CountsOf(won));
            Assert.Equal((1, 1, 2), CountsOf(better));
        }

        [Fact]
        public void Level_1_won_alone_is_the_highest_won()
        {
            LevelStars first = LevelStars.None.Won(new LevelNumber(1), StarRating.Two);

            Assert.Equal(Option.Some(new LevelNumber(1)), first.HighestWon);
        }

        [Fact]
        public void A_lower_level_won_later_leaves_the_highest_as_it_was()
        {
            LevelStars stars = LevelStars.None.Won(Five, StarRating.One).Won(Two, StarRating.Three);

            Assert.Equal(Option.Some(Five), stars.HighestWon);
            Assert.Equal(Option.Some(StarRating.Three), stars.Of(Two));
            Assert.Equal(Option.Some(StarRating.One), stars.Of(Five));
        }

        [Fact]
        public void Stars_are_equal_by_the_stars_they_hold()
        {
            LevelStars one = LevelStars.None.Won(Two, StarRating.Two);

            Assert.Equal(one, LevelStars.None.Won(Two, StarRating.One).Won(Two, StarRating.Two));
            Assert.Equal(one.GetHashCode(), LevelStars.None.Won(Two, StarRating.Two).GetHashCode());
            Assert.NotEqual(one, LevelStars.None.Won(Two, StarRating.Three));
            Assert.NotEqual(one, LevelStars.None.Won(Five, StarRating.Two));
            Assert.NotEqual(one, LevelStars.None);
        }

        [Fact]
        public void A_win_earns_one_to_three_stars_and_no_other_rating()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelStars.None.Won(Two, (StarRating)0));
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelStars.None.Won(Two, (StarRating)4));
        }

        [Fact]
        public void The_stars_of_many_levels_hash_with_no_overflow_and_alike_when_equal()
        {
            LevelStars every = LevelStars.None;
            LevelStars again = LevelStars.None;
            for (int level = 1; level <= 100; level++)
            {
                every = every.Won(new LevelNumber(level), StarRating.Three);
                again = again.Won(new LevelNumber(level), StarRating.Three);
            }

            Assert.Equal(every, again);
            Assert.Equal(every.GetHashCode(), again.GetHashCode());
        }

        /// <summary>How many levels keep one, two and three stars.</summary>
        private static (int One, int Two, int Three) CountsOf(LevelStars stars) =>
            (stars.CountOf(StarRating.One), stars.CountOf(StarRating.Two), stars.CountOf(StarRating.Three));
    }
}
