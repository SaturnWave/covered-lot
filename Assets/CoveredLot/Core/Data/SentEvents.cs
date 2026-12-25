using System;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>How many of a game session's events have arrived at the statistics, counted from its first. Immutable.</summary>
    public sealed class SentEvents
    {
        /// <param name="batch">The session's batch, by its key (<see cref="OutboxBatch.Key"/>).</param>
        /// <param name="count">How many of its events have arrived: at least one.</param>
        public SentEvents(string batch, int count)
        {
            if (batch.Length == 0 || count < 1)
            {
                throw new ArgumentException("What has arrived is at least one event of a batch.");
            }

            Batch = batch;
            Count = count;
        }

        public string Batch { get; }

        public int Count { get; }
    }
}
