using System;
using Unity.Services.CloudCode.Core;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// A Cloud Code call's context as a test gives it: the player who made the call, or none for the schedule's. The other
    /// ids are the test's own, and no test reaches the call's session.
    /// </summary>
    internal sealed class CallContext : IExecutionContext
    {
        public CallContext(string playerId) => PlayerId = playerId;

        public string ProjectId => "project-of-the-test";

        public string PlayerId { get; }

        public string EnvironmentId => "environment-of-the-test";

        public string EnvironmentName => "production";

        public string AccessToken => string.Empty;

        public string UserId => string.Empty;

        public string Issuer => string.Empty;

        public string ServiceToken => "service-token-of-the-test";

        public string AnalyticsUserId => string.Empty;

        public string UnityInstallationId => string.Empty;

        public string CorrelationId => "correlation-of-the-test";

        public string ScopeId => string.Empty;

        public int CallDepth => 0;

        public ISession Session => throw new NotSupportedException("No test reaches a call's session.");
    }
}
