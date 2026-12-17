using System;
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

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The phone's calls to the Cloud Code module (Q171, Q182). SubmitWin's and SubmitDaily's bodies hold, under the one
    /// parameter the module's functions take, the record as RecordJson writes it, and the module accepts the record a won
    /// Level 1 sends; DeleteMyData's and GetDaily's bodies hold no parameter; each call goes to its function in the
    /// project's module. The module offers exactly these four functions, under these names and with these parameters, and
    /// its assembly and the deploy script's archive carry the module's name, which Cloud Code takes from the archive.
    /// </summary>
    public sealed class ModuleCallTests
    {
        private const string ProjectId = "project-of-the-test";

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
        public void DeleteMyData_s_and_GetDaily_s_bodies_hold_no_parameter()
        {
            Assert.Equal("{\"params\":{}}", ModuleCall.DeleteMyData().Body);
            Assert.Equal("{\"params\":{}}", ModuleCall.GetDaily().Body);
        }

        [Fact]
        public void Each_call_goes_to_its_function_in_the_project_s_module()
        {
            Assert.Equal(ModuleAddress + "SubmitWin", ModuleCall.SubmitWin(WonLevelOneRecord()).AddressIn(ProjectId));
            Assert.Equal(ModuleAddress + "DeleteMyData", ModuleCall.DeleteMyData().AddressIn(ProjectId));
            Assert.Equal(ModuleAddress + "GetDaily", ModuleCall.GetDaily().AddressIn(ProjectId));
            Assert.Equal(ModuleAddress + "SubmitDaily", ModuleCall.SubmitDaily(WonLevelOneRecord() with { Mode = PlayMode.DailyProof }).AddressIn(ProjectId));
        }

        [Fact]
        public void The_module_offers_exactly_DeleteMyData_GetDaily_SubmitDaily_and_SubmitWin_with_the_parameters_the_calls_fill()
        {
            MethodInfo[] functions = typeof(CoveredLotCloudModule).GetMethods()
                .Where(method => method.GetCustomAttribute<CloudCodeFunctionAttribute>() != null)
                .OrderBy(method => method.Name, StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(
                new[] { ModuleCall.DeleteMyDataFunction, ModuleCall.GetDailyFunction, ModuleCall.SubmitDailyFunction, ModuleCall.SubmitWinFunction },
                functions.Select(FunctionName));
            Assert.Equal(functions.Select(function => function.Name), functions.Select(FunctionName));
            Assert.All(functions.Take(2), function => Assert.Equal(new[] { typeof(IExecutionContext) }, function.GetParameters().Select(parameter => parameter.ParameterType)));
            Assert.All(functions.Skip(2), function =>
            {
                Assert.Equal(new[] { typeof(IExecutionContext), typeof(string) }, function.GetParameters().Select(parameter => parameter.ParameterType));
                Assert.Equal(ModuleCall.RecordParameter, function.GetParameters()[1].Name);
            });
        }

        [Fact]
        public void The_module_s_assembly_and_the_deploy_script_s_archive_carry_the_module_s_name()
        {
            string deployScript = File.ReadAllText(RepositoryLayout.FullPath("tools/cloud-deploy.sh"));

            Assert.Equal(ModuleCall.ModuleName, typeof(CoveredLotCloudModule).Assembly.GetName().Name);
            Assert.Contains("/artifacts/local/cloud/" + ModuleCall.ModuleName + ".ccm\"", deployScript, StringComparison.Ordinal);
        }

        /// <summary>The name Cloud Code calls the function by: its attribute's argument.</summary>
        private static string? FunctionName(MethodInfo function) =>
            function.GetCustomAttributesData()
                .Single(attribute => attribute.AttributeType == typeof(CloudCodeFunctionAttribute))
                .ConstructorArguments[0].Value as string;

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
