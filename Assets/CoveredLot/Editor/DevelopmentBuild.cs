using UnityEditor;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// The Android development build (design sections 8.6 and 11): an APK, not an App Bundle or a Gradle project, of the
    /// enabled scenes in the build (Main only, which ProjectSetup sets), with Unity's development player and the debug
    /// keystore. tools/build-android.sh runs it with <c>unity build --execute-method
    /// CoveredLot.EditorTools.DevelopmentBuild.Android --output-path &lt;apk&gt;</c>: the CLI forwards the output path as
    /// <c>-buildOutput</c> and returns this method's exit code: 1 when the APK was not made (<see cref="ApkBuild"/>).
    /// </summary>
    public static class DevelopmentBuild
    {
        public static void Android() => ApkBuild.EndTheEditorUnlessBuilt(nameof(DevelopmentBuild), ApkBuild.Make(nameof(DevelopmentBuild), BuildOptions.Development));
    }
}
