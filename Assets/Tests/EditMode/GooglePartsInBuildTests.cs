using System.Xml.Linq;
using CoveredLot.EditorTools;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEditor;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// Google Play's billing, Google's ads and Google Play Games are in the builds that are asked to hold them alone (P15 items
    /// 5 to 7), by what Unity answers for the plugins as it gathers a build's; and one with the ads, or with Google Play Games,
    /// names the game to Google.
    /// </summary>
    [HostileCulture]
    public sealed class GooglePartsInBuildTests
    {
        private const GoogleParts All = GoogleParts.Billing | GoogleParts.Ads | GoogleParts.PlayGames;

        [TearDown]
        public void NoBuildHoldsAny() => GooglePartsInBuild.Held = GoogleParts.None;

        [TestCase(GooglePartsInBuild.BillingLibrary, GoogleParts.Billing)]
        [TestCase(GooglePartsInBuild.AdsLibrary, GoogleParts.Ads)]
        [TestCase(GooglePartsInBuild.PlayGamesLibrary, GoogleParts.PlayGames)]
        public void Each_part_of_Google_s_is_in_no_build_but_one_that_is_to_hold_it(string path, GoogleParts part)
        {
            PluginImporter library = LeftOutUnlessHeld(path);

            Assert.That(library.GetCompatibleWithPlatform(BuildTarget.Android), Is.True, "a plugin of Android's");
            Assert.That(library.ShouldIncludeInBuild(), Is.False, "in a build that is asked to hold none");
            GooglePartsInBuild.Held = All & ~part;
            Assert.That(library.ShouldIncludeInBuild(), Is.False, "in one that is to hold the others");
            GooglePartsInBuild.Held = part;
            Assert.That(library.ShouldIncludeInBuild(), Is.True, "in the one that is to hold it");
            GooglePartsInBuild.Held = All;
            Assert.That(library.ShouldIncludeInBuild(), Is.True, "in one that is to hold all");
        }

        [Test]
        public void A_build_with_any_part_carries_what_Google_s_libraries_say_of_the_software_of_others()
        {
            PluginImporter library = LeftOutUnlessHeld(GooglePartsInBuild.NoticesLibrary);

            Assert.That(library.ShouldIncludeInBuild(), Is.False, "in a build that is asked to hold none");
            foreach (GoogleParts parts in new[] { GoogleParts.Billing, GoogleParts.Ads, GoogleParts.PlayGames, All })
            {
                GooglePartsInBuild.Held = parts;
                Assert.That(library.ShouldIncludeInBuild(), Is.True, "in one with " + parts);
            }
        }

        [Test]
        public void The_manifest_names_the_app_where_Google_s_library_reads_it()
        {
            XElement manifest = XElement.Parse("<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"><application><activity /></application></manifest>");

            GoogleAdsManifest.NameTheApp(manifest, "the app's id");

            XNamespace android = "http://schemas.android.com/apk/res/android";
            XElement named = manifest.Element("application")?.Element("meta-data") ?? throw new AssertionException("The application names nothing.");
            Assert.That((string?)named.Attribute(android + "name"), Is.EqualTo("com.google.android.gms.ads.APPLICATION_ID"));
            Assert.That((string?)named.Attribute(android + "value"), Is.EqualTo("the app's id"));
        }

        /// <summary>The first digit as its escape, so that Android reads the id as a text; tools/check-play-games.sh reads it from an APK.</summary>
        [Test]
        public void The_manifest_names_the_game_to_Google_Play_Games_by_a_text_of_digits()
        {
            XElement manifest = XElement.Parse("<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"><application /></manifest>");

            PlayGamesManifest.NameTheGame(manifest, "734000000012");

            XNamespace android = "http://schemas.android.com/apk/res/android";
            XElement named = manifest.Element("application")?.Element("meta-data") ?? throw new AssertionException("The application names nothing.");
            Assert.That((string?)named.Attribute(android + "name"), Is.EqualTo("com.google.android.gms.games.APP_ID"));
            Assert.That((string?)named.Attribute(android + "value"), Is.EqualTo("\\u003734000000012"));
        }

        /// <summary>The library at the path, once the editor has been told what to leave out.</summary>
        private static PluginImporter LeftOutUnlessHeld(string path)
        {
            GooglePartsInBuild.LeaveOutWhatIsNotHeld();
            return AssetImporter.GetAtPath(path) as PluginImporter ?? throw new AssertionException("Unity takes the library for no plugin.");
        }
    }
}
