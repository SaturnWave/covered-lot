using System.Collections.Generic;
using System.Net;
using System.Reflection;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Unity's Cloud Code SDK as a module's store meets it when Cloud Save refuses its calls: <see cref="Client"/>'s Cloud
    /// Save API fails every call as the SDK fails a request that Cloud Save refused, with an <see cref="ApiException"/>
    /// that carries the answer's status, and notes the call.
    /// </summary>
    internal sealed class RefusingCloudSave
    {
        private readonly List<string> _calls = new();
        private readonly HttpStatusCode _status;
        private readonly AnsweringCloudSave _cloudSave;

        public RefusingCloudSave(HttpStatusCode status)
        {
            _status = status;
            _cloudSave = new AnsweringCloudSave(Refuse);
        }

        public IGameApiClient Client => _cloudSave.Client;

        public IExecutionContext Context => _cloudSave.Context;

        /// <summary>The Cloud Save calls made, in order, each as its name and the custom item and the key it named.</summary>
        public IReadOnlyList<string> Calls => _calls;

        private object Refuse(MethodInfo method, object?[] arguments)
        {
            _calls.Add(AnsweringCloudSave.Described(method, arguments));
            IApiResponse answer = AnsweringProxy.Of<IApiResponse>((member, _) =>
                member.Name == "get_" + nameof(IApiResponse.StatusCode) ? _status : throw AnsweringCloudSave.Unexpected(member));
            return AnsweringCloudSave.Failed(method, new ApiException(ApiExceptionType.Http, "Cloud Save answered " + (int)_status, answer));
        }
    }
}
