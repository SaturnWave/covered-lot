using CoveredLot.Core.Accounts;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>What Google knows the game by in Google Play Games (PlayGamesIds): this repository holds no account's.</summary>
    public sealed class PlayGamesIdsTests
    {
        [Fact]
        public void A_build_that_was_given_none_has_none()
        {
            Assert.Null(PlayGamesIds.OfThisBuild);
        }
    }
}
