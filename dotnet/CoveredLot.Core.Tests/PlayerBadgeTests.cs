using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A player's badge (Q101, Q199): equal to another when both the name and the sign are, a name without a sign being
    /// another badge than the same name with any sign, the first of the set among them; and in words the name, then the sign.
    /// </summary>
    public sealed class PlayerBadgeTests
    {
        [Fact]
        public void Two_badges_are_equal_when_their_names_and_their_signs_are()
        {
            PlayerBadge plain = Badges.Of(12, 345);
            PlayerBadge snail = Badges.Of(12, 345, PlayerSign.Snail);

            Assert.True(snail == Badges.Of(12, 345, PlayerSign.Snail));
            Assert.Equal(snail.GetHashCode(), Badges.Of(12, 345, PlayerSign.Snail).GetHashCode());
            Assert.True(plain == PlayerBadge.Plain(new LeagueName(12, 345)));
            Assert.True(snail != plain);
            Assert.True(snail != Badges.Of(12, 345, PlayerSign.Heart));
            Assert.True(snail != Badges.Of(345, 12, PlayerSign.Snail));
            Assert.True(plain != Badges.Of(12, 345, PlayerSign.Thumb));
            Assert.False(plain.Sign.HasValue);
        }

        [Fact]
        public void A_badge_in_words_is_its_name_and_its_sign_when_one_stands_there()
        {
            Assert.Equal("12 345", Badges.Of(12, 345).ToString());
            Assert.Equal("12 345 snail", Badges.Of(12, 345, PlayerSign.Snail).ToString());
        }
    }
}
