using System;
using CoveredLot.Core.Online;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>Tells which kind of build runs, from what Unity says of it.</summary>
    public static class BuildKinds
    {
        /// <summary>The trial build's package, which its build gives it (EditorTools.TrialBuild): by it the build installs beside the store's and the owner's.</summary>
        public const string TrialPackage = "com.saturnwave.deduce.trial";

        /// <summary>The kind of the build that runs.</summary>
        public static BuildKind Now() => Of(Debug.isDebugBuild, Application.identifier);

        /// <summary>The module on Unity Cloud that a build of the kind calls: the players' is for the store's version alone (docs/live-server.md).</summary>
        internal static GameModule ModuleOf(BuildKind build) => build switch
        {
            BuildKind.Release => GameModule.Players,
            BuildKind.Trial => GameModule.Tests,
            BuildKind.Development => GameModule.Tests,
            _ => throw new ArgumentOutOfRangeException(nameof(build), build, "Not a kind of build."),
        };

        /// <summary>The kind of a build of this package. One that is neither the owner's nor the trial's is a release, which has the least open.</summary>
        internal static BuildKind Of(bool isDebugBuild, string package)
        {
            if (isDebugBuild)
            {
                return BuildKind.Development;
            }

            return string.Equals(package, TrialPackage, StringComparison.Ordinal) ? BuildKind.Trial : BuildKind.Release;
        }
    }
}
