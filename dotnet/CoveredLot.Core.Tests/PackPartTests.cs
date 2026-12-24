using System;
using CoveredLot.Core.Catalogue;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>A pack's parts: 25 levels each by their numbers, counted from 0, the last part with what is left.</summary>
    public sealed class PackPartTests
    {
        [Theory]
        [InlineData(1, 0, 0)]
        [InlineData(25, 0, 24)]
        [InlineData(26, 1, 0)]
        [InlineData(1083, 43, 7)]
        public void A_level_is_at_its_place_in_its_part(int level, int part, int place)
        {
            var number = new LevelNumber(level);

            Assert.Equal(new PackPart(part), PackPart.Of(number));
            Assert.True(PackPart.Of(number) == new PackPart(part));
            Assert.True(PackPart.Of(number) != new PackPart(part + 1));
            Assert.Equal(place, PackPart.PlaceOf(number));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(25, 1)]
        [InlineData(26, 2)]
        [InlineData(1083, 44)]
        public void A_pack_has_a_part_for_each_25_levels_and_one_for_the_rest(int levels, int parts)
        {
            Assert.Equal(parts, PackPart.CountFor(levels));
        }

        [Theory]
        [InlineData(0, "00")]
        [InlineData(9, "09")]
        [InlineData(43, "43")]
        [InlineData(100, "100")]
        public void A_part_s_files_carry_its_number_in_two_digits_or_more(int part, string name)
        {
            Assert.Equal(name, new PackPart(part).ToString());
        }

        [Fact]
        public void No_part_comes_before_the_first()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PackPart(-1));
        }
    }
}
