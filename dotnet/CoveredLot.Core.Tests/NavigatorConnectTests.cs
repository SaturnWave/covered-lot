using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Google Play Games connected in the settings (ConnectDesk and NavigatorConnect; Q114, Q195, docs/play-games.md), on phones
    /// with the whole game each, over the module's own code and a sign-in service in memory. Whatever accounts the player has,
    /// one of them is linked in the end and has all their progress, and the phone goes on with it. An account with a name goes
    /// only when they say so. Wherever a call or its answer gets lost, or the game is stopped, another press goes on from there
    /// and comes to the same.
    /// </summary>
    public sealed class NavigatorConnectTests
    {
        private const string Google = "google-1";

        /// <summary>The stars of the first 24 levels, as the player won them on their first phone.</summary>
        private const string ManyStars = "333323331323333323333323";

        /// <summary>Those of the first three on their second, where they did better in the last.</summary>
        private const string FewStars = "323";

        private static readonly PlayerBadge Quiet = Badges.Of(3, 7);
        private static readonly PlayerBadge Copper = Badges.Of(1, 2, PlayerSign.Moon);

        private readonly MemoryPlayers _players = new();
        private readonly MemoryProgressCloud _cloud = new();

        /// <summary>How a call on its way goes wrong.</summary>
        public enum Mishap
        {
            /// <summary>It does not reach the servers.</summary>
            CallLost,

            /// <summary>It is done, but its answer does not come.</summary>
            AnswerLost,

            /// <summary>The game is stopped before its answer comes, and starts again.</summary>
            GameStopped,
        }

        [Fact]
        public void A_player_who_never_played_online_has_an_account_from_then_on()
        {
            (CampaignPhone phone, _) = Phone("1", ManyStars, gold: 2450);
            Option<PlayGamesLink> before = phone.Game.PlayGames;

            ConnectEnd end = Connect(phone);

            _ = Assert.IsType<ConnectEnd.Connected>(end);
            Assert.Equal((Option.Some(PlayGamesLink.NotConnected), Option.Some(PlayGamesLink.Connected)), (before, phone.Game.PlayGames));
            Assert.Equal(new[] { "account-1" }, _players.Accounts);
            Assert.Equal(Option.Some("account-1"), _players.OfGoogles(Google));
            Assert.Equal(Option.Some(PlayerCode.Of("account-1")), phone.Game.OnlineCode);
            Assert.Equal(24, KeptOf("account-1").Levels.WonBefore);
        }

        [Fact]
        public void A_player_with_a_new_phone_goes_on_where_they_were()
        {
            (CampaignPhone old, _) = Phone("1", ManyStars, gold: 2450);
            _ = Connect(old);
            (CampaignPhone young, _) = Phone("2");

            ConnectEnd end = Connect(young);

            _ = Assert.IsType<ConnectEnd.Connected>(end);
            Assert.Equal((25, 2450), (young.Next, young.Game.Gold.Value));
            Assert.Equal(new[] { "account-1" }, _players.Accounts);
            Assert.Equal(old.Game.OnlineCode, young.Game.OnlineCode);
        }

        [Fact]
        public void An_account_that_the_player_has_is_linked_and_keeps_its_name()
        {
            (CampaignPhone phone, PhoneAccounts accounts) = Phone("1", ManyStars, gold: 2450);
            _cloud.Name(accounts.PlayOnline(), Quiet);

            ConnectEnd end = Connect(phone);

            _ = Assert.IsType<ConnectEnd.Connected>(end);
            Assert.Equal(Option.Some("account-1"), _players.OfGoogles(Google));
            Assert.Equal(new[] { PhoneAccounts.SignInCall, PhoneAccounts.LinkCall }, accounts.Line.Calls);
            Assert.Equal(Option.Some(Quiet), ModuleProgressServer.Get(_cloud, "account-1").Badge);
            Assert.True(_cloud.CopyOf("account-1").HasValue);
        }

        /// <summary>The first press linked them, but its answer was lost: the phone knows nothing of it.</summary>
        [Fact]
        public void A_link_that_is_there_already_is_found_again()
        {
            (CampaignPhone phone, PhoneAccounts accounts) = Phone("1", ManyStars, gold: 2450);
            _cloud.Name(accounts.PlayOnline(), Quiet);
            accounts.Line.CallGoesOut = call => accounts.Line.LosesAnswers = call == PhoneAccounts.LinkCall;
            ConnectEnd first = Connect(phone);
            Option<PlayGamesLink> afterTheFirst = phone.Game.PlayGames;
            accounts.Line.CallGoesOut = _ => { };
            accounts.Line.LosesAnswers = false;

            ConnectEnd second = Connect(phone);

            _ = Assert.IsType<ConnectEnd.NoAnswer>(first);
            Assert.Equal(Option.Some(PlayGamesLink.NotConnected), afterTheFirst);
            _ = Assert.IsType<ConnectEnd.Connected>(second);
            Assert.Equal(Option.Some(PlayGamesLink.Connected), phone.Game.PlayGames);
            Assert.Equal(new[] { "account-1" }, _players.Accounts);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void An_account_without_a_name_makes_way_for_the_one_from_before(bool hasNameThere)
        {
            (CampaignPhone _, CampaignPhone young, PhoneAccounts accounts) = TwoAccounts(isNamedThere: hasNameThere, isNamedHere: false);

            ConnectEnd end = Connect(young);

            _ = Assert.IsType<ConnectEnd.Connected>(end);
            Assert.Equal(new[] { "account-1" }, _players.Accounts);
            Assert.Equal((Option.Some("account-1"), false), (accounts.Here, accounts.IsThere));
            Assert.Equal(Option.Some(PlayerCode.Of("account-1")), young.Game.OnlineCode);
            Assert.Equal(25, young.Next);
        }

        /// <summary>The earlier phone, whose account goes, is not connected any more once it hears of it. Connected again it goes on with the one that stayed.</summary>
        [Fact]
        public void An_account_with_a_name_stays_and_what_the_other_one_kept_comes_to_it()
        {
            (CampaignPhone old, CampaignPhone young, PhoneAccounts accounts) = TwoAccounts(isNamedThere: false, isNamedHere: true);

            ConnectEnd end = Connect(young);
            old.StartAgain();
            Option<PlayGamesLink> onTheOldPhone = old.Game.PlayGames;
            _ = Connect(old);

            _ = Assert.IsType<ConnectEnd.Connected>(end);
            Assert.Equal(new[] { "account-2" }, _players.Accounts);
            Assert.Equal((Option.Some("account-2"), false), (accounts.Here, accounts.IsThere));
            Assert.Equal(Option.Some(Quiet), ModuleProgressServer.Get(_cloud, "account-2").Badge);
            Assert.False(_cloud.CopyOf("account-1").HasValue);
            Assert.Equal(25, young.Next);
            Assert.Equal((Option.Some(PlayGamesLink.NotConnected), Option.Some(PlayGamesLink.Connected)), (onTheOldPhone, old.Game.PlayGames));
            Assert.Equal((25, young.Game.OnlineCode), (old.Next, old.Game.OnlineCode));
        }

        [Fact]
        public void A_player_with_two_names_says_which_they_go_on_as_and_until_then_nothing_changes()
        {
            (CampaignPhone _, CampaignPhone young, PhoneAccounts accounts) = TwoAccounts(isNamedThere: true, isNamedHere: true);

            ConnectEnd.TwoNames asked = Assert.IsType<ConnectEnd.TwoNames>(Connect(young));
            string[] accountsThen = _players.Accounts;
            Option<PlayGamesLink> then = young.Game.PlayGames;
            int levelThen = young.Next;
            ConnectEnd end = GoOnAsBefore(young);

            Assert.Equal((Quiet, Copper), (asked.Here, asked.There));
            Assert.Equal(new[] { "account-1", "account-2" }, accountsThen);
            Assert.Equal((Option.Some(PlayGamesLink.NotConnected), 4), (then, levelThen));
            _ = Assert.IsType<ConnectEnd.Connected>(end);
            Assert.Equal(new[] { "account-1" }, _players.Accounts);
            Assert.Equal((Option.Some("account-1"), false), (accounts.Here, accounts.IsThere));
            Assert.Equal(25, young.Next);
        }

        [Theory]
        [InlineData(Mishap.CallLost, false, false)]
        [InlineData(Mishap.CallLost, false, true)]
        [InlineData(Mishap.CallLost, true, true)]
        [InlineData(Mishap.AnswerLost, false, false)]
        [InlineData(Mishap.AnswerLost, false, true)]
        [InlineData(Mishap.AnswerLost, true, true)]
        [InlineData(Mishap.GameStopped, false, false)]
        [InlineData(Mishap.GameStopped, false, true)]
        [InlineData(Mishap.GameStopped, true, true)]
        public void Whichever_call_goes_wrong_the_next_press_goes_on_and_comes_to_the_same(Mishap mishap, bool isNamedThere, bool isNamedHere)
        {
            (int calls, string smoothly) = PlayedThrough(mishap, wrongCall: 0, isNamedThere, isNamedHere);

            string[] ends = Enumerable.Range(1, calls).Select(wrong => PlayedThrough(mishap, wrong, isNamedThere, isNamedHere).End).ToArray();

            Assert.InRange(calls, 6, 12);
            Assert.All(ends, end => Assert.Equal(smoothly, end));
        }

        [Fact]
        public void A_player_who_closes_Google_s_window_has_changed_nothing()
        {
            (CampaignPhone phone, PhoneAccounts accounts) = Phone("1", ManyStars, gold: 2450);
            accounts.ClosesGooglesWindow = true;

            ConnectEnd end = Connect(phone);

            _ = Assert.IsType<ConnectEnd.NotSignedIn>(end);
            Assert.Equal(new[] { PhoneAccounts.SignInCall }, accounts.Line.Calls);
            Assert.Empty(_players.Accounts);
            Assert.Equal(Option.Some(PlayGamesLink.NotConnected), phone.Game.PlayGames);
        }

        [Fact]
        public void While_it_is_on_its_way_neither_another_press_nor_a_deletion_changes_anything()
        {
            (CampaignPhone phone, PhoneAccounts accounts) = Phone("1", ManyStars, gold: 2450);
            _ = accounts.PlayOnline();
            accounts.Line.HoldsAnswers = true;
            var heard = new List<string>();

            phone.Game.ConnectPlayGames(end => heard.Add("first: " + end.GetType().Name));
            phone.Game.ConnectPlayGames(end => heard.Add("second: " + end.GetType().Name));
            phone.Game.GoOnAsBefore(end => heard.Add("third: " + end.GetType().Name));
            phone.Game.DeleteOnlineData(isGone => heard.Add("deletion"));
            Option<PlayGamesLink> then = phone.Game.PlayGames;
            accounts.Line.LetOneAnswerCome();
            accounts.Line.LetOneAnswerCome();

            Assert.Equal(Option.Some(PlayGamesLink.OnItsWay), then);
            Assert.Equal(new[] { "first: Connected" }, heard);
            Assert.Equal(new[] { PhoneAccounts.SignInCall, PhoneAccounts.LinkCall }, accounts.Line.Calls);
        }

        [Fact]
        public void While_the_player_s_data_is_deleted_nothing_is_connected()
        {
            (CampaignPhone phone, PhoneAccounts accounts) = Phone("1", ManyStars, gold: 2450);
            _ = accounts.PlayOnline();
            accounts.Line.HoldsAnswers = true;
            var heard = new List<string>();
            phone.Game.DeleteOnlineData(isGone => heard.Add("deletion"));

            phone.Game.ConnectPlayGames(end => heard.Add(end.GetType().Name));
            accounts.Line.LetOneAnswerCome();
            accounts.Line.LetOneAnswerCome();

            Assert.Equal(new[] { "deletion" }, heard);
            Assert.Equal(new[] { PhoneAccounts.DeleteDataCall, PhoneAccounts.DeleteAccountCall }, accounts.Line.Calls);
        }

        /// <summary>The player has pressed CONNECT, gone back and begun a level, and only then the phone hears that there is another account.</summary>
        [Fact]
        public void An_account_is_not_deleted_while_the_player_is_away_from_home()
        {
            (CampaignPhone _, CampaignPhone young, PhoneAccounts accounts) = TwoAccounts(isNamedThere: true, isNamedHere: false);
            accounts.Line.HoldsAnswers = true;
            var ends = new List<ConnectEnd>();
            young.Game.ConnectPlayGames(ends.Add);
            young.Game.Play();
            accounts.Line.HoldsAnswers = false;

            accounts.Line.LetOneAnswerCome();

            _ = Assert.IsType<ConnectEnd.NoAnswer>(Assert.Single(ends));
            Assert.Equal(new[] { "account-1", "account-2" }, _players.Accounts);
            Assert.False(accounts.IsThere);
        }

        [Fact]
        public void Only_a_player_of_the_campaign_has_something_to_connect()
        {
            var accounts = new PhoneAccounts(_players, _cloud, Google);
            var gate = new CallGate();
            var account = new AccountDesk(new MemoryAccountBooks(), accounts, gate);
            var tester = new Navigator(
                new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A))),
                new RecordingCatalogues().Load,
                new OwnerCode(OwnerCode.Sha256Of("TESTOWNER2345678")),
                new ManualClock(0),
                new RecordingAttemptLog(),
                new RecordingOfferBook(),
                new LaterAnalyst(),
                Desks.None.With(account).With(new ConnectDesk(accounts, accounts, account, gate)));
            var ends = new List<ConnectEnd>();

            tester.ConnectPlayGames(ends.Add);
            tester.GoOnAsBefore(ends.Add);

            Assert.False(tester.PlayGames.HasValue);
            Assert.Empty(ends);
            Assert.Empty(accounts.Line.Calls);
        }

        /// <summary>
        /// A player with two accounts connects their second phone, on which one call goes wrong, and presses as often as it takes.
        /// Returns how many calls the phone made until then, and what it all came to. The phone is signed out of the account it
        /// looked at beside its own, unless the game was stopped meanwhile: then it may be until it looks there again.
        /// </summary>
        internal static (int Calls, string End) PlayedThrough(Mishap mishap, int wrongCall, bool isNamedThere, bool isNamedHere)
        {
            var tests = new NavigatorConnectTests();
            (CampaignPhone _, CampaignPhone young, PhoneAccounts accounts) = tests.TwoAccounts(isNamedThere, isNamedHere);
            PhoneLine line = accounts.Line;
            line.CallGoesOut = _ =>
            {
                bool isTheOne = line.Calls.Count == wrongCall;
                line.IsOffline = isTheOne && mishap == Mishap.CallLost;
                line.LosesAnswers = isTheOne && mishap == Mishap.AnswerLost;
                line.HoldsAnswers = isTheOne && mishap == Mishap.GameStopped;
            };

            Option<ConnectEnd> last = Option.None<ConnectEnd>();
            for (int press = 1; press <= 5 && !(last.TryGet(out ConnectEnd? reached) && reached is ConnectEnd.Connected); press++)
            {
                bool isAsked = last.TryGet(out ConnectEnd? before) && before is ConnectEnd.TwoNames;
                last = Option.None<ConnectEnd>();
                Action<ConnectEnd> hears = end => last = Option.Some(end);
                if (isAsked)
                {
                    young.Game.GoOnAsBefore(hears);
                }
                else
                {
                    young.Game.ConnectPlayGames(hears);
                }

                if (!last.HasValue)
                {
                    young.StartAgain();
                }
            }

            string account = Assert.Single(tests._players.Accounts);
            string came = "Level " + SampleCopies.Number(young.Next) + ", " + SampleCopies.Number(young.Game.Gold.Value) + " gold, "
                + (young.Game.PlayGames.TryGet(out PlayGamesLink link) ? link.ToString() : "nothing to connect") + ", " + accounts.Here.Or("no account")
                + (accounts.IsThere && mishap != Mishap.GameStopped ? ", signed in there" : string.Empty) + ", linked with " + tests._players.OfGoogles(Google).Or("none") + ", which keeps "
                + tests._cloud.CopyOf(account).Or("nothing");
            return (line.Calls.Count, came);
        }

        /// <summary>
        /// The player's first phone, at Level 25 and connected, and their second, at Level 4 and with an account of its own. When
        /// they have a name in both, they are Copper there and Quiet here.
        /// </summary>
        private (CampaignPhone Old, CampaignPhone Young, PhoneAccounts Accounts) TwoAccounts(bool isNamedThere, bool isNamedHere)
        {
            (CampaignPhone old, _) = Phone("1", ManyStars, gold: 2450, laterNames: "3");
            _ = Assert.IsType<ConnectEnd.Connected>(Connect(old));
            (CampaignPhone young, PhoneAccounts accounts) = Phone("2", FewStars, gold: 700);
            string here = accounts.PlayOnline();
            if (isNamedThere)
            {
                _cloud.Name("account-1", Copper);
            }

            if (isNamedHere)
            {
                _cloud.Name(here, Quiet);
            }

            return (old, young, accounts);
        }

        private (CampaignPhone Phone, PhoneAccounts Accounts) Phone(string name, string stars = "", int gold = 0, string laterNames = "")
        {
            var accounts = new PhoneAccounts(_players, _cloud, Google);
            (string File, string Text)[] files = stars.Length > 0 ? new[] { CampaignPhone.SaveOf(stars, gold) } : Array.Empty<(string File, string Text)>();
            return (new CampaignPhone(_cloud, accounts, () => new UtcInstant(1_798_027_200), name + laterNames, files), accounts);
        }

        private Core.Progress.ProgressCopy KeptOf(string account) => SampleCopies.Read(_cloud.CopyOf(account).Or(string.Empty));

        private static ConnectEnd Connect(CampaignPhone phone) => EndOf(phone.Game.ConnectPlayGames);

        private static ConnectEnd GoOnAsBefore(CampaignPhone phone) => EndOf(phone.Game.GoOnAsBefore);

        private static ConnectEnd EndOf(Action<Action<ConnectEnd>> wish)
        {
            var ends = new List<ConnectEnd>();
            wish(ends.Add);
            return ends.Count == 1 ? ends[0] : throw new XunitException("The wish has come to " + SampleCopies.Number(ends.Count) + " ends.");
        }
    }
}
