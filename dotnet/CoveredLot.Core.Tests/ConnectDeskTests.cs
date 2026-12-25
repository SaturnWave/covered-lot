using System;
using System.Collections.Generic;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the wish to connect Google Play Games does with the phone's account by itself (ConnectDesk). An account that is linked
    /// stays with all that the phone keeps of it. When it was deleted outside the game, the phone goes on with the one that is
    /// linked, and what it keeps of the other begins anew. When yet another account is linked meanwhile, the two are settled once
    /// more, and no further; and when one was to go and is not known to be gone, the wish ends there.
    /// </summary>
    public sealed class ConnectDeskTests
    {
        private const string Google = "google-1";
        private const string BeginsAnew = "the phone's books begin anew";
        private const string IsConnected = "the copy begins";

        private readonly MemoryPlayers _players = new();
        private readonly MemoryProgressCloud _cloud = new();
        private readonly PhoneAccounts _accounts;
        private readonly AccountDesk _account;
        private readonly ConnectDesk _desk;

        /// <summary>What the phone was told, in order.</summary>
        private readonly List<string> _told = new();

        public ConnectDeskTests()
        {
            var gate = new CallGate();
            _accounts = new PhoneAccounts(_players, _cloud, Google);
            _account = new AccountDesk(new MemoryAccountBooks(), _accounts, gate) { DataDeleted = () => _told.Add(BeginsAnew) };
            _accounts.Game = (gate, _account);
            _desk = new ConnectDesk(_accounts, _accounts, _account, gate) { Connected = () => _told.Add(IsConnected) };
        }

        [Fact]
        public void An_account_that_is_linked_stays_with_what_the_phone_keeps_of_it()
        {
            _ = _accounts.PlayOnline();

            _desk.Connect(Hears);

            Assert.Equal(new[] { IsConnected, "Connected" }, _told);
            Assert.Equal(Option.Some(PlayerCode.Of("account-1")), _account.Code);
        }

        [Fact]
        public void The_phone_begins_anew_when_its_account_was_deleted_outside_the_game()
        {
            _players.Delete(_accounts.PlayOnline());

            _desk.Connect(Hears);

            Assert.Equal(new[] { BeginsAnew, IsConnected, "Connected" }, _told);
            Assert.Equal(Option.Some(PlayerCode.Of("account-2")), _account.Code);
        }

        [Fact]
        public void It_does_not_while_a_page_shows_what_it_keeps_of_it()
        {
            _players.Delete(_accounts.PlayOnline());
            _account.CanBeginAnew = () => false;

            _desk.Connect(Hears);

            Assert.Equal(new[] { IsConnected, "Connected" }, _told);
        }

        /// <summary>
        /// The phone's account has a name and stays. Each time it is about to be linked another phone of the player's links one of
        /// its own, so often.
        /// </summary>
        [Theory]
        [InlineData(1, "Connected")]
        [InlineData(2, "Connected")]
        [InlineData(3, "NoAnswer")]
        public void Another_phone_that_links_an_account_meanwhile_is_settled_with_twice(int times, string end)
        {
            _cloud.Name(_accounts.PlayOnline(), Badges.Of(3, 7));
            int left = times;
            _accounts.Line.CallGoesOut = call =>
            {
                if (call == PhoneAccounts.LinkCall && left > 0 && !_players.OfGoogles(Google).HasValue)
                {
                    left--;
                    _players.Link(Google, _players.Make());
                }
            };

            _desk.Connect(Hears);

            Assert.Equal(end, _told[^1]);
            Assert.False(_desk.IsConnecting || _accounts.IsThere);
            Assert.Equal(Option.Some(PlayerCode.Of("account-1")), _account.Code);
        }

        [Fact]
        public void A_player_with_two_names_is_asked_as_often_as_they_want_to_connect()
        {
            _cloud.Name(_accounts.PlayOnline(), Badges.Of(3, 7));
            _cloud.Name(LinkAnEarlierOne(), Badges.Of(5, 2));

            for (int press = 1; press <= 4; press++)
            {
                _desk.Connect(Hears);
            }

            Assert.Equal(new[] { "TwoNames", "TwoNames", "TwoNames", "TwoNames" }, _told);
        }

        /// <summary>The answer that one of the two accounts is gone is lost: the phone's own, when it has no name, or the earlier one.</summary>
        [Theory]
        [InlineData(false, PhoneAccounts.DeleteAccountCall)]
        [InlineData(true, PhoneAccounts.DeleteThereCall)]
        public void The_wish_ends_when_the_account_that_was_to_go_is_not_known_to_be_gone(bool isNamedHere, string deletion)
        {
            string here = _accounts.PlayOnline();
            _ = LinkAnEarlierOne();
            if (isNamedHere)
            {
                _cloud.Name(here, Badges.Of(3, 7));
            }

            _accounts.Line.CallGoesOut = call => _accounts.Line.LosesAnswers = call == deletion;

            _desk.Connect(Hears);

            Assert.Equal("NoAnswer", _told[^1]);
            Assert.Equal(deletion, _accounts.Line.Calls[^1]);
            Assert.False(_accounts.IsThere);
        }

        [Fact]
        public void A_code_of_Google_s_is_read_strictly()
        {
            Assert.True(PlayGamesCode.Parse("4/0AanRRruAbc_x-9.Z").HasValue);
            Assert.All(
                new[] { string.Empty, "4/0A b", "4/0A\n", "4/0\u0131", new string('a', 2049) },
                text => Assert.False(PlayGamesCode.Parse(text).HasValue));
        }

        /// <summary>The player's Google Play Games is linked with an account of an earlier phone.</summary>
        private string LinkAnEarlierOne()
        {
            string account = _players.Make();
            _players.Link(Google, account);
            return account;
        }

        private void Hears(ConnectEnd end) => _told.Add(end.GetType().Name);
    }
}
