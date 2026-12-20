using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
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
            _calls.Add(Described(method, arguments));
            IApiResponse answer = AnsweringProxy.Of<IApiResponse>((member, _) =>
                member.Name == "get_" + nameof(IApiResponse.StatusCode) ? _status : throw AnsweringCloudSave.Unexpected(member));
            return FaultedAs(method.ReturnType, new ApiException(ApiExceptionType.Http, "Cloud Save answered " + (int)_status, answer));
        }

        /// <summary>The call's name, then the custom item and the key it named, when it named them: "DeletePrivateCustomItemAsync test-league-… player-1".</summary>
        private static string Described(MethodInfo method, object?[] arguments)
        {
            IEnumerable<string> named = method.GetParameters()
                .Zip(arguments, (parameter, value) => (parameter.Name, Value: value))
                .Where(argument => argument.Name is "customId" or "key")
                .Select(argument => (string)argument.Value!);
            return string.Join(" ", named.Prepend(method.Name));
        }

        /// <summary>The task the SDK's call returns, failed with the exception.</summary>
        private static object FaultedAs(Type taskType, Exception exception)
        {
            if (!taskType.IsGenericType || taskType.GetGenericTypeDefinition() != typeof(Task<>))
            {
                throw new NotSupportedException("A Cloud Save call of the SDK returns a Task of its answer; " + taskType + " is not one.");
            }

            MethodInfo fromException = typeof(Task).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(candidate => candidate.Name == nameof(Task.FromException) && candidate.IsGenericMethodDefinition);
            return fromException.MakeGenericMethod(taskType.GetGenericArguments()).Invoke(null, new object[] { exception })!;
        }
    }
}
