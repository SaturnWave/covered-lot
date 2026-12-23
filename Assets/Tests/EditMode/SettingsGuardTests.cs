using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CoveredLot.Core;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The project settings that design section 12 pins in Unity, read through the editor's own APIs (PlayerSettings,
    /// EditorBuildSettings, Application): every row whose "Pinned by" names this guard, the editor version, and Main as the
    /// only scene in the build. ProjectSetup.Apply writes all of them but the API compatibility level, which the template
    /// already holds, and the editor version; the .NET UnityProjectFilesTests pin the rows that the YAML shows plainly. A
    /// failure names the setting and both values.
    /// </summary>
    [HostileCulture]
    public sealed class SettingsGuardTests
    {
        private const string MainScenePath = "Assets/CoveredLot/Scenes/Main.unity";

        /// <summary>The main manifest template that Player Settings' Custom Main Manifest makes the build use (Q176).</summary>
        private const string MainManifestPath = "Assets/Plugins/Android/AndroidManifest.xml";

        /// <summary>The game's own activity, a Java source plug-in (Q176).</summary>
        private const string ActivitySourcePath = "Assets/Plugins/Android/CoveredLotActivity.java";

        /// <summary>The provider that lends the picture a player shares, a Java source plug-in too (Q199).</summary>
        private const string ProviderSourcePath = "Assets/Plugins/Android/SharedPicture.java";

        private static readonly XNamespace AndroidNamespace = "http://schemas.android.com/apk/res/android";

        /// <summary>A Java source's package statement, from the start of a line.</summary>
        private static readonly Regex JavaPackage = new(@"^package\s+([A-Za-z0-9_.]+)\s*;", RegexOptions.Multiline | RegexOptions.CultureInvariant);

        /// <summary>A Java source's top-level public class, from the start of a line, final or not.</summary>
        private static readonly Regex JavaPublicClass = new(@"^public\s+(?:final\s+)?class\s+([A-Za-z0-9_]+)", RegexOptions.Multiline | RegexOptions.CultureInvariant);

        /// <summary>
        /// Q176: Auto Rotation, which Unity writes into the manifest as fullUser once a portrait side and a landscape side are
        /// allowed; the game's own activity keeps every phone upright.
        /// </summary>
        [Test]
        public void The_default_orientation_is_auto_rotation()
        {
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.AutoRotation), "PlayerSettings.defaultInterfaceOrientation");
        }

        /// <summary>
        /// All four, so the manifest says fullUser rather than a portrait-only or landscape-only value; all four is also
        /// Unity's workaround for UUM-99058, a Pixel 9 Pro Fold that fills its unfolded screen only after a restart.
        /// </summary>
        [Test]
        public void Every_orientation_is_allowed()
        {
            var allowed = new (string Setting, bool Value)[]
            {
                ("PlayerSettings.allowedAutorotateToPortrait", PlayerSettings.allowedAutorotateToPortrait),
                ("PlayerSettings.allowedAutorotateToPortraitUpsideDown", PlayerSettings.allowedAutorotateToPortraitUpsideDown),
                ("PlayerSettings.allowedAutorotateToLandscapeLeft", PlayerSettings.allowedAutorotateToLandscapeLeft),
                ("PlayerSettings.allowedAutorotateToLandscapeRight", PlayerSettings.allowedAutorotateToLandscapeRight),
            };

            Assert.That(allowed.Where(orientation => !orientation.Value).Select(orientation => orientation.Setting), Is.Empty,
                "the orientations not allowed");
        }

        /// <summary>User follows the user's rotation lock; Sensor would write fullSensor, which turns the screen whatever the lock says.</summary>
        [Test]
        public void Turning_follows_the_users_rotation_lock()
        {
            Assert.That(PlayerSettings.Android.autoRotationBehavior, Is.EqualTo(AndroidAutoRotationBehavior.User),
                "PlayerSettings.Android.autoRotationBehavior");
        }

        /// <summary>
        /// The main manifest template launches the game's own activity, named as its Java source declares itself, and keeps
        /// what Unity's template gives its GameActivity: the theme, the launcher intent and both meta-data. Unity writes the
        /// orientation and the configuration changes only into an activity marked unityplayer.UnityActivity, and gives a
        /// renamed one no theme of its own. The .NET UnityProjectFilesTests pin the switch that makes the build use the
        /// template.
        /// </summary>
        [Test]
        public void The_main_manifest_launches_the_games_own_activity()
        {
            XElement activity = XDocument.Load(MainManifestPath).Descendants("activity").Single();
            XElement filter = activity.Elements("intent-filter").Single();

            Assert.That(Android(activity, "name"), Is.EqualTo(JavaClassName(ActivitySourcePath)), "the activity's name against " + ActivitySourcePath);
            Assert.That(Android(activity, "theme"), Is.EqualTo("@style/BaseUnityGameActivityTheme"), "the activity's theme");
            Assert.That(filter.Elements("action").Select(action => Android(action, "name")), Is.EqualTo(new[] { "android.intent.action.MAIN" }),
                "the intent filter's actions");
            Assert.That(filter.Elements("category").Select(category => Android(category, "name")),
                Is.EqualTo(new[] { "android.intent.category.LAUNCHER" }), "the intent filter's categories");
            Assert.That(activity.Elements("meta-data").Select(data => Android(data, "name") + "=" + Android(data, "value")),
                Is.EqualTo(new[] { "unityplayer.UnityActivity=true", "android.app.lib_name=game" }), "the activity's meta-data");
        }

        /// <summary>
        /// The activity's Java source and the provider's go into the Android build. One left off for Android would leave the
        /// manifest naming a class the APK does not hold: the build passes, and the game fails at launch.
        /// </summary>
        [TestCase(ActivitySourcePath)]
        [TestCase(ProviderSourcePath)]
        public void Each_Java_source_the_manifest_names_is_built_for_android(string source)
        {
            if (AssetImporter.GetAtPath(source) is not PluginImporter importer)
            {
                Assert.Fail(source + " is not imported as a plug-in");
                return;
            }

            Assert.That(importer.GetCompatibleWithPlatform(BuildTarget.Android), Is.True, source + " is built for Android");
        }

        /// <summary>
        /// Section 12's value, written out: ProjectSetup writes Copy.GameTitle, so a comparison with that constant alone would
        /// pass a changed title too. The title the game shows must still be the product name.
        /// </summary>
        [Test]
        public void The_product_name_is_Covered_Lot_the_title_the_game_shows()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo("Covered Lot"), "PlayerSettings.productName");
            Assert.That(Copy.GameTitle, Is.EqualTo(PlayerSettings.productName), "Copy.GameTitle, the title the game shows");
        }

        /// <summary>The package name chosen in P11 (Q85) with ".dev": a development build installs beside the build Google Play delivers.</summary>
        [Test]
        public void The_android_application_id_is_the_development_id_of_the_chosen_package_name()
        {
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), Is.EqualTo("com.saturnwave.deduce.dev"),
                "PlayerSettings.GetApplicationIdentifier(Android)");
        }

        [Test]
        public void The_android_build_uses_il2cpp()
        {
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP),
                "PlayerSettings.GetScriptingBackend(Android)");
        }

        [Test]
        public void The_android_build_targets_arm64_only()
        {
            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64), "PlayerSettings.Android.targetArchitectures");
        }

        /// <summary>
        /// AndroidSdkVersions starts at AndroidApiLevel25 in 6.3, and the getter reads a lower saved level as 25, so this
        /// sees only a level above the floor; UnityProjectFilesTests pins the saved value.
        /// </summary>
        [Test]
        public void The_android_build_needs_api_level_25()
        {
            Assert.That(PlayerSettings.Android.minSdkVersion, Is.EqualTo(AndroidSdkVersions.AndroidApiLevel25), "PlayerSettings.Android.minSdkVersion");
        }

        /// <summary>Google Play's target level for new apps and updates since 2026-08-31, pinned rather than the highest SDK installed.</summary>
        [Test]
        public void The_android_build_targets_api_level_36()
        {
            Assert.That(PlayerSettings.Android.targetSdkVersion, Is.EqualTo((AndroidSdkVersions)36), "PlayerSettings.Android.targetSdkVersion");
        }

        /// <summary>The setter parses the category's name ignoring case (ProjectSetup writes "game"), so the guard reads it so.</summary>
        [Test]
        public void The_android_app_category_is_game()
        {
            string category = PlayerSettings.Android.appCategory;

            Assert.That(string.Equals(category, "game", StringComparison.OrdinalIgnoreCase), Is.True,
                "PlayerSettings.Android.appCategory is '" + category + "', not 'game' in any case");
        }

        [Test]
        public void The_android_build_uses_dotnet_standard_2_1()
        {
            Assert.That(PlayerSettings.GetApiCompatibilityLevel(NamedBuildTarget.Android), Is.EqualTo(ApiCompatibilityLevel.NET_Standard),
                "PlayerSettings.GetApiCompatibilityLevel(Android)");
        }

        /// <summary>Minimal strips no user code, so no link.xml is needed.</summary>
        [Test]
        public void The_android_build_strips_managed_code_minimally()
        {
            Assert.That(PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Android), Is.EqualTo(ManagedStrippingLevel.Minimal),
                "PlayerSettings.GetManagedStrippingLevel(Android)");
        }

        [Test]
        public void The_editor_is_6000_3_29f1()
        {
            Assert.That(Application.unityVersion, Is.EqualTo("6000.3.29f1"), "Application.unityVersion");
        }

        /// <summary>
        /// ProjectSetup writes the shared list, which every platform and build profile builds from unless it overrides it;
        /// the active profile's list is the one a build takes.
        /// </summary>
        [Test]
        public void Main_is_the_only_scene_in_the_build()
        {
            Assert.That(Describe(EditorBuildSettings.globalScenes), Is.EqualTo(new[] { MainScenePath + " (enabled)" }), "EditorBuildSettings.globalScenes");
            Assert.That(Describe(EditorBuildSettings.scenes), Is.EqualTo(new[] { MainScenePath + " (enabled)" }), "EditorBuildSettings.scenes");
        }

        private static string[] Describe(EditorBuildSettingsScene[] scenes) =>
            scenes.Select(scene => scene.path + (scene.enabled ? " (enabled)" : " (disabled)")).ToArray();

        /// <summary>The element's attribute in the android namespace; null when it has none.</summary>
        private static string? Android(XElement element, string attribute) => (string?)element.Attribute(AndroidNamespace + attribute);

        /// <summary>The package and the public class a Java source declares, as Android names the class.</summary>
        private static string JavaClassName(string sourcePath)
        {
            string source = File.ReadAllText(sourcePath);
            Match package = JavaPackage.Match(source);
            Match type = JavaPublicClass.Match(source);
            Assert.That(package.Success && type.Success, Is.True, sourcePath + " declares no package or no public class");
            return package.Groups[1].Value + "." + type.Groups[1].Value;
        }
    }
}
