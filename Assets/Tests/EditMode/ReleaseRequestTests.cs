using System;
using CoveredLot.EditorTools;
using CoveredLot.Tests.Support;
using NUnit.Framework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The release build's request (P12 item 9), as tools/build-release.sh passes it to the editor: the bundle's path and
    /// the version's name and code, and no key or password, which the script's jarsigner takes after Unity. Anything
    /// missing or wrong in form is a problem: a path that is no .aab, a version name that does not start with a letter or
    /// a digit, is longer than 64 or holds other characters than letters, digits and . _ + -, and a version code that is
    /// not plain digits from 1 to Play's highest.
    /// </summary>
    [HostileCulture]
    public sealed class ReleaseRequestTests
    {
        private const string Bundle = "Builds/Android/CoveredLot-0.12.1.aab";

        [Test]
        public void A_request_takes_the_bundles_path_and_the_version()
        {
            ReleaseRequest request = ReleaseRequest.Of(Arguments("-versionName", "0.12.1", "-versionCode", "2100000000"));

            var valid = request as ReleaseRequest.Valid ?? throw new AssertionException("No request: " + ReasonOf(request));
            Assert.That(valid.Output, Is.EqualTo(Bundle), "the bundle's path");
            Assert.That(valid.VersionName, Is.EqualTo("0.12.1"), "the version's name");
            Assert.That(valid.VersionCode, Is.EqualTo(ReleaseRequest.MostVersionCode), "the highest version code Play takes");
        }

        [TestCase("-versionCode", "3")]
        [TestCase("-versionName", "0.12.1")]
        [TestCase("-versionName", "0.12 1", "-versionCode", "3")]
        [TestCase("-versionName", "0.12.1/", "-versionCode", "3")]
        [TestCase("-versionName", "", "-versionCode", "3")]
        [TestCase("-versionName", "-versionCode", "3")]
        [TestCase("-versionName", ".12", "-versionCode", "3")]
        [TestCase("-versionName", "0.12.1", "-versionCode", "0")]
        [TestCase("-versionName", "0.12.1", "-versionCode", "03")]
        [TestCase("-versionName", "0.12.1", "-versionCode", "-3")]
        [TestCase("-versionName", "0.12.1", "-versionCode", "2100000001")]
        [TestCase("-versionName", "0.12.1", "-versionCode", "99999999999")]
        public void A_missing_or_malformed_version_is_a_problem(params string[] rest)
        {
            Assert.That(ReleaseRequest.Of(Arguments(rest)), Is.InstanceOf<ReleaseRequest.Problem>());
        }

        [Test]
        public void A_long_version_name_and_a_bundle_that_is_no_aab_are_problems()
        {
            ReleaseRequest longName = ReleaseRequest.Of(Arguments("-versionName", "a" + new string('1', 64), "-versionCode", "3"));
            ReleaseRequest apk = ReleaseRequest.Of(new[] { "Unity.exe", "-buildOutput", "Builds/Android/CoveredLot.apk", "-versionName", "0.12.1", "-versionCode", "3" });
            ReleaseRequest atTheLongest = ReleaseRequest.Of(Arguments("-versionName", "a" + new string('1', 63), "-versionCode", "3"));

            Assert.That(longName, Is.InstanceOf<ReleaseRequest.Problem>(), "a name of 65 characters");
            Assert.That(apk, Is.InstanceOf<ReleaseRequest.Problem>(), "a bundle path ending in .apk");
            Assert.That(atTheLongest, Is.InstanceOf<ReleaseRequest.Valid>(), "a name of 64 characters");
        }

        private static string[] Arguments(params string[] rest)
        {
            var arguments = new string[rest.Length + 3];
            arguments[0] = "Unity.exe";
            arguments[1] = "-buildOutput";
            arguments[2] = Bundle;
            Array.Copy(rest, 0, arguments, 3, rest.Length);
            return arguments;
        }

        private static string ReasonOf(ReleaseRequest request) => request is ReleaseRequest.Problem problem ? problem.Reason : "a request";
    }
}
