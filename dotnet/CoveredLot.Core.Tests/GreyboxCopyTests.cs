using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>The greybox's own words (P12): the home screen's line and the owner's pack button, with culture-free numbers.</summary>
    public sealed class GreyboxCopyTests
    {
        [Fact]
        public void The_home_line_names_the_next_level_of_the_form_s_levels()
        {
            Assert.Equal("Level 1 of 91", Copy.HomeLine(new LevelNumber(1), 91));
            Assert.Equal("Level 12 of 91", Copy.HomeLine(new LevelNumber(12), 91));
            Assert.Equal("Level 1234 of 5678", Copy.HomeLine(new LevelNumber(1234), 5678));
        }

        [Fact]
        public void The_pack_button_names_the_pack_played_now()
        {
            Assert.Equal(new[] { "Form: A", "Form: B", "Campaign" }, ShippedPacks.All.Select(Copy.PackButton));
            Assert.Throws<ArgumentOutOfRangeException>(() => Copy.PackButton((ShippedPack)3));
        }
    }
}
