using System;
using System.Threading;
using System.Threading.Tasks;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// When a store kept in memory answers: at once, so that a call runs to its end before the next one starts; or, once a
    /// test has the calls take turns, after every other call that is ready went on. Calls made at once then go on by one read
    /// or write each, as in the hardest rush on the server. <see cref="RunAsync"/> lets one of them run at a time, in the order
    /// they became ready, so that every run of the test gives the same turns.
    /// </summary>
    internal sealed class CallTurns
    {
        private bool _areTaken;

        /// <summary>Has the calls take turns from now on.</summary>
        public void Take() => _areTaken = true;

        public async Task AnswerAsync()
        {
            if (_areTaken)
            {
                await Task.Yield();
            }
        }

        public async Task<T> AnswerAsync<T>(T answer)
        {
            await AnswerAsync();
            return answer;
        }

        public static Task RunAsync(Func<Task> calls) =>
            Task.Factory.StartNew(calls, CancellationToken.None, TaskCreationOptions.None, new ConcurrentExclusiveSchedulerPair().ExclusiveScheduler).Unwrap();
    }
}
