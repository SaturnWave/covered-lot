using System;
using System.Collections.Generic;
using CoveredLot.Core;
using CoveredLot.EditorTools;
using CoveredLot.Tests.Support;
using NUnit.Framework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The release build's request (P12 item 9), as tools/build-release.sh passes it to the editor: the bundle's path, the
    /// version's name and code and whom the bundle is for, and no key or password, which the script's jarsigner takes after
    /// Unity. Anything missing or wrong in form is a problem: a path that is no .aab, a version name that does not start
    /// with a letter or a digit, is longer than 64 or holds other characters than letters, digits and . _ + -, a version
    /// code that is not plain digits from 1 to Play's highest, a bundle for neither Play nor a check, and one that says
    /// neither yes nor no to Google Play's billing. A bundle for Play is refused while a text blank is still to be filled,
    /// naming each, as the shipped texts' blanks are today, and with the billing and without its key; a check of the pipeline
    /// is made.
    /// </summary>
    [HostileCulture]
    public sealed class ReleaseRequestTests
    {
        private const string Bundle = "Builds/Android/CoveredLot-0.12.1.aab";

        /// <summary>No text blank still to be filled.</summary>
        private static readonly string[] NoBlanks = Array.Empty<string>();

        [Test]
        public void A_request_takes_the_bundles_path_and_the_version()
        {
            ReleaseRequest request = Of(Arguments("-versionName", "0.12.1", "-versionCode", "2100000000"), NoBlanks);

            var valid = request as ReleaseRequest.Valid ?? throw new AssertionException("No request: " + ReasonOf(request));
            Assert.That(valid.Output, Is.EqualTo(Bundle), "the bundle's path");
            Assert.That(valid.VersionName, Is.EqualTo("0.12.1"), "the version's name");
            Assert.That(valid.VersionCode, Is.EqualTo(ReleaseRequest.MostVersionCode), "the highest version code Play takes");
            Assert.That(valid.Bundle, Is.EqualTo(ReleaseBundle.ForPlay), "whom the bundle is for");
            Assert.That(valid.HasBilling, Is.False, "whether it holds Google Play's billing");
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
            Assert.That(Of(Arguments(rest), NoBlanks), Is.InstanceOf<ReleaseRequest.Problem>());
        }

        [TestCase("Play")]
        [TestCase("upload")]
        [TestCase("")]
        public void A_bundle_for_neither_Play_nor_a_check_is_a_problem(string bundleFor)
        {
            ReleaseRequest unknown = Of(ArgumentsFor(bundleFor, "-versionName", "0.12.1", "-versionCode", "3"), NoBlanks);
            ReleaseRequest missing = Of(new[] { "Unity.exe", "-buildOutput", Bundle, "-versionName", "0.12.1", "-versionCode", "3", "-billing", "no" }, NoBlanks);

            Assert.That(unknown, Is.InstanceOf<ReleaseRequest.Problem>(), "a bundle for " + bundleFor);
            Assert.That(missing, Is.InstanceOf<ReleaseRequest.Problem>(), "a request that names no bundle");
        }

        [TestCase("Yes")]
        [TestCase("google")]
        [TestCase("")]
        public void A_bundle_that_says_neither_yes_nor_no_to_the_billing_is_a_problem(string billing)
        {
            ReleaseRequest unknown = Of(ArgumentsFor("check", "-versionName", "0.12.1", "-versionCode", "3", "-billing", billing), NoBlanks);
            ReleaseRequest missing = Of(new[] { "Unity.exe", "-buildOutput", Bundle, "-versionName", "0.12.1", "-versionCode", "3", "-bundleFor", "check" }, NoBlanks);

            Assert.That(unknown, Is.InstanceOf<ReleaseRequest.Problem>(), "a bundle whose billing is " + billing);
            Assert.That(missing, Is.InstanceOf<ReleaseRequest.Problem>(), "a request that does not speak of the billing");
        }

        [Test]
        public void A_bundle_for_Play_with_the_billing_needs_Google_Play_s_key_and_a_check_does_not()
        {
            string[] withBilling = { "-versionName", "0.12.1", "-versionCode", "3", "-billing", "yes" };

            ReleaseRequest withoutTheKey = ReleaseRequest.Of(ArgumentsFor("play", withBilling), NoBlanks, hasGooglePlaysKey: false);
            ReleaseRequest withTheKey = ReleaseRequest.Of(ArgumentsFor("play", withBilling), NoBlanks, hasGooglePlaysKey: true);
            ReleaseRequest check = ReleaseRequest.Of(ArgumentsFor("check", withBilling), NoBlanks, hasGooglePlaysKey: false);

            Assert.That(ReasonOf(withoutTheKey), Does.Contain("Google Play's billing needs its key"), "the refusal of a bundle for Play");
            Assert.That(withTheKey is ReleaseRequest.Valid { HasBilling: true }, Is.True, "a bundle for Play with the key: " + ReasonOf(withTheKey));
            Assert.That(check is ReleaseRequest.Valid { HasBilling: true }, Is.True, "a check without it: " + ReasonOf(check));
        }

        [Test]
        public void A_bundle_for_Play_is_refused_while_a_text_blank_is_unfilled_and_the_refusal_names_each()
        {
            ReleaseRequest refused = Of(Arguments("-versionName", "0.12.1", "-versionCode", "3"), new[] { "B3 privacy email", "B9 deletion time" });

            Assert.That(refused, Is.InstanceOf<ReleaseRequest.Problem>(), "a bundle for Play with two blanks unfilled");
            Assert.That(ReasonOf(refused), Does.Contain("B3 privacy email, B9 deletion time"), "the refusal's reason");
        }

        [Test]
        public void The_shipped_texts_still_hold_their_blanks_so_a_bundle_for_Play_is_refused_and_a_check_is_made()
        {
            ReleaseRequest forPlay = Of(Arguments("-versionName", "0.12.1", "-versionCode", "3"), Copy.UnfilledBlanks);
            ReleaseRequest check = Of(ArgumentsFor("check", "-versionName", "0.12.1", "-versionCode", "3"), Copy.UnfilledBlanks);

            Assert.That(ReasonOf(forPlay), Does.Contain("B3 privacy email, B6 notice URL, B9 deletion time, developer's country;"), "the refusal of a bundle for Play");
            Assert.That(check is ReleaseRequest.Valid { Bundle: ReleaseBundle.PipelineCheck }, Is.True, "the check: " + ReasonOf(check));
        }

        [Test]
        public void A_long_version_name_and_a_bundle_that_is_no_aab_are_problems()
        {
            ReleaseRequest longName = Of(Arguments("-versionName", "a" + new string('1', 64), "-versionCode", "3"), NoBlanks);
            ReleaseRequest apk = Of(
                new[] { "Unity.exe", "-buildOutput", "Builds/Android/CoveredLot.apk", "-versionName", "0.12.1", "-versionCode", "3", "-bundleFor", "play", "-billing", "no" },
                NoBlanks);
            ReleaseRequest atTheLongest = Of(Arguments("-versionName", "a" + new string('1', 63), "-versionCode", "3"), NoBlanks);

            Assert.That(longName, Is.InstanceOf<ReleaseRequest.Problem>(), "a name of 65 characters");
            Assert.That(apk, Is.InstanceOf<ReleaseRequest.Problem>(), "a bundle path ending in .apk");
            Assert.That(atTheLongest, Is.InstanceOf<ReleaseRequest.Valid>(), "a name of 64 characters");
        }

        /// <summary>The request of a build that holds no key of Google Play's.</summary>
        private static ReleaseRequest Of(string[] arguments, IReadOnlyList<string> unfilledBlanks) => ReleaseRequest.Of(arguments, unfilledBlanks, hasGooglePlaysKey: false);

        /// <summary>The editor's command line for a bundle for Play, with the arguments given after the bundle's path.</summary>
        private static string[] Arguments(params string[] rest) => ArgumentsFor("play", rest);

        /// <summary>
        /// The editor's command line for a bundle for <paramref name="bundleFor"/>, with the arguments given after the bundle's path. It holds
        /// no billing unless one of them speaks of it: of an argument given twice the first counts.
        /// </summary>
        private static string[] ArgumentsFor(string bundleFor, params string[] rest)
        {
            var arguments = new string[rest.Length + 7];
            arguments[0] = "Unity.exe";
            arguments[1] = "-buildOutput";
            arguments[2] = Bundle;
            Array.Copy(rest, 0, arguments, 3, rest.Length);
            arguments[rest.Length + 3] = "-bundleFor";
            arguments[rest.Length + 4] = bundleFor;
            arguments[rest.Length + 5] = "-billing";
            arguments[rest.Length + 6] = "no";
            return arguments;
        }

        private static string ReasonOf(ReleaseRequest request) => request is ReleaseRequest.Problem problem ? problem.Reason : "a request";
    }
}
