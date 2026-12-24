using CoveredLot.EditorTools;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEditor;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>Google Play's billing is in the build that is asked to hold it alone (P15 item 6), by what Unity answers for the plugin as it gathers a build's.</summary>
    [HostileCulture]
    public sealed class GooglePlayInBuildTests
    {
        [TearDown]
        public void NoBuildHoldsIt() => GooglePlayInBuild.IsIn = false;

        [Test]
        public void Google_Play_s_billing_is_in_no_build_but_the_one_that_is_to_hold_it()
        {
            GooglePlayInBuild.LeaveOutUnlessItIsIn();
            var library = AssetImporter.GetAtPath(GooglePlayInBuild.Library) as PluginImporter ?? throw new AssertionException("Unity takes the library for no plugin.");

            Assert.That(library.GetCompatibleWithPlatform(BuildTarget.Android), Is.True, "a plugin of Android's");
            Assert.That(library.ShouldIncludeInBuild(), Is.False, "in a build that is not asked to hold it");
            GooglePlayInBuild.IsIn = true;
            Assert.That(library.ShouldIncludeInBuild(), Is.True, "in the one that is");
        }
    }
}
