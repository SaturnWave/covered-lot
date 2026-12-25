using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// Gives each build one of the two Android libraries on the backup: the one that has Android back the player's
    /// progress up (<see cref="ProgressLibrary"/>, Q114), or, for the release build, the one by which nothing of the
    /// game's leaves the phone (<see cref="NothingLibrary"/>, Q131), as its privacy policy says. The change that opens
    /// the release build's online pages to every player (<see cref="ReleaseManifest"/>) gives it the first as well, once
    /// the policy says what the backup holds. tools/check-backup.sh reads what a phone gets.
    /// </summary>
    public sealed class BackupInBuild : IPreprocessBuildWithReport
    {
        /// <summary>The library that has the player's progress backed up, and nothing else.</summary>
        public const string ProgressLibrary = "Assets/Plugins/Android/BackupOfProgress.androidlib";

        /// <summary>The library that has nothing backed up.</summary>
        public const string NothingLibrary = "Assets/Plugins/Android/BackupOff.androidlib";

        /// <summary>Whether the build being made keeps everything on the phone: ReleaseBuild sets it for its run alone.</summary>
        public static bool KeepsAllOnThePhone { get; set; }

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => PutOneIn();

        /// <summary>Has Unity ask <see cref="KeepsAllOnThePhone"/> for each of the two, each time it gathers a build's plugins.</summary>
        public static void PutOneIn()
        {
            LibraryAt(ProgressLibrary).SetIncludeInBuildDelegate(_ => !KeepsAllOnThePhone);
            LibraryAt(NothingLibrary).SetIncludeInBuildDelegate(_ => KeepsAllOnThePhone);
        }

        private static PluginImporter LibraryAt(string path) =>
            AssetImporter.GetAtPath(path) as PluginImporter
                ?? throw new BuildFailedException("BackupInBuild: Unity does not take " + path + " for a plugin, so nothing would say which build has it.");
    }
}
