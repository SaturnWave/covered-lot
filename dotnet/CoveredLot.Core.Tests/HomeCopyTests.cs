using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>The words design C's home adds (Q180): the line under PLAY and the CAMPAIGN ticket's stars, with culture-free numbers.</summary>
    public sealed class HomeCopyTests
    {
        [Fact]
        public void The_line_under_PLAY_names_the_next_level()
        {
            Assert.Equal("LEVEL 1", Copy.PlayLine(new LevelNumber(1)));
            Assert.Equal("LEVEL 7", Copy.PlayLine(new LevelNumber(7)));
            Assert.Equal("LEVEL 1234", Copy.PlayLine(new LevelNumber(1234)));
        }

        [Fact]
        public void The_ticket_counts_the_stars_of_every_level_won()
        {
            LevelStars won = LevelStars.None.Won(new LevelNumber(1), StarRating.Two).Won(new LevelNumber(3), StarRating.Three);

            Assert.Equal("0", Copy.StarsWonText(LevelStars.None));
            Assert.Equal("5", Copy.StarsWonText(won));
        }
    }
}
