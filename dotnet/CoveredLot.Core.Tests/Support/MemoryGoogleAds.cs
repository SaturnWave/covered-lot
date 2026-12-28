using System;
using System.Collections.Generic;
using CoveredLot.Core.Ads;
using PuzzleCore.Json;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>Google's ad library as the phone's piece speaks with it (<see cref="IGoogleAds"/>): it says what the test has it say, in the JSON that the piece writes.</summary>
    internal sealed class MemoryGoogleAds : IGoogleAds
    {
        public Action<GoogleAdsAnswer> Says { get; set; } = _ => { };

        /// <summary>Every call the game made, in its order: "consent", "form", "options", "load rewarded", "show between-levels".</summary>
        public List<string> Calls { get; } = new();

        public void AskForConsent() => Calls.Add("consent");

        public void ShowForm() => Calls.Add("form");

        public void ShowOptions() => Calls.Add("options");

        public void Load(AdKind kind) => Calls.Add("load " + GoogleAdsAnswerJson.NameOf(kind));

        public void Show(AdKind kind) => Calls.Add("show " + GoogleAdsAnswerJson.NameOf(kind));

        public void SayConsent(bool mayLoad, bool formIsDue = false, bool hasOptions = false, bool isAnswered = true) =>
            Say("{\"says\":\"consent\",\"answered\":" + Json(isAnswered) + ",\"form\":" + Json(formIsDue) + ",\"options\":" + Json(hasOptions) + ",\"may-load\":" + Json(mayLoad) + "}");

        public void SayLoaded(AdKind kind) => Say("{\"says\":\"loaded\",\"ad\":\"" + GoogleAdsAnswerJson.NameOf(kind) + "\"}");

        public void SayNone(AdKind kind) => Say("{\"says\":\"none\",\"ad\":\"" + GoogleAdsAnswerJson.NameOf(kind) + "\"}");

        public void SayOpened() => Say("{\"says\":\"opened\"}");

        public void SayEarned() => Say("{\"says\":\"earned\"}");

        public void SayClosed() => Say("{\"says\":\"closed\"}");

        private void Say(string text) =>
            Says(GoogleAdsAnswerJson.Read(text) is FileLoadResult<GoogleAdsAnswer>.Loaded loaded
                ? loaded.Value
                : throw new ArgumentException("The piece for Google's ads says nothing like this.", nameof(text)));

        private static string Json(bool value) => value ? "true" : "false";
    }
}
