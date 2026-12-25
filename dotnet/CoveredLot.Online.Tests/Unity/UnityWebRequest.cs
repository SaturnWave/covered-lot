using System;
using System.Collections.Generic;
using System.Text;
using CoveredLot.Core.Tests.Support;

#pragma warning disable CA1708, CA1822, IDE1006 // The members have the names and the form that Unity gives them.
namespace UnityEngine.Networking
{
    /// <summary>Unity's web request as far as the game's Online part uses it. It goes out from the phone whose game runs (<see cref="PhoneService.Send"/>).</summary>
    public sealed class UnityWebRequest : IDisposable
    {
        public const string kHttpVerbPOST = "POST";
        public const string kHttpVerbDELETE = "DELETE";

        public UnityWebRequest(string url, string method)
        {
            this.url = url;
            this.method = method;
        }

        public enum Result
        {
            InProgress,
            Success,
            ConnectionError,
            ProtocolError,
        }

        public string url { get; }

        public string method { get; }

        public UploadHandlerRaw? uploadHandler { get; set; }

        public DownloadHandlerBuffer downloadHandler { get; set; } = new();

        public int timeout { get; set; }

        public Result result { get; internal set; }

        public long responseCode { get; internal set; }

        public string error { get; internal set; } = string.Empty;

        /// <summary>The headers it goes out with.</summary>
        internal Dictionary<string, string> Headers { get; } = new(StringComparer.Ordinal);

        internal string Body => uploadHandler is null ? string.Empty : Encoding.UTF8.GetString(uploadHandler.Data);

        public static UnityWebRequest Delete(string uri) => new(uri, kHttpVerbDELETE);

        public void SetRequestHeader(string name, string value) => Headers.Add(name, value);

        /// <summary>No answer of these servers' has a clock.</summary>
        public string? GetResponseHeader(string name) => null;

        public UnityWebRequestAsyncOperation SendWebRequest() => PhoneService.Current.Send(this);

        public void Dispose()
        {
        }
    }

    public sealed class UnityWebRequestAsyncOperation : AsyncOperation
    {
    }

    public sealed class UploadHandlerRaw
    {
        public UploadHandlerRaw(byte[] data) => Data = data;

        internal byte[] Data { get; }
    }

    public sealed class DownloadHandlerBuffer
    {
        public string text { get; internal set; } = string.Empty;
    }
}
#pragma warning restore CA1708, CA1822, IDE1006
