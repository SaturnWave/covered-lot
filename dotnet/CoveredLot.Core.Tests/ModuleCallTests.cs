extern alias live;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using Unity.Services.CloudCode.Core;
using Xunit;
using Xunit.Sdk;
using PlayersModule = live::CoveredLotCloud.CoveredLotCloudModule;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The phone's calls to the Cloud Code module (Q171, Q182, docs/league-server.md, docs/duel-server.md). SubmitWin's,
    /// SubmitDaily's and SubmitDuel's bodies hold, under their one parameter, the record as RecordJson writes it, and the
    /// module accepts the record a won Level 1 sends; GetLeague's holds whether it asks for the month, and ChooseSign's the
    /// sign's name, or "none"; GetDuel's and BlockOpponent's hold the duel's id, SayLine's the duel's id and the line's name,
    /// and JoinFriendDuel's the friend's code; KeepProgress's holds the copy as ProgressCopyJson writes it (docs/play-games.md);
    /// DeleteMyData's, GetDaily's, LeaveLeague's, StartDuel's, CreateFriendDuel's, GetDuels', GetRatingBoard's and
    /// GetProgress's hold no parameter, and only a GetDaily that looks says so; each call goes to its function in the project's
    /// module that the game calls. The tests' module offers exactly these eighteen functions, the league's CloseLeagues, the
    /// duels' CleanDuels, and DeletePlayers for the deletions asked for on the website, under these names and with these
    /// parameters; the players' module offers the same but SubmitWin (docs/live-server.md). Each module's assembly and the
    /// deploy script's archive carry its name, which Cloud Code takes from the archive. The schedules' triggers call each of
    /// those three in both modules every hour, at minutes of its own, twelve minutes apart at the most in all, players are
    /// denied them, and the deploy script deploys the files that say so.
    /// </summary>
    public sealed class ModuleCallTests
    {
        private const string ProjectId = "project-of-the-test";

        private const string DuelHex = "0123456789abcdef0123456789abcdef";

        private const string CodeText = "7KQ4MXT9";

        private const string ModuleAddress = "https://cloud-code.services.api.unity.com/v1/projects/" + ProjectId + "/modules/CoveredLotCloud/";

        private static readonly Lazy<ServerLevels> Levels = new(() => ServerLevels.Load(new EmbeddedLevelTexts()));

        [Fact]
        public void SubmitWin_s_body_holds_the_record_as_RecordJson_writes_it_under_the_record_parameter()
        {
            ActionRecord<Exit> record = WonLevelOneRecord();

            JObject body = JObject.Parse(ModuleCall.SubmitWin(record).Body);

            Assert.Equal(new[] { "params" }, body.Properties().Select(member => member.Name));
            JObject parameters = Assert.IsType<JObject>(body["params"]);
            Assert.Equal(new[] { ModuleCall.RecordParameter }, parameters.Properties().Select(member => member.Name));
            Assert.Equal(RecordJson.Write(record, ExitJson.Instance), parameters.Value<string>(ModuleCall.RecordParameter));
        }

        [Fact]
        public void SubmitDaily_s_body_holds_the_record_as_RecordJson_writes_it_under_the_record_parameter()
        {
            ActionRecord<Exit> record = WonLevelOneRecord() with { Mode = PlayMode.DailyProof };

            JObject body = JObject.Parse(ModuleCall.SubmitDaily(record).Body);

            Assert.Equal(new[] { "params" }, body.Properties().Select(member => member.Name));
            JObject parameters = Assert.IsType<JObject>(body["params"]);
            Assert.Equal(new[] { ModuleCall.RecordParameter }, parameters.Properties().Select(member => member.Name));
            Assert.Equal(RecordJson.Write(record, ExitJson.Instance), parameters.Value<string>(ModuleCall.RecordParameter));
        }

        [Fact]
        public void The_module_accepts_the_record_a_won_Level_1_sends()
        {
            JObject body = JObject.Parse(ModuleCall.SubmitWin(WonLevelOneRecord()).Body);
            string record = body["params"]?.Value<string>(ModuleCall.RecordParameter) ?? throw new XunitException("The body holds no record.");

            Assert.IsType<WinVerdict.Accepted>(new WinCheck(Levels.Value).Judge(record));
        }

        [Fact]
        public void GetLeague_s_body_holds_whether_it_asks_for_the_month_under_the_month_parameter()
        {
            Assert.Equal("{\"params\":{\"month\":true}}", ModuleCall.GetLeague(true).Body);
            Assert.Equal("{\"params\":{\"month\":false}}", ModuleCall.GetLeague(false).Body);
        }

        [Fact]
        public void ChooseSign_s_body_holds_the_sign_s_name_or_none_under_the_sign_parameter()
        {
            Assert.Equal("{\"params\":{\"sign\":\"snail\"}}", ModuleCall.ChooseSign(Option.Some(PlayerSign.Snail)).Body);
            Assert.Equal("{\"params\":{\"sign\":\"none\"}}", ModuleCall.ChooseSign(Option.None<PlayerSign>()).Body);
        }

        [Fact]
        public void DeleteMyData_s_GetDaily_s_and_LeaveLeague_s_bodies_hold_no_parameter()
        {
            Assert.Equal("{\"params\":{}}", ModuleCall.DeleteMyData().Body);
            Assert.Equal("{\"params\":{}}", ModuleCall.GetDaily().Body);
            Assert.Equal("{\"params\":{}}", ModuleCall.LeaveLeague().Body);
        }

        /// <summary>The games of before the parameter send none, and Cloud Code then takes its default.</summary>
        [Fact]
        public void A_GetDaily_that_only_looks_says_so_and_without_the_parameter_the_module_opens_the_day()
        {
            ParameterInfo look = typeof(CoveredLotCloudModule).GetMethod(ModuleCall.GetDailyFunction)!.GetParameters()[1];

            Assert.Equal("{\"params\":{\"look\":true}}", ModuleCall.LookAtDaily().Body);
            Assert.Equal(ModuleAddress + "GetDaily", ModuleCall.LookAtDaily().AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal((ModuleCall.LookParameter, false), (look.Name, look.DefaultValue));
        }

        [Fact]
        public void The_duels_bodies_hold_the_record_the_duel_s_id_a_friend_s_code_or_no_parameter()
        {
            ActionRecord<Exit> record = WonLevelOneRecord() with { Mode = PlayMode.Competitive };
            DuelId duel = DuelId.Parse(DuelHex).TryGet(out DuelId? parsed) ? parsed : throw new XunitException(DuelHex + " is no duel's id.");

            JObject parameters = Assert.IsType<JObject>(JObject.Parse(ModuleCall.SubmitDuel(record).Body)["params"]);

            Assert.Equal(new[] { ModuleCall.RecordParameter }, parameters.Properties().Select(member => member.Name));
            Assert.Equal(RecordJson.Write(record, ExitJson.Instance), parameters.Value<string>(ModuleCall.RecordParameter));
            Assert.Equal("{\"params\":{}}", ModuleCall.StartDuel().Body);
            Assert.Equal("{\"params\":{}}", ModuleCall.CreateFriendDuel().Body);
            Assert.Equal("{\"params\":{\"code\":\"" + CodeText + "\"}}", ModuleCall.JoinFriendDuel(Code()).Body);
            Assert.Equal("{\"params\":{}}", ModuleCall.GetDuels().Body);
            Assert.Equal("{\"params\":{\"duel\":\"" + DuelHex + "\"}}", ModuleCall.GetDuel(duel).Body);
            Assert.Equal("{\"params\":{\"duel\":\"" + DuelHex + "\"}}", ModuleCall.BlockOpponent(duel).Body);
            Assert.Equal("{\"params\":{\"duel\":\"" + DuelHex + "\",\"line\":\"that-was-tight\"}}", ModuleCall.SayLine(duel, DuelLine.ThatWasTight).Body);
            Assert.Equal("{\"params\":{}}", ModuleCall.GetRatingBoard().Body);
        }

        [Fact]
        public void KeepProgress_s_body_holds_the_copy_as_ProgressCopyJson_writes_it_and_GetProgress_s_no_parameter()
        {
            string copy = SampleCopies.Text(next: 2, stars: "32", unaided: "11");

            JObject parameters = Assert.IsType<JObject>(JObject.Parse(ModuleCall.KeepProgress(SampleCopies.Read(copy)).Body)["params"]);

            Assert.Equal(new[] { ModuleCall.CopyParameter }, parameters.Properties().Select(member => member.Name));
            Assert.Equal(copy, parameters.Value<string>(ModuleCall.CopyParameter));
            Assert.Equal("{\"params\":{}}", ModuleCall.GetProgress().Body);
        }

        [Fact]
        public void Each_call_goes_to_its_function_in_the_project_s_module()
        {
            Assert.Equal(ModuleAddress + "SubmitWin", ModuleCall.SubmitWin(WonLevelOneRecord()).AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "DeleteMyData", ModuleCall.DeleteMyData().AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "GetDaily", ModuleCall.GetDaily().AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "SubmitDaily", ModuleCall.SubmitDaily(WonLevelOneRecord() with { Mode = PlayMode.DailyProof }).AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "GetLeague", ModuleCall.GetLeague(true).AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "LeaveLeague", ModuleCall.LeaveLeague().AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "ChooseSign", ModuleCall.ChooseSign(Option.Some(PlayerSign.Cup)).AddressIn(ProjectId, GameModule.Tests));
            DuelId duel = DuelId.Parse(DuelHex).TryGet(out DuelId? parsed) ? parsed : throw new XunitException(DuelHex + " is no duel's id.");
            Assert.Equal(ModuleAddress + "StartDuel", ModuleCall.StartDuel().AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "CreateFriendDuel", ModuleCall.CreateFriendDuel().AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "JoinFriendDuel", ModuleCall.JoinFriendDuel(Code()).AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "SubmitDuel", ModuleCall.SubmitDuel(WonLevelOneRecord() with { Mode = PlayMode.Competitive }).AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "GetDuels", ModuleCall.GetDuels().AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "GetDuel", ModuleCall.GetDuel(duel).AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "BlockOpponent", ModuleCall.BlockOpponent(duel).AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "SayLine", ModuleCall.SayLine(duel, DuelLine.Thanks).AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "GetRatingBoard", ModuleCall.GetRatingBoard().AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "GetProgress", ModuleCall.GetProgress().AddressIn(ProjectId, GameModule.Tests));
            Assert.Equal(ModuleAddress + "KeepProgress", ModuleCall.KeepProgress(SampleCopies.Read(SampleCopies.Text())).AddressIn(ProjectId, GameModule.Tests));
        }

        [Fact]
        public void The_same_call_goes_to_the_module_that_the_game_calls()
        {
            Assert.Equal(
                "https://cloud-code.services.api.unity.com/v1/projects/project-of-the-test/modules/CoveredLotLive/GetDaily",
                ModuleCall.GetDaily().AddressIn(ProjectId, GameModule.Players));
        }

        [Fact]
        public void The_module_offers_exactly_its_twenty_one_functions_with_the_parameters_the_calls_fill()
        {
            MethodInfo[] functions = FunctionsOf(typeof(CoveredLotCloudModule));

            Assert.Equal(
                new[]
                {
                    ModuleCall.BlockOpponentFunction + "(IExecutionContext, String " + ModuleCall.DuelParameter + ")",
                    ModuleCall.ChooseSignFunction + "(IExecutionContext, String " + ModuleCall.SignParameter + ")",
                    DuelCleanup.FunctionName + "(IExecutionContext)",
                    LeagueCleanup.FunctionName + "(IExecutionContext)",
                    ModuleCall.CreateFriendDuelFunction + "(IExecutionContext)",
                    ModuleCall.DeleteMyDataFunction + "(IExecutionContext)",
                    RequestedDeletions.FunctionName + "(IExecutionContext)",
                    ModuleCall.GetDailyFunction + "(IExecutionContext, Boolean " + ModuleCall.LookParameter + ")",
                    ModuleCall.GetDuelFunction + "(IExecutionContext, String " + ModuleCall.DuelParameter + ")",
                    ModuleCall.GetDuelsFunction + "(IExecutionContext)",
                    ModuleCall.GetLeagueFunction + "(IExecutionContext, Boolean " + ModuleCall.MonthParameter + ")",
                    ModuleCall.GetProgressFunction + "(IExecutionContext)",
                    ModuleCall.GetRatingBoardFunction + "(IExecutionContext)",
                    ModuleCall.JoinFriendDuelFunction + "(IExecutionContext, String " + ModuleCall.CodeParameter + ")",
                    ModuleCall.KeepProgressFunction + "(IExecutionContext, String " + ModuleCall.CopyParameter + ")",
                    ModuleCall.LeaveLeagueFunction + "(IExecutionContext)",
                    ModuleCall.SayLineFunction + "(IExecutionContext, String " + ModuleCall.DuelParameter + ", String " + ModuleCall.LineParameter + ")",
                    ModuleCall.StartDuelFunction + "(IExecutionContext)",
                    ModuleCall.SubmitDailyFunction + "(IExecutionContext, String " + ModuleCall.RecordParameter + ")",
                    ModuleCall.SubmitDuelFunction + "(IExecutionContext, String " + ModuleCall.RecordParameter + ")",
                    ModuleCall.SubmitWinFunction + "(IExecutionContext, String " + ModuleCall.RecordParameter + ")",
                },
                functions.Select(Signature));
            Assert.Equal(functions.Select(function => function.Name), functions.Select(FunctionName));
        }

        [Fact]
        public void The_players_module_offers_the_same_functions_but_SubmitWin_which_the_game_never_calls()
        {
            IEnumerable<string> expected = FunctionsOf(typeof(CoveredLotCloudModule))
                .Where(function => function.Name != ModuleCall.SubmitWinFunction)
                .Select(Signature);

            Assert.Equal(expected, FunctionsOf(typeof(PlayersModule)).Select(Signature));
        }

        [Fact]
        public void Each_module_s_assembly_and_the_deploy_script_s_archive_carry_the_module_s_name()
        {
            string deployScript = File.ReadAllText(RepositoryLayout.FullPath("tools/cloud-deploy.sh"));

            Assert.Equal(GameModules.NameOf(GameModule.Tests), typeof(CoveredLotCloudModule).Assembly.GetName().Name);
            Assert.Equal(GameModules.NameOf(GameModule.Players), typeof(PlayersModule).Assembly.GetName().Name);
            Assert.Contains("\nmodule=" + GameModules.TestsName + "\n", deployScript, StringComparison.Ordinal);
            Assert.Contains("\n  module=" + GameModules.PlayersName + "\n", deployScript, StringComparison.Ordinal);
            Assert.Contains("/artifacts/local/cloud/$module.ccm\"", deployScript, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("close-leagues", LeagueCleanup.FunctionName, "5")]
        [InlineData("clean-duels", DuelCleanup.FunctionName, "17 29 41 53")]
        [InlineData("delete-players", RequestedDeletions.FunctionName, "35")]
        public void A_schedule_s_triggers_call_its_function_in_each_module_at_its_minutes_and_players_are_denied_it(string name, string function, string minutes)
        {
            string schedulePath = "cloud/" + name + ".sched";
            string rulePath = "cloud/players-cannot-" + name + ".ac";
            JObject schedule = JObject.Parse(File.ReadAllText(RepositoryLayout.FullPath(schedulePath)));
            JObject rule = JObject.Parse(File.ReadAllText(RepositoryLayout.FullPath(rulePath)));

            Assert.Equal(
                minutes.Split(' ').Select(minute =>
                    "{\"EventName\":\"" + name + "\",\"Type\":\"recurring\",\"Schedule\":\"" + minute + " * * * *\",\"PayloadVersion\":1,\"Payload\":\"{}\"}"),
                ((JObject)schedule["Configs"]!).Properties().Select(fired => fired.Value.ToString(Newtonsoft.Json.Formatting.None)));
            AssertTriggerCalls(name, GameModules.TestsName + "/" + function, name);
            AssertTriggerCalls(name, GameModules.PlayersName + "/" + function, name + "-live");
            JObject denied = (JObject)Assert.Single((JArray)rule["Statements"]!);
            Assert.Equal("Deny", (string?)denied["Effect"]);
            Assert.Equal("Player", (string?)denied["Principal"]);
            Assert.Equal("urn:ugs:cloud-code:/v1/projects/*/modules/*/" + function, (string?)denied["Resource"]);
            Assert.Equal("deny_players_" + name.Replace('-', '_'), (string?)denied["Sid"]);
            Assert.Equal(new[] { true, true }, new[] { rulePath, schedulePath }.Select(IsDeployedIn("shared_files")));
            Assert.Equal((true, false), (IsDeployedIn("tests_files")("cloud/" + name + ".tr"), IsDeployedIn("live_files")("cloud/" + name + ".tr")));
            Assert.Equal((false, true), (IsDeployedIn("tests_files")("cloud/" + name + "-live.tr"), IsDeployedIn("live_files")("cloud/" + name + "-live.tr")));
        }

        /// <summary>
        /// Unity lets a schedule fire at most once an hour, and a module nobody calls for a quarter of an hour starts anew at
        /// the next call, which the first production runs of the duels saw take 13 seconds.
        /// </summary>
        [Fact]
        public void The_schedules_together_call_the_module_at_least_every_twelve_minutes_so_that_it_never_goes_cold()
        {
            int[] minutes = Directory.GetFiles(RepositoryLayout.FullPath("cloud"), "*.sched")
                .SelectMany(file => ((JObject)JObject.Parse(File.ReadAllText(file))["Configs"]!).Properties())
                .Select(fired => (string)fired.Value["Schedule"]!)
                .Select(schedule => int.Parse(schedule[..schedule.IndexOf(' ', StringComparison.Ordinal)], CultureInfo.InvariantCulture))
                .Order()
                .ToArray();

            Assert.Equal(new[] { 5, 17, 29, 35, 41, 53 }, minutes);
            Assert.All(minutes.Zip(minutes.Skip(1).Append(minutes[0] + 60)), pair => Assert.InRange(pair.Second - pair.First, 1, 12));
        }

        [Fact]
        public void Only_a_call_without_a_player_is_the_schedule_s()
        {
            var scheduled = new CallContext(playerId: string.Empty);

            Assert.Same(scheduled, ScheduledCall.Of(scheduled));
            Assert.Throws<InvalidOperationException>(() => ScheduledCall.Of(new CallContext(playerId: "player-of-the-test")));
        }

        /// <summary>The trigger file has one trigger, of the file's name, which calls the function when the schedule's event is fired.</summary>
        private static void AssertTriggerCalls(string schedule, string function, string trigger)
        {
            JObject file = JObject.Parse(File.ReadAllText(RepositoryLayout.FullPath("cloud/" + trigger + ".tr")));

            JObject called = (JObject)Assert.Single((JArray)file["Configs"]!);
            Assert.Equal(trigger, (string?)called["Name"]);
            Assert.Equal("com.unity.services.scheduler." + schedule + ".v1", (string?)called["EventType"]);
            Assert.Equal("cloud-code", (string?)called["ActionType"]);
            Assert.Equal("urn:ugs:cloud-code:" + function, (string?)called["ActionUrn"]);
            Assert.Null(called["ActionScopeType"]);
            Assert.Null(called["Filter"]);
        }

        /// <summary>Tells of a file whether it stands in the deploy script's list of the name.</summary>
        private static Func<string, bool> IsDeployedIn(string list)
        {
            string script = File.ReadAllText(RepositoryLayout.FullPath("tools/cloud-deploy.sh"));
            int start = script.IndexOf("\n" + list + "=(", StringComparison.Ordinal);
            Assert.True(start >= 0, "The deploy script has no list " + list + ".");
            string[] files = script[(start + list.Length + 3)..script.IndexOf(")\n", start, StringComparison.Ordinal)]
                .Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            return file => files.Contains(file, StringComparer.Ordinal);
        }

        /// <summary>The module's functions, in the order of their names.</summary>
        private static MethodInfo[] FunctionsOf(Type module) =>
            module.GetMethods()
                .Where(method => method.GetCustomAttribute<CloudCodeFunctionAttribute>() != null)
                .OrderBy(method => method.Name, StringComparer.Ordinal)
                .ToArray();

        /// <summary>
        /// The function as Cloud Code calls it: its name, then its parameters' types, the first being the call's context, and
        /// the names that the call's body gives the others.
        /// </summary>
        private static string Signature(MethodInfo function) =>
            FunctionName(function) + "(" + string.Join(", ", function.GetParameters().Select(parameter =>
                parameter.Position == 0 ? parameter.ParameterType.Name : parameter.ParameterType.Name + " " + parameter.Name)) + ")";

        /// <summary>The name Cloud Code calls the function by: its attribute's argument.</summary>
        private static string? FunctionName(MethodInfo function) =>
            function.GetCustomAttributesData()
                .Single(attribute => attribute.AttributeType == typeof(CloudCodeFunctionAttribute))
                .ConstructorArguments[0].Value as string;

        private static FriendCode Code() =>
            FriendCode.Parse(CodeText).TryGet(out FriendCode? code) ? code : throw new XunitException(CodeText + " is no friend duel's code.");

        /// <summary>The record of form A's Level 1 won along its par path.</summary>
        private static ActionRecord<Exit> WonLevelOneRecord()
        {
            CatalogueEntry levelOne = ShippedCatalogue.Entries(TestForm.A)[1];
            var session = new GameSession(levelOne);
            foreach (Exit exit in ParPath(levelOne))
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.IsType<Outcome.Won>(session.Outcome);
            return session.Record.TryGet(out ActionRecord<Exit>? record)
                ? record
                : throw new XunitException(CatalogueDescriptions.Entry(levelOne) + " makes no record.");
        }

        private static ReadOnlyArray<Exit> ParPath(CatalogueEntry entry) =>
            LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new XunitException("No par path through " + CatalogueDescriptions.Entry(entry) + ".");
    }
}
