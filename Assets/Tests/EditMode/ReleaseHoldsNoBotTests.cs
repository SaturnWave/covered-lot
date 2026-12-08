using System.Collections.Generic;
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
    /// development build; the same list for a development build holds the Bot, so the name the test looks for is the one
    /// Unity gives it, and the phone's bot run has its code. The list is the one the build itself compiles from, worked out
    /// with the player's defines, so the test needs no compile: a compile of the player's scripts took five minutes and
    /// more on the slow disk, since Unity compiles every editor script again first. The engine's bot DLL, which only the
    /// Bot names, carries the same constraint in its import settings, so a release build copies it into no player either.
    /// </summary>
    [HostileCulture]
    public sealed class ReleaseHoldsNoBotTests
    {
        private const string BotAssembly = "CoveredLot.Bot";
        private const string BotDll = "Assets/Generated/PuzzleCore/PuzzleCore.Bot.dll";
        private const string DevelopmentOnly = "UNITY_EDITOR || DEVELOPMENT_BUILD";

        /// <summary>Assemblies every player of the game holds, which show that the list is a player's.</summary>
        private static readonly string[] GameAssemblies = { "CoveredLot.Core", "CoveredLot.Client" };

        [Test]
        public void The_editor_compiles_the_bot_under_its_name()
        {
            Assert.That(NamesOf(AssembliesType.Editor), Does.Contain(BotAssembly));
        }

        [Test]
        public void A_release_builds_player_assemblies_hold_the_game_and_not_the_bot()
        {
            List<string> release = PlayerAssemblies(development: false);

            Assert.That(release, Is.SupersetOf(GameAssemblies), "a release build's list holds the game");
            Assert.That(release, Does.Not.Contain(BotAssembly), "a release build's list holds the Bot");
        }

        [Test]
        public void A_development_builds_player_assemblies_hold_the_bot()
        {
            List<string> development = PlayerAssemblies(development: true);

            Assert.That(development, Is.SupersetOf(GameAssemblies), "a development build's list holds the game");
            Assert.That(development, Does.Contain(BotAssembly), "a development build's list holds the Bot");
        }

        [Test]
        public void The_engines_bot_dll_is_imported_for_the_editor_and_development_builds_only()
        {
            var importer = (PluginImporter)AssetImporter.GetAtPath(BotDll);

            Assert.That(importer.DefineConstraints, Is.EqualTo(new[] { DevelopmentOnly }));
        }

        /// <summary>
        /// The names of the assemblies a player build of the kind compiles, without the test assemblies, as Unity works them
        /// out from the build settings; the build settings' development flag is put back as it was.
        /// </summary>
        private static List<string> PlayerAssemblies(bool development)
        {
            bool before = EditorUserBuildSettings.development;
            try
            {
                EditorUserBuildSettings.development = development;
                return NamesOf(AssembliesType.PlayerWithoutTestAssemblies);
            }
            finally
            {
                EditorUserBuildSettings.development = before;
            }
        }

        private static List<string> NamesOf(AssembliesType type) => CompilationPipeline.GetAssemblies(type).Select(assembly => assembly.name).ToList();
    }
}
