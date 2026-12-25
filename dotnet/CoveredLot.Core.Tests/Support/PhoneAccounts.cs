using System;
using System.Collections.Generic;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// One phone's accounts as its game reaches them: the one it is signed in to, Google Play Games on the phone, and the calls
    /// that link the two and delete either. What the servers keep of a player goes through the module's own code
    /// (<see cref="ModuleProgressServer"/>). Each of these calls has to find the servers to itself: the phone's gate is shut to
    /// every other one. The phones of a test share the players and the Cloud Save.
    /// </summary>
    internal sealed class PhoneAccounts : IPlayGames, ILinkServer, IAccountServer
    {
        public const string SignInCall = "Google's sign-in";
        public const string LinkCall = "link";
        public const string LookHereCall = "look here";
        public const string LookThereCall = "look there";
        public const string BringHereCall = "bring here";
        public const string DeleteThereCall = "delete there";
        public const string DeleteDataCall = "delete the data here";
        public const string DeleteAccountCall = "delete the account here";

        private readonly MemoryPlayers _players;
        private readonly MemoryProgressCloud _cloud;

        /// <summary>The account beside the phone's own that it is signed in to, until it signs out of it.</summary>
        private Option<string> _there = Option.None<string>();

        /// <param name="players">The accounts there are.</param>
        /// <param name="cloud">What the servers keep of each.</param>
        /// <param name="google">The player of Google Play Games on this phone.</param>
        public PhoneAccounts(MemoryPlayers players, MemoryProgressCloud cloud, string google)
        {
            _players = players;
            _cloud = cloud;
            Google = google;
        }

        /// <summary>The player of Google Play Games on this phone.</summary>
        public string Google { get; }

        /// <summary>Whether the player closes Google's window instead of signing in.</summary>
        public bool ClosesGooglesWindow { get; set; }

        /// <summary>The account the phone is signed in to, as its session leads to it: it may have been deleted elsewhere.</summary>
        public Option<string> Here { get; private set; } = Option.None<string>();

        /// <summary>Whether the phone is signed in to another account beside its own.</summary>
        public bool IsThere => _there.HasValue;

        /// <summary>The phone's line for these calls. Those of the game's other parts have lines of their own.</summary>
        public PhoneLine Line { get; } = new();

        /// <summary>The gate that the game's other calls go out by, and the desk of the phone's account: the game's, as it runs now.</summary>
        public (CallGate Gate, AccountDesk Desk) Game { get; set; }

        /// <summary>The phone is signed in to a new account, as by the player's first step online.</summary>
        public string PlayOnline()
        {
            SignedInTo(_players.Make());
            return Here.Or(string.Empty);
        }

        public void SignIn(Action<Option<PlayGamesCode>> answered) => Line.Ask(
            SignInCall,
            () => ClosesGooglesWindow ? Option.None<PlayGamesCode>() : PlayGamesCode.Parse(Google),
            answer => answered(answer.TryGet(out Option<PlayGamesCode> code) ? code : Option.None<PlayGamesCode>()));

        /// <summary>The phone's own sign-in to its account, which goes by the gate like every call of the game's other parts, and over no line.</summary>
        public void SignIn()
        {
            if (Game.Gate.LetsOut())
            {
                _ = ForACall();
                Game.Gate.CameBack();
            }
        }

        public void Link(PlayGamesCode code, Action<LinkAnswer> answered) =>
            Alone(LinkCall, () => LinkedWith(code.Text), answer => answered(answer.TryGet(out LinkAnswer said) ? said : LinkAnswer.NoAnswer));

        public void LookHere(Action<Option<SeenAccount>> answered) =>
            Alone(LookHereCall, () => Here.TryGet(out string? account) ? Seen(account) : Option.None<SeenAccount>(), answer => answered(Flat(answer)));

        public void LookThere(PlayGamesCode code, Action<Option<SeenAccount>> answered) => Alone(
            LookThereCall,
            () =>
            {
                _there = _players.OfGoogles(code.Text);
                return _there.TryGet(out string? account) ? Seen(account) : Option.None<SeenAccount>();
            },
            answer => answered(Flat(answer)));

        public void BringHere(ProgressCopy copy, Action<bool> answered) => Alone(
            BringHereCall,
            () =>
            {
                _ = ModuleProgressServer.Keep(_cloud, Here.Or(string.Empty), copy);
                return true;
            },
            answer => answered(answer.HasValue));

        public void DeleteThere(Action<bool> answered) => Alone(
            DeleteThereCall,
            () =>
            {
                string account = _there.TryGet(out string? known) ? known : throw new XunitException("The phone is signed in to no account there.");
                _cloud.Delete(account);
                _players.Delete(account);
                return true;
            },
            answer => answered(answer.HasValue));

        public void LeaveThere() => _there = Option.None<string>();

        public void DeleteData(Action<bool> answered) => Alone(
            DeleteDataCall,
            () =>
            {
                _cloud.Delete(Here.Or(string.Empty));
                return true;
            },
            answer => answered(answer.HasValue));

        public void DeleteAccount(Action<bool> answered) => Alone(
            DeleteAccountCall,
            () =>
            {
                _players.Delete(Here.Or(string.Empty));
                return true;
            },
            answer =>
            {
                Here = answer.HasValue ? Option.None<string>() : Here;
                answered(answer.HasValue);
            });

        /// <summary>
        /// The account that a call of the game's own goes out for. When it was deleted elsewhere there is none, and the phone hears
        /// so, as InstallationPlayer has it.
        /// </summary>
        public Option<string> ForACall()
        {
            if (!Here.TryGet(out string? account) || !_players.Has(account))
            {
                Here = Option.None<string>();
                Game.Desk.FoundNone();
            }

            return Here;
        }

        /// <summary>
        /// The service signs a phone in that has no account, or whose account is gone, and links one that has. It tells a link that
        /// is there already from a new one, but not with whom.
        /// </summary>
        private LinkAnswer LinkedWith(string google)
        {
            Option<string> linked = _players.OfGoogles(google);
            if (Here.TryGet(out string? here) && _players.Has(here))
            {
                if (!linked.HasValue)
                {
                    _players.Link(google, here);
                }

                return linked.HasValue ? LinkAnswer.LinkedAlready : LinkAnswer.Linked;
            }

            if (!linked.TryGet(out string? account))
            {
                account = _players.Make();
                _players.Link(google, account);
            }

            SignedInTo(account);
            return LinkAnswer.Linked;
        }

        private void SignedInTo(string account)
        {
            Here = Option.Some(account);
            Game.Desk.SignedIn(PlayerCode.Of(account));
        }

        private Option<SeenAccount> Seen(string account) => _players.Has(account)
            ? Option.Some(new SeenAccount(PlayerCode.Of(account), ModuleProgressServer.Get(_cloud, account)))
            : Option.None<SeenAccount>();

        private void Alone<T>(string name, Func<T> call, Action<Option<T>> answered)
        {
            Assert.False(Game.Gate.LetsOut(), "The call '" + name + "' has not the servers to itself.");
            Line.Ask(name, call, answered);
        }

        private static Option<SeenAccount> Flat(Option<Option<SeenAccount>> answer) =>
            answer.TryGet(out Option<SeenAccount> seen) ? seen : Option.None<SeenAccount>();
    }
}
