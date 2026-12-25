using System;
using System.Collections.Generic;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient;
using Xunit;

namespace CoveredLot.Online.Tests
{
    /// <summary>
    /// Who is signed in for the game's calls (Q114, InstallationPlayer), request by request. A step of the player's makes their
    /// account, on a phone that knows of none. No call that the game makes by itself does, none that only tells of something an
    /// account has, and none in place of an account that was deleted outside the game: the phone hears that this one is gone, as
    /// soon as the player comes to the game, and begins anew.
    /// </summary>
    public sealed class SignInTests
    {
        private readonly MemoryPlayers _players = new();
        private readonly PhoneAccounts _accounts;
        private readonly CampaignPhone _phone;

        public SignInTests()
        {
            var cloud = new MemoryProgressCloud();
            _accounts = new PhoneAccounts(_players, cloud, "google-1");
            _phone = new CampaignPhone(cloud, _accounts, () => new UtcInstant(1_798_027_200), "1", CampaignPhone.SaveOf("323", 700));
        }

        [Fact]
        public void A_call_that_a_step_of_the_player_s_asks_for_makes_their_account_once()
        {
            bool first = IsAnswered();
            bool second = IsAnswered();

            Assert.True(first && second);
            Assert.Equal(new[] { PhoneAccounts.MakeCall, PhoneAccounts.LookHereCall, PhoneAccounts.LookHereCall }, _accounts.Line.Calls);
            Assert.Equal(new[] { "account-1" }, _players.Accounts);
            Assert.Equal(Option.Some(PlayerCode.Of("account-1")), _phone.Game.OnlineCode);
        }

        [Fact]
        public void A_call_that_the_game_makes_by_itself_makes_none_and_has_no_answer()
        {
            bool isAnswered = true;

            _accounts.Game.Gate.Unasked(() => isAnswered = IsAnswered());

            Assert.False(isAnswered);
            Assert.Empty(_players.Accounts);
            Assert.Empty(_accounts.Line.Calls);
            Assert.Empty(_accounts.Unity.Log);
        }

        /// <summary>What is told is of an account: with none there is nothing left to tell, and nobody to tell it of.</summary>
        [Fact]
        public void What_only_tells_of_something_an_account_has_is_done_without_one()
        {
            var league = new CloudLeague(_accounts.Installation);
            var ends = new List<bool>();

            league.LeaveLeague(ends.Add);
            league.ChooseSign(Option.None<PlayerSign>(), ends.Add);

            Assert.Equal(new[] { true, true }, ends);
            Assert.Empty(_players.Accounts);
            Assert.Empty(_accounts.Line.Calls);
        }

        [Fact]
        public void In_place_of_an_account_deleted_outside_the_game_no_call_makes_another()
        {
            _players.Delete(_accounts.PlayOnline());
            StartAgainWithoutConnection();
            _phone.Game.ShowShop();

            bool isAnswered = IsAnswered();
            Option<PlayerCode> awayFromHome = _phone.Game.OnlineCode;
            bool isAnsweredAgain = IsAnswered();
            _phone.Game.LeaveShop();
            Option<PlayerCode> atHome = _phone.Game.OnlineCode;

            Assert.False(isAnswered || isAnsweredAgain);
            Assert.Empty(_players.Accounts);
            Assert.True(awayFromHome.HasValue);
            Assert.False(atHome.HasValue);
        }

        [Fact]
        public void Once_the_phone_has_begun_anew_the_player_s_next_step_makes_them_an_account()
        {
            _players.Delete(_accounts.PlayOnline());
            _phone.StartAgain();

            bool isAnswered = IsAnswered();

            Assert.True(isAnswered);
            Assert.Equal(new[] { "account-2" }, _players.Accounts);
            Assert.Equal(Option.Some(PlayerCode.Of("account-2")), _phone.Game.OnlineCode);
        }

        [Fact]
        public void A_start_of_the_game_signs_in_to_the_account_there_is_and_coming_back_to_it_asks_nothing_more()
        {
            _ = _accounts.PlayOnline();
            _phone.StartAgain();
            string[] atTheStart = _accounts.Line.Calls.ToArray();

            _phone.Game.GoesToTheBackground();
            _phone.Game.ComesToTheFront();

            Assert.Equal(new[] { PhoneAccounts.SignInAgainCall }, atTheStart);
            Assert.Equal(atTheStart, _accounts.Line.Calls);
            Assert.Equal(new[] { "account-1" }, _players.Accounts);
        }

        [Fact]
        public void A_start_of_the_game_with_no_account_asks_nothing()
        {
            _phone.StartAgain();

            Assert.Empty(_accounts.Line.Calls);
            Assert.Empty(_players.Accounts);
        }

        [Fact]
        public void Without_a_connection_a_start_of_the_game_leaves_the_account_as_it_is()
        {
            _ = _accounts.PlayOnline();

            StartAgainWithoutConnection();

            Assert.Equal(Option.Some(PlayerCode.Of("account-1")), _phone.Game.OnlineCode);
            Assert.Equal(Option.Some("account-1"), _accounts.Here);
        }

        private void StartAgainWithoutConnection()
        {
            _accounts.Line.IsOffline = true;
            _phone.StartAgain();
            _accounts.Line.IsOffline = false;
        }

        /// <summary>Whether a call of the game's that asks the servers for something has an answer.</summary>
        private bool IsAnswered()
        {
            var answers = new List<bool>();
            new CloudProgress(_accounts.Installation).GetProgress(answer => answers.Add(answer.HasValue));
            return Assert.Single(answers);
        }
    }
}
