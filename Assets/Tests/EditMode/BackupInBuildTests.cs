using CoveredLot.EditorTools;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEditor;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// What each build has Android back up (Q114, Q131), by what Unity answers for the two libraries as it gathers a
    /// build's plugins.
    /// </summary>
    [HostileCulture]
    public sealed class BackupInBuildTests
    {
        [TearDown]
        public void TheNextBuildIsNoRelease() => BackupInBuild.KeepsAllOnThePhone = false;

        [Test]
        public void A_build_has_the_player_s_progress_backed_up_and_the_one_that_keeps_all_on_the_phone_has_nothing()
        {
            BackupInBuild.PutOneIn();
            (bool OfProgress, bool OfNothing) others = LibrariesIn();
            BackupInBuild.KeepsAllOnThePhone = true;
            (bool OfProgress, bool OfNothing) release = LibrariesIn();

            Assert.That(others, Is.EqualTo((true, false)), "a build that is not the release");
            Assert.That(release, Is.EqualTo((false, true)), "the release build");
        }

        private static (bool OfProgress, bool OfNothing) LibrariesIn() =>
            (IsIn(BackupInBuild.ProgressLibrary), IsIn(BackupInBuild.NothingLibrary));

        private static bool IsIn(string path)
        {
            var library = AssetImporter.GetAtPath(path) as PluginImporter ?? throw new AssertionException("Unity takes " + path + " for no plugin.");
            Assert.That(library.GetCompatibleWithPlatform(BuildTarget.Android), Is.True, path + " is a plugin of Android's");

            return library.ShouldIncludeInBuild();
        }
    }
}
