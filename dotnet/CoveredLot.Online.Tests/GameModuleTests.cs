using System.Collections.Generic;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Online.Tests
{
    /// <summary>
    /// The one of the game's two modules that a phone calls (docs/live-server.md), over servers that have this one alone: the
    /// player whose first step online makes their account calls it, and so does one whom CONNECT signs in, whose player is the
    /// one of every later call.
    /// </summary>
    public sealed class GameModuleTests
    {
        private readonly List<bool> _answers = new();

        [Theory]
        [InlineData(GameModule.Tests)]
        [InlineData(GameModule.Players)]
        public void The_first_step_online_makes_the_account_and_calls_the_module_of_this_phone_s_build(GameModule module)
        {
            PhoneAccounts accounts = PhoneThatCalls(module);

            CallTheModule(accounts);

            Assert.True(Assert.Single(_answers));
        }

        [Theory]
        [InlineData(true, GameModule.Tests)]
        [InlineData(true, GameModule.Players)]
        [InlineData(false, GameModule.Tests)]
        [InlineData(false, GameModule.Players)]
        public void Once_linked_with_Google_Play_Games_a_player_s_calls_go_to_the_module_of_this_phone_s_build(bool hadAnAccount, GameModule module)
        {
            PhoneAccounts accounts = PhoneThatCalls(module);
            if (hadAnAccount)
            {
                _ = accounts.PlayOnline();
            }

            var links = new List<LinkAnswer>();
            accounts.SignIn(code => new CloudLink(accounts.Installation).Link(
                code.TryGet(out PlayGamesCode? given) ? given : throw new XunitException("Google gave no code."), links.Add));
            CallTheModule(accounts);

            Assert.Equal(LinkAnswer.Linked, Assert.Single(links));
            Assert.True(Assert.Single(_answers));
        }

        /// <summary>A phone without an account, whose game has started.</summary>
        private static PhoneAccounts PhoneThatCalls(GameModule module)
        {
            var cloud = new MemoryProgressCloud();
            var accounts = new PhoneAccounts(new MemoryPlayers(), cloud, "google-1", module);
            _ = new CampaignPhone(cloud, accounts, () => new UtcInstant(1_798_027_200), "1", CampaignPhone.SaveOf("323", 700));
            return accounts;
        }

        private void CallTheModule(PhoneAccounts accounts) =>
            new CloudProgress(accounts.Installation).GetProgress(answer => _answers.Add(answer.HasValue));
    }
}
