using System;
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>The task of a call that Cloud Save did and answered with nothing to read, such as a delete's, of the type the SDK's method returns.</summary>
        public static object Done(MethodInfo method)
        {
            Type answer = AnswerOf(method.ReturnType);
            return TaskMethod(nameof(Task.FromResult)).MakeGenericMethod(answer).Invoke(null, new[] { Activator.CreateInstance(answer) })!;
        }

        /// <summary>The task the SDK's method returns, failed with the exception.</summary>
        public static object Failed(MethodInfo method, Exception exception) =>
            TaskMethod(nameof(Task.FromException)).MakeGenericMethod(AnswerOf(method.ReturnType)).Invoke(null, new object[] { exception })!;

        /// <summary>
        /// The call's name, then the player or the custom item and the key it named, when it named them:
        /// "DeletePrivateCustomItemAsync test-league-… player-1", "DeleteItemsAsync player-1".
        /// </summary>
        public static string Described(MethodInfo method, object?[] arguments)
        {
            IEnumerable<string> named = method.GetParameters()
                .Zip(arguments, (parameter, value) => (parameter.Name, Value: value))
                .Where(argument => argument.Name is "playerId" or "customId" or "key")
                .Select(argument => (string)argument.Value!);
            return string.Join(" ", named.Prepend(method.Name));
        }

        public static NotSupportedException Unexpected(MethodInfo method) =>
            new(method.DeclaringType?.Name + "." + method.Name + " is not part of the Cloud Save stand-in.");

        /// <summary>The answer in the task a Cloud Save call of the SDK returns.</summary>
        private static Type AnswerOf(Type task) =>
            task.IsGenericType && task.GetGenericTypeDefinition() == typeof(Task<>)
                ? task.GetGenericArguments()[0]
                : throw new NotSupportedException("A Cloud Save call of the SDK returns a Task of its answer; " + task + " is not one.");

        /// <summary>Task's generic method of the name, which makes a task of an answer that a test knows only as a type.</summary>
        private static MethodInfo TaskMethod(string name) =>
            typeof(Task).GetMethods(BindingFlags.Public | BindingFlags.Static).Single(candidate => candidate.Name == name && candidate.IsGenericMethodDefinition);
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
