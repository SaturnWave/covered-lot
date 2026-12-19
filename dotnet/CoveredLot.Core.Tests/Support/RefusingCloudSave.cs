using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Api;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Unity's Cloud Code SDK as a module's store meets it when Cloud Save refuses its calls: <see cref="Client"/>'s Cloud
    /// Save API fails every call as the SDK fails a request that Cloud Save refused, with an <see cref="ApiException"/>
    /// that carries the answer's status, and notes the call; <see cref="Context"/> gives a call's service token and project
    /// id. Every other API and member throws, so a test meets only what the store reaches.
    /// </summary>
    internal sealed class RefusingCloudSave
    {
        private readonly List<string> _calls = new();
        private readonly HttpStatusCode _status;

        public RefusingCloudSave(HttpStatusCode status)
        {
            _status = status;
            ICloudSaveDataApi cloudSave = AnsweringProxy.Of<ICloudSaveDataApi>(Refuse);
            Client = AnsweringProxy.Of<IGameApiClient>((method, _) =>
                method.Name == "get_" + nameof(IGameApiClient.CloudSaveData) ? cloudSave : throw Unexpected(method));
            Context = AnsweringProxy.Of<IExecutionContext>((method, _) => method.Name switch
            {
                "get_" + nameof(IExecutionContext.ServiceToken) => "service-token",
                "get_" + nameof(IExecutionContext.ProjectId) => "project-id",
                _ => throw Unexpected(method),
            });
        }

        public IGameApiClient Client { get; }

        public IExecutionContext Context { get; }

        /// <summary>The Cloud Save calls made, in order, each as its name and the custom item and the key it named.</summary>
        public IReadOnlyList<string> Calls => _calls;

        private object Refuse(MethodInfo method, object?[] arguments)
        {
            _calls.Add(Described(method, arguments));
            IApiResponse answer = AnsweringProxy.Of<IApiResponse>((member, _) =>
                member.Name == "get_" + nameof(IApiResponse.StatusCode) ? _status : throw Unexpected(member));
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

        private static NotSupportedException Unexpected(MethodInfo method) =>
            new(method.DeclaringType?.Name + "." + method.Name + " is not part of the refusing Cloud Save stand-in.");
    }

    /// <summary>An interface whose every member answers as its handler says, given the member and the call's arguments.</summary>
    public class AnsweringProxy : DispatchProxy
    {
        private Func<MethodInfo, object?[], object?> _answer = (method, _) =>
            throw new InvalidOperationException(method.Name + " was called before the proxy had its handler.");

        public static T Of<T>(Func<MethodInfo, object?[], object?> answer)
            where T : class
        {
            T proxy = Create<T, AnsweringProxy>();
            ((AnsweringProxy)(object)proxy)._answer = answer;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            _answer(targetMethod ?? throw new ArgumentNullException(nameof(targetMethod)), args ?? Array.Empty<object?>());
    }
}
