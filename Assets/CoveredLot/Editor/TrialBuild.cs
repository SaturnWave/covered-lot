using System.Globalization;
using CoveredLot.Client;
using CoveredLot.Core;
using UnityEditor;
using UnityEditor.Build;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// The trial build (U32): an APK of the whole game as the store's players are to have it, which the user hands to a few
    /// people. It is a build without the development player and is signed with the debug keystore, so an update installs over
    /// it only from the machine that made it. Its package (<see cref="BuildKinds.TrialPackage"/>) and its name on the phone
    /// are its own, by which it stands beside the store's version and the owner's, and by its package the game knows what to
    /// open (<see cref="BuildKind.Trial"/>). tools/build-android.sh --trial runs it as it does the development build, with
    /// the version in <c>-versionName</c> and <c>-versionCode</c>. The project keeps the development build's settings, which
    /// this puts back after its run, whatever its result (<see cref="DevelopmentSettings"/>).
    /// </summary>
    public static class TrialBuild
    {
        /// <summary>The name under the icon. The phone cuts a long one off at its end, so what tells it from the other two stands first.</summary>
        private const string ProductName = "Test: " + Copy.GameTitle;

        public static void Android()
        {
            string? version = ApkBuild.ArgumentOf("-versionName");
            if (version == null || !int.TryParse(ApkBuild.ArgumentOf("-versionCode"), NumberStyles.None, CultureInfo.InvariantCulture, out int code) || code < 1)
            {
                ApkBuild.EndTheEditorUnlessBuilt(nameof(TrialBuild), "no -versionName and -versionCode were given; run tools/build-android.sh --trial");
                return;
            }

            DevelopmentSettings kept = DevelopmentSettings.Take();
            string? problem;
            try
            {
                PlayerSettings.productName = ProductName;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BuildKinds.TrialPackage);
                PlayerSettings.bundleVersion = version;
                PlayerSettings.Android.bundleVersionCode = code;
                problem = ApkBuild.Make(nameof(TrialBuild), BuildOptions.None);
            }
            finally
            {
                kept.PutBack();
                AssetDatabase.SaveAssets();
            }

            ApkBuild.EndTheEditorUnlessBuilt(nameof(TrialBuild), problem);
        }
    }
}
