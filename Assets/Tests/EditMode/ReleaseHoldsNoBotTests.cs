using System.IO;
using System.Linq;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEditor.Compilation;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// No release build holds the game bot (Q160). Unity's compile of the player's scripts for Android without the
    /// development option, as the release build makes it, holds the game's assemblies and not the Bot's, whose define
    /// constraint asks for the editor or a development build; the same compile with the development option holds the Bot,
    /// so the name the test looks for is the one Unity gives it in a player, and the phone's bot run has its code. The
    /// engine's bot DLL, which only the Bot names, carries the same constraint in its import settings, so a release build
    /// copies it into no player either.
    /// </summary>
    [HostileCulture]
    public sealed class ReleaseHoldsNoBotTests
    {
        private const string BotAssembly = "CoveredLot.Bot";
        private const string BotDll = "Assets/Generated/PuzzleCore/PuzzleCore.Bot.dll";
        private const string DevelopmentOnly = "UNITY_EDITOR || DEVELOPMENT_BUILD";

        /// <summary>Assemblies every player of the game holds, which show that the release compile compiled the game.</summary>
        private static readonly string[] GameAssemblies = { "CoveredLot.Core.dll", "CoveredLot.Client.dll" };

        private string _output = string.Empty;

        [SetUp]
        public void NameTheCompilesFolder() => _output = Path.Combine(Path.GetTempPath(), "covered-lot-release-compile-" + System.Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TakeTheCompileAway()
        {
            if (Directory.Exists(_output))
            {
                Directory.Delete(_output, recursive: true);
            }
        }

        [Test]
        public void A_release_compile_of_the_players_scripts_for_Android_holds_the_game_and_not_the_bot()
        {
            Assert.That(CompilationPipeline.GetAssemblies(AssembliesType.Editor).Select(assembly => assembly.name), Does.Contain(BotAssembly),
                "the editor compiles the Bot under this name");

            ScriptCompilationResult release = PlayerBuildInterface.CompilePlayerScripts(AndroidCompile(ScriptCompilationOptions.None), _output);

            Assert.That(release.assemblies, Is.SupersetOf(GameAssemblies), "the release compile compiled the game");
            Assert.That(release.assemblies, Does.Not.Contain(BotAssembly + ".dll"), "the release compile holds the Bot");
        }

        [Test]
        public void A_development_compile_of_the_players_scripts_for_Android_holds_the_bot()
        {
            ScriptCompilationResult development = PlayerBuildInterface.CompilePlayerScripts(AndroidCompile(ScriptCompilationOptions.DevelopmentBuild), _output);

            Assert.That(development.assemblies, Is.SupersetOf(GameAssemblies), "the development compile compiled the game");
            Assert.That(development.assemblies, Does.Contain(BotAssembly + ".dll"), "the development compile holds the Bot");
        }

        [Test]
        public void The_engines_bot_dll_is_imported_for_the_editor_and_development_builds_only()
        {
            var importer = (PluginImporter)AssetImporter.GetAtPath(BotDll);

            Assert.That(importer.DefineConstraints, Is.EqualTo(new[] { DevelopmentOnly }));
        }

        private static ScriptCompilationSettings AndroidCompile(ScriptCompilationOptions options) =>
            new() { target = BuildTarget.Android, group = BuildTargetGroup.Android, options = options };
    }
}
