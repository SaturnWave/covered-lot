using System;
using System.Threading.Tasks;
using CoveredLot.Core.Tests.Support;
using Unity.Services.Core;
using Xunit.Sdk;

#pragma warning disable CA1822 // The members have the form that Unity gives them.
namespace Unity.Services.Core
{
    /// <summary>The core of Unity's services as far as the game's Online part calls it, for the phone whose game runs.</summary>
    public static class UnityServices
    {
        public static ServicesInitializationState State => PhoneService.Current.State;

        public static Task InitializeAsync(InitializationOptions options) => PhoneService.Current.StartAsync();
    }

    public enum ServicesInitializationState
    {
        Uninitialized,
        Initializing,
        Initialized,
    }

    public sealed class InitializationOptions
    {
    }

    public class RequestFailedException : Exception
    {
        public RequestFailedException(int errorCode, string message)
            : base(message) => ErrorCode = errorCode;

        public int ErrorCode { get; }
    }

    public static class CommonErrorCodes
    {
        public const int TransportError = 1;
        public const int NotFound = 54;
        public const int InvalidRequest = 55;
    }
}

namespace Unity.Services.Core.Environments
{
    public static class EnvironmentsOptionsExtensions
    {
        public static InitializationOptions SetEnvironmentName(this InitializationOptions self, string environmentName) =>
            environmentName == UnityServers.Environment ? self : throw new XunitException("The game goes to the environment " + environmentName + ".");
    }
}

namespace Unity.Services.Authentication
{
    /// <summary>Unity's sign-in package as far as the game's Online part calls it, with its own error codes.</summary>
    public static class AuthenticationService
    {
        public static IAuthenticationService Instance => PhoneService.Current;
    }

    public interface IAuthenticationService
    {
        bool IsSignedIn { get; }

        bool IsAuthorized { get; }

        bool SessionTokenExists { get; }

        string PlayerId { get; }

        string AccessToken { get; }

        string Profile { get; }

        TargetingSettings Targeting { get; }

        Task SignInAnonymouslyAsync(SignInOptions? options = null);

        Task SignInWithGooglePlayGamesAsync(string authCode, SignInOptions options);

        Task LinkWithGooglePlayGamesAsync(string authCode, LinkOptions options);

        Task DeleteAccountAsync();

        void SignOut(bool clearCredentials);

        void SwitchProfile(string profile);

        void ClearSessionToken();
    }

    public sealed class SignInOptions
    {
        public bool CreateAccount { get; set; }
    }

    public sealed class LinkOptions
    {
        public bool ForceLink { get; set; }
    }

    public sealed class TargetingSettings
    {
        /// <summary>A sign-in with it on would send what kind of phone it is.</summary>
        public void SetEnabled(bool enabled)
        {
            if (enabled)
            {
                throw new XunitException("The game switches Targeting on.");
            }
        }
    }

    public static class AuthenticationErrorCodes
    {
        public const int ClientInvalidUserState = 10000;
        public const int AccountAlreadyLinked = 10003;
        public const int AccountLinkLimitExceeded = 10004;
        public const int InvalidSessionToken = 10007;
    }

    public static class AuthenticationExtensions
    {
        public static InitializationOptions SetProfile(this InitializationOptions options, string profile) => options;
    }
}
#pragma warning restore CA1822
