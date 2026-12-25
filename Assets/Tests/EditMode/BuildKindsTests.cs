using CoveredLot.Client;
using CoveredLot.Core.Online;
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

        /// <summary>No test meets the players' days, leagues and duels, and no player a bot's (docs/live-server.md).</summary>
        [TestCase(BuildKind.Release, GameModule.Players)]
        [TestCase(BuildKind.Trial, GameModule.Tests)]
        [TestCase(BuildKind.Development, GameModule.Tests)]
        public void The_store_s_version_alone_calls_the_players_module(BuildKind build, GameModule module)
        {
            Assert.That(BuildKinds.ModuleOf(build), Is.EqualTo(module));
        }

        [Test]
        public void The_editor_plays_the_owner_s_build()
        {
            Assert.That(BuildKinds.Now(), Is.EqualTo(BuildKind.Development));
        }
    }
}
