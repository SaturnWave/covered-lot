using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// No release build holds the game bot (Q160). Unity's own list of the assemblies a player build compiles, for a
    /// release build, holds the game's assemblies and not the Bot's, whose define constraint asks for the editor or a
    /// development build, and no assembly in it compiles against the engine's bot DLL. The same list for a development
    /// build holds the Bot, compiled against that DLL, so the name and the reference the test looks for are the ones Unity
    /// gives them, and the phone's bot run has its code. The list is the one the build itself compiles from, worked out
    /// with the player's defines, so the test needs no compile: a compile of the player's scripts took five minutes and
    /// more on the slow disk, since Unity compiles every editor script again first. The engine's bot DLL carries the same
    /// constraint in its import settings, so a release build copies it into no player either.
    /// </summary>
    [HostileCulture]
    public sealed class ReleaseHoldsNoBotTests
    {
        private const string BotAssembly = "CoveredLot.Bot";
        private const string BotDllName = "PuzzleCore.Bot.dll";
        private const string BotDll = "Assets/Generated/PuzzleCore/" + BotDllName;
        private const string DevelopmentOnly = "UNITY_EDITOR || DEVELOPMENT_BUILD";

        /// <summary>Assemblies every player of the game holds, which show that the list is a player's.</summary>
        private static readonly string[] GameAssemblies = { "CoveredLot.Core", "CoveredLot.Client" };

        [Test]
        public void The_editor_compiles_the_bot_under_its_name()
        {
            Assert.That(NamesOf(CompilationPipeline.GetAssemblies(AssembliesType.Editor)), Does.Contain(BotAssembly));
        }

        [Test]
        public void A_release_builds_player_assemblies_hold_the_game_and_none_is_or_compiles_against_the_bot()
        {
            Assembly[] release = PlayerAssemblies(development: false);

            Assert.That(NamesOf(release), Is.SupersetOf(GameAssemblies), "a release build's list holds the game");
            Assert.That(NamesOf(release), Does.Not.Contain(BotAssembly), "a release build's list holds the Bot");
            Assert.That(NamesOf(release.Where(CompilesAgainstTheEnginesBot)), Is.Empty,
                "the release build's assemblies that compile against " + BotDllName);
        }

        [Test]
        public void A_development_builds_player_assemblies_hold_the_bot_and_only_it_compiles_against_the_engines_bot()
        {
            Assembly[] development = PlayerAssemblies(development: true);

            Assert.That(NamesOf(development), Is.SupersetOf(GameAssemblies), "a development build's list holds the game");
            Assert.That(NamesOf(development), Does.Contain(BotAssembly), "a development build's list holds the Bot");
            Assert.That(NamesOf(development.Where(CompilesAgainstTheEnginesBot)), Is.EqualTo(new[] { BotAssembly }),
                "the development build's assemblies that compile against " + BotDllName);
        }

        [Test]
        public void The_engines_bot_dll_is_imported_for_the_editor_and_development_builds_only()
        {
            var importer = (PluginImporter)AssetImporter.GetAtPath(BotDll);

            Assert.That(importer.DefineConstraints, Is.EqualTo(new[] { DevelopmentOnly }));
        }

        /// <summary>
        /// The assemblies a player build of the kind compiles, without the test assemblies, as Unity works them out from the
        /// build settings. The build settings' development flag is put back as it was; the active build target is left alone.
        /// </summary>
        private static Assembly[] PlayerAssemblies(bool development)
        {
            bool before = EditorUserBuildSettings.development;
            try
            {
                EditorUserBuildSettings.development = development;
                return CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies);
            }
            finally
            {
                EditorUserBuildSettings.development = before;
            }
        }

        /// <summary>Whether the assembly names the engine's bot DLL among the precompiled DLLs it compiles against.</summary>
        private static bool CompilesAgainstTheEnginesBot(Assembly assembly) =>
            assembly.compiledAssemblyReferences.Any(path => Path.GetFileName(path) == BotDllName);

        private static List<string> NamesOf(IEnumerable<Assembly> assemblies) => assemblies.Select(assembly => assembly.name).ToList();
    }
}
