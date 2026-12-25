using System;
using System.Collections.Generic;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Online.Tests
{
    /// <summary>
    /// A game that is too old for its servers (docs/server-versions.md): whichever of the player's calls finds that the game's
    /// module is no more, the phone hears of it, and the call itself ends as one without an answer.
    /// </summary>
    public sealed class OldGameTests
    {
        private const string TheDaysLot = "the day's lot";
        private const string TheLeague = "the league";
        private const string TheDuels = "the duels";
        private const string TheProgress = "the copy of the progress";
        private const string TheDeletion = "the deletion of the player's data";
        private const string TheLookHere = "the link's look at the phone's account";
        private const string TheLookThere = "the link's look at the account from an earlier phone";
        private const string TheCopyBrought = "the copy that the link brings";

        private readonly MemoryPlayers _players = new();
        private readonly MemoryProgressCloud _cloud = new();

        private static readonly string[] EveryCall =
        {
            TheDaysLot, TheLeague, TheDuels, TheProgress, TheDeletion, TheLookHere, TheLookThere, TheCopyBrought,
        };

        public static TheoryData<string> Calls => new(EveryCall);

        /// <summary>Each call of the trial's and of the store's version, whose modules are not the same (docs/live-server.md).</summary>
        public static TheoryData<string, GameModule> CallsToEachModule
        {
            get
            {
                var calls = new TheoryData<string, GameModule>();
                foreach (string call in EveryCall)
                {
                    calls.Add(call, GameModule.Tests);
                    calls.Add(call, GameModule.Players);
                }

                return calls;
            }
        }

        [Theory]
        [MemberData(nameof(CallsToEachModule))]
        public void Whichever_call_finds_its_module_gone_the_phone_hears_that_the_game_is_too_old(string call, GameModule module)
        {
            (bool isTooOld, bool isDone) = Asked(call, module, 404, "{\"status\":404,\"title\":\"Not Found\",\"code\":9020}");

            Assert.Equal((true, false), (isTooOld, isDone));
        }

        [Theory]
        [MemberData(nameof(Calls))]
        public void A_call_that_is_refused_for_another_reason_tells_nothing_of_it(string call)
        {
            (bool isTooOld, bool isDone) = Asked(call, GameModule.Tests, 403, "{\"status\":403,\"title\":\"Forbidden\",\"code\":56}");

            Assert.Equal((false, false), (isTooOld, isDone));
        }

        /// <summary>
        /// A phone with an account of its own, whose player has another from an earlier phone, makes the call, and the module's
        /// address answers it so: whether the game takes itself for too old then, and whether the call was done.
        /// </summary>
        private (bool IsTooOld, bool IsDone) Asked(string call, GameModule module, long status, string body)
        {
            _players.Link("google-1", _players.Make());
            var accounts = new PhoneAccounts(_players, _cloud, "google-1", module);
            var phone = new CampaignPhone(_cloud, accounts, () => new UtcInstant(1_798_027_200), "1", CampaignPhone.SaveOf("323", 700));
            _ = accounts.PlayOnline();
            accounts.ModuleRefuses(status, body);

            var ends = new List<bool>();
            Make(call, phone, accounts, ends.Add);
            return (accounts.IsTooOld, Assert.Single(ends));
        }

        private static void Make(string call, CampaignPhone phone, PhoneAccounts accounts, Action<bool> ended)
        {
            InstallationPlayer player = accounts.Installation;
            switch (call)
            {
                case TheDaysLot:
                    new CloudDaily(player).GetDaily(answer => ended(answer.HasValue));
                    break;
                case TheLeague:
                    new CloudLeague(player).GetLeague(withMonth: false, answer => ended(answer.HasValue));
                    break;
                case TheDuels:
                    new CloudDuels(player).GetDuels(answer => ended(answer.HasValue));
                    break;
                case TheProgress:
                    new CloudProgress(player).GetProgress(answer => ended(answer.HasValue));
                    break;
                case TheDeletion:
                    phone.Game.DeleteOnlineData(ended);
                    break;
                case TheLookHere:
                    new CloudLink(player).LookHere(seen => ended(seen.HasValue));
                    break;
                case TheLookThere:
                    accounts.SignIn(code => new CloudLink(player).LookThere(
                        code.TryGet(out PlayGamesCode? given) ? given : throw new XunitException("Google gave no code."),
                        seen => ended(seen.HasValue)));
                    break;
                case TheCopyBrought:
                    new CloudLink(player).BringHere(SampleCopies.Read(SampleCopies.Text()), ended);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(call), call, "There is no such call.");
            }
        }
    }
}
