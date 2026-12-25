using System;
using System.Diagnostics;
using CoveredLot.Core.Tests.Support;
using Xunit.Sdk;

namespace UnityEngine
{
    /// <summary>Unity's engine as far as the game's Online part calls it.</summary>
    public static class Application
    {
        /// <summary>The project's id as Unity gives it.</summary>
        public static string cloudProjectId => UnityServers.ProjectId;
    }

    public static class Time
    {
        private static readonly Stopwatch SinceTheStart = Stopwatch.StartNew();

        public static float realtimeSinceStartup => (float)SinceTheStart.Elapsed.TotalSeconds;
    }

    public static class Debug
    {
        /// <summary>Goes to the phone's log, which holds no key and no code of the player's: a text that names one fails the test.</summary>
        public static void LogWarning(object message)
        {
            string text = message?.ToString() ?? string.Empty;
            if (UnityServers.HoldsASecret(text))
            {
                throw new XunitException("The log names a secret: " + text);
            }

            PhoneService.Current.Log.Add(text);
        }
    }

    /// <summary>What a coroutine can wait for beside another one.</summary>
    public abstract class YieldInstruction
    {
        /// <summary>Whether the coroutine goes on.</summary>
        internal abstract bool IsOver { get; }
    }

    public sealed class WaitUntil : YieldInstruction
    {
        private readonly Func<bool> _isOver;

        public WaitUntil(Func<bool> predicate) => _isOver = predicate;

        internal override bool IsOver => _isOver();
    }

    public class AsyncOperation : YieldInstruction
    {
        public bool isDone { get; internal set; }

        internal override bool IsOver => isDone;
    }
}
