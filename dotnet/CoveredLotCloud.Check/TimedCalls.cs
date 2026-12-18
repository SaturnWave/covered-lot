using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// One function's calls of a run, each timed from the call to its answer, and summed up for the console: how many
    /// answered with each status, the median time and the longest, with that call's place in the order the calls started,
    /// since a call that meets the module idle also waits for its start. Calls made at once are noted as they answer.
    /// </summary>
    public sealed class TimedCalls
    {
        private readonly string _function;
        private readonly ConcurrentBag<TimedAnswer> _answers = new();
        private int _started;

        public TimedCalls(string function) => _function = function;

        /// <summary>The call's answer, its status and time noted once it answered.</summary>
        public async Task<Reply> TimeAsync(Func<Task<Reply>> call) => (await TimedAsync(call)).Reply;

        /// <summary>The call's answer and how long it took, in milliseconds, both noted once it answered.</summary>
        public async Task<(Reply Reply, double Milliseconds)> TimedAsync(Func<Task<Reply>> call)
        {
            int order = Interlocked.Increment(ref _started);
            long started = Stopwatch.GetTimestamp();
            Reply reply = await call();
            double milliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            _answers.Add(new TimedAnswer(order, reply.Status, milliseconds));
            return (reply, milliseconds);
        }

        /// <summary>
        /// How many of the function's calls answered with each status, the median time they took and the longest, with its
        /// place in the order the calls started. A call whose writes other calls kept changing until it ran out of tries
        /// answers with an error status.
        /// </summary>
        public override string ToString()
        {
            TimedAnswer[] answers = _answers.ToArray();
            if (answers.Length == 0)
            {
                return _function + ": no call answered";
            }

            double[] sorted = answers.Select(answer => answer.Milliseconds).Order().ToArray();
            int middle = sorted.Length / 2;
            double median = sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
            TimedAnswer longest = answers.OrderByDescending(answer => answer.Milliseconds).First();
            string statuses = string.Join(", ", answers.GroupBy(answer => (int)answer.Status).OrderBy(group => group.Key)
                .Select(group => group.Count().ToString(CultureInfo.InvariantCulture) + " answered " + group.Key.ToString(CultureInfo.InvariantCulture)));
            return _function + ": " + statuses + "; median " + Shown(median) + ", longest " + Shown(longest.Milliseconds)
                + " (call " + longest.Order.ToString(CultureInfo.InvariantCulture) + " in the order started)";
        }

        /// <summary>The time in whole milliseconds, for the console.</summary>
        public static string Shown(double milliseconds) => Math.Round(milliseconds).ToString("0", CultureInfo.InvariantCulture) + " ms";

        /// <summary>A call's answer: its place in the order the calls started, its status, and how long it took.</summary>
        private sealed record TimedAnswer(int Order, HttpStatusCode Status, double Milliseconds);
    }
}
