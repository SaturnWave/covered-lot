using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What every build carries of the licences of others' software in the game (P15 item 10), beside the font's and the icons':
    /// Third-party-notices.txt, which tools/gather-notices.sh writes. When one of Unity's packages changes, or a list of the
    /// Android libraries, it is to be written again, which these tests see without Unity. Whether the lists are whole, a release
    /// bundle tells tools/check-notices.sh.
    /// </summary>
    public sealed class ThirdPartyNoticesTests
    {
        private const string Notices = "Assets/StreamingAssets/Licences/Third-party-notices.txt";
        private const string EnginesOwnModules = "com.unity.modules.";

        /// <summary>The one library under the MIT License, as the notices' line names it.</summary>
        private const string UnderTheMitLicence = "  org.checkerframework:checker-qual";

        [Fact]
        public void Every_build_carries_them_as_a_file()
        {
            Assert.Contains(Notices, RepositoryLayout.Files());
            Assert.Contains(Notices + ".meta", RepositoryLayout.Files());
        }

        [Fact]
        public void They_name_each_package_of_Unity_s_at_the_version_the_project_uses()
        {
            using JsonDocument locked = JsonDocument.Parse(File.ReadAllText(RepositoryLayout.FullPath("Packages/packages-lock.json")));
            string[] packages = locked.RootElement.GetProperty("dependencies").EnumerateObject()
                .Where(package => !package.Name.StartsWith(EnginesOwnModules, StringComparison.Ordinal))
                .Select(package => "  " + package.Name + " " + package.Value.GetProperty("version").GetString())
                .ToArray();

            Assert.NotEmpty(packages);
            AssertNamed(packages);
        }

        [Fact]
        public void They_name_each_Android_library_and_hold_the_licences_that_ask_for_it()
        {
            string[] underTheApacheLicence = LibrariesIn("tools/notices/android.txt");
            string[] googles = LibrariesIn("tools/notices/google.txt");

            AssertNamed(underTheApacheLicence);
            AssertNamed(googles);
            AssertNamed(UnderTheMitLicence);
            Assert.Empty(underTheApacheLicence.Intersect(googles.Append(UnderTheMitLicence)));
            Assert.Contains(TextOf("tools/notices/apache-2.0.txt"), TextOf(Notices), StringComparison.Ordinal);
            Assert.Contains(TextOf("tools/notices/checker-qual.txt"), TextOf(Notices), StringComparison.Ordinal);
        }

        /// <summary>A list's libraries, as the notices' lines name them.</summary>
        private static string[] LibrariesIn(string list)
        {
            string[] libraries = File.ReadAllLines(RepositoryLayout.FullPath(list))
                .Where(line => !line.StartsWith('#') && !line.StartsWith('['))
                .Select(library => "  " + library)
                .ToArray();
            Assert.NotEmpty(libraries);
            return libraries;
        }

        private static void AssertNamed(params string[] wanted)
        {
            string[] missing = wanted.Except(File.ReadAllLines(RepositoryLayout.FullPath(Notices))).ToArray();
            Assert.True(missing.Length == 0, "Run tools/gather-notices.sh. The notices do not name:\n" + string.Join("\n", missing));
        }

        private static string TextOf(string path) => File.ReadAllText(RepositoryLayout.FullPath(path));
    }
}
