using CoveredLot.Client;
using CoveredLot.Tests.Support;
using NUnit.Framework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>The kind of a build by its package (U32): one the game does not know is a release, which opens the least and says nothing of an ad or a sale that is none.</summary>
    [HostileCulture]
    public sealed class BuildKindsTests
    {
        [TestCase(false, "com.saturnwave.deduce", BuildKind.Release)]
        [TestCase(false, "com.saturnwave.deduce.trial", BuildKind.Trial)]
        [TestCase(false, "com.saturnwave.deduce.Trial", BuildKind.Release)]
        [TestCase(false, "com.saturnwave.deduce.dev", BuildKind.Release)]
        [TestCase(false, "", BuildKind.Release)]
        [TestCase(true, "com.saturnwave.deduce.dev", BuildKind.Development)]
        [TestCase(true, "com.saturnwave.deduce.trial", BuildKind.Development)]
        public void A_build_is_the_trial_by_its_package_alone(bool isDebugBuild, string package, BuildKind kind)
        {
            Assert.That(BuildKinds.Of(isDebugBuild, package), Is.EqualTo(kind));
        }

        [Test]
        public void The_editor_plays_the_owner_s_build()
        {
            Assert.That(BuildKinds.Now(), Is.EqualTo(BuildKind.Development));
        }
    }
}
