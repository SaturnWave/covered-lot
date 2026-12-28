using CoveredLot.Core.Ads;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>What Google knows the game's ads by (GoogleAdIds): this repository holds Google's ids for trying ads out, and none of an account's.</summary>
    public sealed class GoogleAdIdsTests
    {
        /// <summary>The account whose app and ad units Google has for trying ads out (its page "Test ads").</summary>
        private const string ForTests = "ca-app-pub-3940256099942544";

        [Fact]
        public void A_build_that_was_given_none_has_Google_s_for_tests()
        {
            GoogleAdIds ids = GoogleAdIds.OfThisBuild;

            Assert.True(ids.AreForTests);
            Assert.Equal(ForTests + "~3347511713", ids.App);
            Assert.Equal(ForTests + "/1033173712", ids.BetweenLevels);
            Assert.Equal(ForTests + "/5224354917", ids.Rewarded);
        }
    }
}
