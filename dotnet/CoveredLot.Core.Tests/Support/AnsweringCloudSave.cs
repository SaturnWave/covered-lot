using System;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Api;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Unity's Cloud Code SDK as a module's store meets it: <see cref="Client"/>'s Cloud Save API answers each call with what
    /// the test's handler gives for it, the task the SDK's call returns; <see cref="Context"/> gives a call's service token
    /// and project id. Every other API and member throws, so a test meets only what the store reaches.
    /// </summary>
    internal sealed class AnsweringCloudSave
    {
        public AnsweringCloudSave(Func<MethodInfo, object?[], object> answer)
        {
            ICloudSaveDataApi cloudSave = AnsweringProxy.Of<ICloudSaveDataApi>(answer);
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

        /// <summary>The task of a call that Cloud Save answered with the data, which is set by reflection, since the SDK keeps a response's setters internal.</summary>
        public static Task<ApiResponse<T>> Answered<T>(T data)
        {
            var response = new ApiResponse<T>();
            typeof(ApiResponse<T>).GetProperty(nameof(ApiResponse<T>.Data))!.SetValue(response, data);
            return Task.FromResult(response);
        }

        public static NotSupportedException Unexpected(MethodInfo method) =>
            new(method.DeclaringType?.Name + "." + method.Name + " is not part of the Cloud Save stand-in.");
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
