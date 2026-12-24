using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// Keeps the Android library that speaks with Google Play (<see cref="Library"/>; P15 item 6, Q236) out of every build but
    /// the one asked to hold it. The library brings Google's billing library along, whose permissions, to sell and to reach the
    /// network, no other build may ask for (tools/check-permissions.sh).
    /// </summary>
    public sealed class GooglePlayInBuild : IPreprocessBuildWithReport
    {
        /// <summary>The library, which Unity takes for one plugin.</summary>
        public const string Library = "Assets/Plugins/Android/GooglePlayBilling.androidlib";

        /// <summary>Whether the build being made holds it: ReleaseBuild sets it for its run alone.</summary>
        public static bool IsIn { get; set; }

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => LeaveOutUnlessItIsIn();

        /// <summary>Has Unity ask <see cref="IsIn"/> each time it gathers a build's plugins.</summary>
        public static void LeaveOutUnlessItIsIn()
        {
            if (!(AssetImporter.GetAtPath(Library) is PluginImporter library))
            {
                throw new BuildFailedException("GooglePlayInBuild: Unity does not take " + Library + " for a plugin, so nothing would keep it out of a build.");
            }

            library.SetIncludeInBuildDelegate(_ => IsIn);
        }
    }
}
