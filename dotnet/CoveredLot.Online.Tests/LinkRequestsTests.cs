using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Tests;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient;
using Xunit;

namespace CoveredLot.Online.Tests
{
    /// <summary>
    /// The link of the player's account with their Google Play Games, request by request (CloudLink, docs/play-games.md). What
    /// Unity's pages leave open does not matter to it: whatever the service says of a link that is there already, and whichever
    /// request or answer gets lost, the next press goes on and comes to the same. NavigatorConnectTests, which this project
    /// compiles in too, has the rest of the link's story, with a service that takes such a link for one with another account.
    /// </summary>
    public sealed class LinkRequestsTests : IDisposable
    {
        private readonly MemoryPlayers _players = new();
        private readonly MemoryProgressCloud _cloud = new();

        [Theory]
        [InlineData((int)LinkedAgain.LimitExceeded, NavigatorConnectTests.Mishap.CallLost)]
        [InlineData((int)LinkedAgain.LimitExceeded, NavigatorConnectTests.Mishap.AnswerLost)]
        [InlineData((int)LinkedAgain.LimitExceeded, NavigatorConnectTests.Mishap.GameStopped)]
        [InlineData((int)LinkedAgain.Done, NavigatorConnectTests.Mishap.CallLost)]
        [InlineData((int)LinkedAgain.Done, NavigatorConnectTests.Mishap.AnswerLost)]
        [InlineData((int)LinkedAgain.Done, NavigatorConnectTests.Mishap.GameStopped)]
        public void Whatever_the_service_says_and_whichever_request_goes_wrong_it_comes_to_the_same(int says, NavigatorConnectTests.Mishap mishap)
        {
            UnityServers.SaysOfALinkThatIsThere = (LinkedAgain)says;
            foreach ((bool isNamedThere, bool isNamedHere) in new[] { (false, true), (true, false) })
            {
                (int requests, string smoothly) = NavigatorConnectTests.PlayedThrough(mishap, wrongCall: 0, isNamedThere, isNamedHere);

                string[] others = Enumerable.Range(1, requests)
                    .Select(wrong => (Wrong: wrong, NavigatorConnectTests.PlayedThrough(mishap, wrong, isNamedThere, isNamedHere).End))
                    .Where(played => played.End != smoothly)
                    .Select(played => "request " + SampleCopies.Number(played.Wrong) + ": " + played.End)
                    .ToArray();

                Assert.InRange(requests, 9, 12);
                Assert.True(others.Length == 0, "Named there: " + isNamedThere + ", here: " + isNamedHere + ".\n" + string.Join("\n", others) + "\ninstead of " + smoothly);
            }
        }

        [Theory]
        [InlineData((int)LinkedAgain.AlreadyLinked)]
        [InlineData((int)LinkedAgain.LimitExceeded)]
        [InlineData((int)LinkedAgain.Done)]
        public void A_link_whose_answer_got_lost_is_found_again_and_the_log_tells_no_code(int says)
        {
            UnityServers.SaysOfALinkThatIsThere = (LinkedAgain)says;
            (CampaignPhone phone, PhoneAccounts accounts) = Phone();
            _ = accounts.PlayOnline();

            Type[] ends = { EndOfOneWithoutItsAnswer(phone, accounts, PhoneAccounts.LinkCall), EndOfOne(phone) };

            Assert.Equal(new[] { typeof(ConnectEnd.NoAnswer), typeof(ConnectEnd.Connected) }, ends);
            Assert.Equal(new[] { "account-1" }, _players.Accounts);
            Assert.False(accounts.IsThere);
            Assert.Equal(new[] { "The account was not linked with Google Play Games: error 1." }, accounts.Unity.Log);
        }

        [Fact]
        public void An_account_that_was_made_for_the_link_without_the_phone_s_knowledge_is_found_again()
        {
            (CampaignPhone phone, PhoneAccounts accounts) = Phone();

            Type[] ends = { EndOfOneWithoutItsAnswer(phone, accounts, PhoneAccounts.LinkCall), EndOfOne(phone) };

            Assert.Equal(new[] { typeof(ConnectEnd.NoAnswer), typeof(ConnectEnd.Connected) }, ends);
            Assert.Equal(new[] { "account-1" }, _players.Accounts);
            Assert.Equal(Option.Some(PlayerCode.Of("account-1")), phone.Game.OnlineCode);
        }

        /// <summary>
        /// The phone's token still opens the account, so only the link itself fails; a sign-in then finds out that the account is
        /// no more, and the phone goes on with a new one.
        /// </summary>
        [Fact]
        public void An_account_that_was_deleted_elsewhere_while_the_game_ran_makes_way_for_a_new_one()
        {
            (CampaignPhone phone, PhoneAccounts accounts) = Phone();
            _players.Delete(accounts.PlayOnline());

            Type[] ends = { EndOfOne(phone), EndOfOne(phone) };

            Assert.Equal(new[] { typeof(ConnectEnd.NoAnswer), typeof(ConnectEnd.Connected) }, ends);
            Assert.Equal(new[] { "account-2" }, _players.Accounts);
            Assert.Equal((Option.Some("account-2"), Option.Some(PlayerCode.Of("account-2"))), (accounts.Here, phone.Game.OnlineCode));
        }

        /// <summary>The tests that run on this thread next find the service as they know it.</summary>
        public void Dispose() => UnityServers.SaysOfALinkThatIsThere = LinkedAgain.AlreadyLinked;

        private (CampaignPhone Phone, PhoneAccounts Accounts) Phone()
        {
            var accounts = new PhoneAccounts(_players, _cloud, "google-1");
            return (new CampaignPhone(_cloud, accounts, () => new UtcInstant(1_798_027_200), "1", CampaignPhone.SaveOf("323", 700)), accounts);
        }

        /// <summary>What a press comes to whose request of this name is done, but gets no answer.</summary>
        private static Type EndOfOneWithoutItsAnswer(CampaignPhone phone, PhoneAccounts accounts, string request)
        {
            accounts.Line.CallGoesOut = goesOut => accounts.Line.LosesAnswers = goesOut == request;
            Type end = EndOfOne(phone);
            accounts.Line.CallGoesOut = _ => { };
            accounts.Line.LosesAnswers = false;
            return end;
        }

        private static Type EndOfOne(CampaignPhone phone)
        {
            var ends = new List<ConnectEnd>();
            phone.Game.ConnectPlayGames(ends.Add);
            return Assert.Single(ends).GetType();
        }
    }
}
