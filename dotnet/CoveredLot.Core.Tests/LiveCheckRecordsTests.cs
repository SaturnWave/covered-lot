using CoveredLot.Core.Online;
using CoveredLotCloud;
using CoveredLotCloud.Check;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The live check's records and player (Q171), offline: the module's own check accepts the win with three stars and
    /// refuses each copy with the refusal the live check expects from the server; the test player's text shows its id cut
    /// short and never its token; and an answer that names the player in full shows the id cut short.
    /// </summary>
    public sealed class LiveCheckRecordsTests
    {
        [Fact]
        public void The_module_accepts_the_live_check_s_win_and_refuses_each_copy_as_the_server_must()
        {
            TestRecords records = TestRecords.OfLevelOne(new EmbeddedLevelTexts());
            var check = new WinCheck(ServerLevels.Load(new EmbeddedLevelTexts()));

            WinVerdict.Accepted won = Assert.IsType<WinVerdict.Accepted>(check.Judge(records.Won));
            Assert.Equal(records.Level, won.Level);
            Assert.Equal(CoveredLot.Core.Session.StarRating.Three, won.Stars);
            Assert.Equal(new WinVerdict.Refused(Refusal.NotWon), check.Judge(records.Lost));
            Assert.Equal(new WinVerdict.Refused(Refusal.NotWon), check.Judge(records.CutShort));
            Assert.Equal(new WinVerdict.Refused(Refusal.UnknownLevel), check.Judge(records.UnlistedLevel));
            Assert.Equal(new WinVerdict.Refused(Refusal.UnknownLevel), check.Judge(records.ChangedFingerprint));
        }

        [Fact]
        public void The_test_player_s_text_shows_its_id_cut_short_and_never_a_token()
        {
            var player = new TestPlayer("abcdefghijkl", "the-token", "the-session");

            Assert.Equal("test player abcd...", player.ToString());
            Assert.DoesNotContain("the-token", player.ToString(), System.StringComparison.Ordinal);
            Assert.DoesNotContain("the-session", player.ToString(), System.StringComparison.Ordinal);
            Assert.DoesNotContain("efgh", player.ToString(), System.StringComparison.Ordinal);
        }

        [Fact]
        public void An_answer_that_names_the_test_player_in_full_shows_its_id_cut_short()
        {
            var player = new TestPlayer("abcdefghijkl", "the-token", "the-session");

            Assert.Equal("200 {\"playerId\":\"abcd...\",\"score\":99}", player.Mask("200 {\"playerId\":\"abcdefghijkl\",\"score\":99}"));
        }
    }
}
