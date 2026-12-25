using System;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using CoveredLot.Online;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// One phone's accounts as its game reaches them, like the class of this name that CoveredLot.Core.Tests has, whose tests of
    /// the link these are too. Here the calls are the game's own Online part (<see cref="CloudLink"/>, <see cref="CloudAccount"/>),
    /// over Unity as the phone has it (<see cref="PhoneService"/>): so what goes over <see cref="Line"/> is each single request,
    /// under the name of the step it is of.
    /// </summary>
    internal sealed class PhoneAccounts : IPlayGames, ILinkServer, IAccountServer
    {
        public const string SignInCall = "Google's sign-in";
        public const string SignInAgainCall = "sign in again";
        public const string MakeCall = "make an account";
        public const string LinkCall = "link";
        public const string LookHereCall = "look here";
        public const string LookThereCall = "look there";
        public const string BringHereCall = "bring here";
        public const string DeleteThereCall = "delete there";
        public const string DeleteDataCall = "delete the data here";
        public const string DeleteAccountCall = "delete the account here";

        private readonly MemoryPlayers _players;
        private readonly GameModule _module;
        private readonly UnityServers _servers;
        private (CallGate Gate, AccountDesk Desk) _game;
        private InstallationPlayer? _installation;
        private CloudLink? _link;
        private CloudAccount? _account;

        /// <param name="players">The accounts there are.</param>
        /// <param name="cloud">What the servers keep of each.</param>
        /// <param name="google">The player of Google Play Games on this phone.</param>
        /// <param name="module">The module that this phone's build of the game calls, the only one its servers have.</param>
        public PhoneAccounts(MemoryPlayers players, MemoryProgressCloud cloud, string google, GameModule module = GameModule.Tests)
        {
            _players = players;
            _module = module;
            _servers = new UnityServers(players, cloud, module);
            Unity = new PhoneService(_servers, Line);
            Google = google;
        }

        /// <summary>The player of Google Play Games on this phone.</summary>
        public string Google { get; }

        /// <summary>Whether the player closes Google's window instead of signing in.</summary>
        public bool ClosesGooglesWindow { get; set; }

        /// <summary>The account the phone is signed in to, as its session leads to it: it may have been deleted elsewhere.</summary>
        public Option<string> Here => Unity.Session;

        /// <summary>Whether the phone still has the way to another account beside its own.</summary>
        public bool IsThere => _link is { IsThere: true };

        /// <summary>The player whom the game's calls are of, for tests that make one themselves.</summary>
        public InstallationPlayer Installation => _installation ?? throw new XunitException("The phone's game has not started.");

        /// <summary>Whether the game, as it runs now, has heard that it is too old for its servers.</summary>
        public bool IsTooOld { get; private set; }

        /// <summary>The phone's line for these calls. Those of the game's other parts have lines of their own.</summary>
        public PhoneLine Line { get; } = new();

        public PhoneService Unity { get; }

        /// <summary>The gate that the game's other calls go out by, and the desk of the phone's account: the game's, as it runs now.</summary>
        public (CallGate Gate, AccountDesk Desk) Game
        {
            get => _game;
            set
            {
                _game = value;
                Unity.GameStarts();
                IsTooOld = false;
                _installation = new InstallationPlayer(Unity.Run, _module, value.Gate, _ => { })
                {
                    PlayerSignedIn = value.Desk.SignedIn,
                    HasAccount = () => value.Desk.Code.HasValue,
                    NoAccountFound = value.Desk.FoundNone,
                    GameIsTooOld = () => IsTooOld = true,
                };
                _link = new CloudLink(_installation);
                _account = new CloudAccount(_installation);
            }
        }

        private CloudLink Servers => _link ?? throw new XunitException("The phone's game has not started.");

        /// <summary>From now on the address of the game's module answers every call with this, whatever it asks for.</summary>
        public void ModuleRefuses(long status, string body) => _servers.ModuleRefusal = Option.Some((status, body));

        /// <summary>The phone is signed in to a new account, as by the player's first step online.</summary>
        public string PlayOnline()
        {
            string account = _players.Make();
            Unity.SignedInTo(account);
            _ = Unity.StartAsync();
            Game.Desk.SignedIn(PlayerCode.Of(account));
            return account;
        }

        public void SignIn(Action<Option<PlayGamesCode>> answered) => Line.Ask(
            SignInCall,
            () => ClosesGooglesWindow ? Option.None<PlayGamesCode>() : PlayGamesCode.Parse(_servers.NewCodeOf(Google)),
            answer => answered(answer.TryGet(out Option<PlayGamesCode> code) ? code : Option.None<PlayGamesCode>()));

        public void SignIn() => _account?.SignIn();

        public void Link(PlayGamesCode code, Action<LinkAnswer> answered) => Alone(() => Servers.Link(code, answered));

        public void LookHere(Action<Option<SeenAccount>> answered) => Alone(() => Servers.LookHere(answered));

        public void LookThere(PlayGamesCode code, Action<Option<SeenAccount>> answered) => Alone(() => Servers.LookThere(code, answered));

        public void BringHere(ProgressCopy copy, Action<bool> answered) => Alone(() => Servers.BringHere(copy, answered));

        public void DeleteThere(Action<bool> answered) => Alone(() => Servers.DeleteThere(answered));

        public void LeaveThere() => Servers.LeaveThere();

        public void DeleteData(Action<bool> answered) => Alone(() => _account?.DeleteData(answered));

        public void DeleteAccount(Action<bool> answered) => Alone(() => _account?.DeleteAccount(answered));

        /// <summary>
        /// The account that a call of the game's own goes out for, which here still takes the short way
        /// (<see cref="ModuleProgressServer"/>). When it was deleted elsewhere there is none, and the phone hears so.
        /// </summary>
        public Option<string> ForACall()
        {
            if (!Here.TryGet(out string? account) || !_players.Has(account))
            {
                Unity.SignOut(clearCredentials: true);
                Game.Desk.FoundNone();
            }

            return Here;
        }

        private void Alone(Action call)
        {
            Assert.False(Game.Gate.LetsOut(), "A call of the link's has not the servers to itself.");
            call();
        }
    }
}
