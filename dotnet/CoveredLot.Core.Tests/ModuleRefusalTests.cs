using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>When the game takes Cloud Code's refusal of a call for the end of its version (docs/server-versions.md), and how long it holds to that.</summary>
    public sealed class ModuleRefusalTests
    {
        [Theory]
        [InlineData(404, "{\"status\":404,\"title\":\"Not Found\",\"code\":9029,\"details\":[]}")]
        [InlineData(404, "{\"code\":9020}")]
        public void A_function_or_a_module_that_is_no_more_tells_that_the_game_is_too_old(int status, string body) =>
            Assert.True(ModuleRefusal.SaysTooOld(status, body));

        [Theory]
        [InlineData(404, "{\"status\":404,\"title\":\"Not Found\",\"code\":9030}")]
        [InlineData(404, "{\"status\":404,\"title\":\"Not Found\"}")]
        [InlineData(404, "{\"code\":\"9029\"}")]
        [InlineData(404, "{\"error\":{\"code\":9029}}")]
        [InlineData(404, "[9029]")]
        [InlineData(404, "<html>404</html>")]
        [InlineData(404, "")]
        [InlineData(403, "{\"status\":403,\"code\":56}")]
        [InlineData(500, "{\"status\":500,\"code\":9029}")]
        [InlineData(200, "{\"output\":{},\"code\":9029}")]
        public void Any_other_answer_tells_nothing_of_the_game_s_age(int status, string body) => Assert.False(ModuleRefusal.SaysTooOld(status, body));

        [Fact]
        public void The_player_needs_an_update_once_the_servers_have_moved_on()
        {
            var update = new UpdateDesk();
            Navigator game = SamplePlayers.Over(TestSave.Of(new TestPlayer.StorePlayer(), new LevelNumber(34)), Desks.None.With(update));
            bool before = game.NeedsUpdate;

            update.GameIsTooOld();

            Assert.Equal((false, true), (before, game.NeedsUpdate));
        }

        [Fact]
        public void A_game_without_servers_needs_no_update() =>
            Assert.False(SamplePlayers.Over(TestSave.Of(new TestPlayer.StorePlayer(), new LevelNumber(34)), Desks.None).NeedsUpdate);
    }
}
