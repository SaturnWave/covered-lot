using System.IO;
using CoveredLot.Core.Accounts;
using CoveredLotCloud.Players;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The search for the account that a player's code belongs to (Q115, docs/online-data.md), in the ids that
    /// tools/cloud-delete-player.sh lists a line each: the first one with the code, and none when none of them has it.
    /// </summary>
    public sealed class PlayerFinderTests
    {
        [Theory]
        [InlineData("a\nplayer-of-the-test\nanother-player-of-the-test\n")]
        [InlineData("a\r\nplayer-of-the-test\r\n")]
        [InlineData("player-of-the-test")]
        public void The_id_with_the_code_is_found_among_the_lines(string ids)
        {
            Assert.Equal(Option.Some("player-of-the-test"), PlayerFinder.Find(PlayerCode.Of("player-of-the-test"), new StringReader(ids)));
        }

        [Theory]
        [InlineData("a\nanother-player-of-the-test\n")]
        [InlineData("\n")]
        [InlineData("")]
        public void Nobody_is_found_when_no_line_has_the_code(string ids)
        {
            Assert.Equal(Option.None<string>(), PlayerFinder.Find(PlayerCode.Of("player-of-the-test"), new StringReader(ids)));
        }
    }
}
