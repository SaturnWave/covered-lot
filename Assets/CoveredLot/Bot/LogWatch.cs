using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoveredLot.Bot
{
    /// <summary>
    /// Every error, exception and failed assertion Unity logs while the watch lives, from any thread (the fails' analyst
    /// works on one of its own): the bot asks after each step for what was logged since it last asked.
    /// </summary>
    internal sealed class LogWatch : IDisposable
    {
        private readonly object _gate = new();
        private readonly List<string> _heard = new();
        private bool _disposed;

        private LogWatch()
        {
        }

        public static LogWatch Start()
        {
            var watch = new LogWatch();
            Application.logMessageReceivedThreaded += watch.Heard;
            return watch;
        }

        /// <summary>What was logged as an error, an exception or a failed assertion since the last call, each as "Type: message".</summary>
        public List<string> TakeErrors()
        {
            lock (_gate)
            {
                var errors = new List<string>(_heard);
                _heard.Clear();
                return errors;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Application.logMessageReceivedThreaded -= Heard;
        }

        private void Heard(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning)
            {
                return;
            }

            lock (_gate)
            {
                _heard.Add(type.ToString() + ": " + message);
            }
        }
    }
}
