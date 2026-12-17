namespace CoveredLot.Online
{
    /// <summary>
    /// What a call to Unity Cloud came to (Q171). Closed set: done, or failed with a reason for the log, which names no
    /// token.
    /// </summary>
    public abstract class CloudOutcome
    {
        private CloudOutcome()
        {
        }

        public sealed class Done : CloudOutcome
        {
            internal Done()
            {
            }
        }

        public sealed class Failed : CloudOutcome
        {
            internal Failed(string reason) => Reason = reason;

            /// <summary>What went wrong, for the log.</summary>
            public string Reason { get; }
        }
    }

    /// <summary>
    /// What a call to Unity Cloud that answers with a value came to (Q171). Closed set: done with the value, or failed with
    /// a reason for the log, which names no token.
    /// </summary>
    public abstract class CloudOutcome<T>
    {
        private CloudOutcome()
        {
        }

        public sealed class Done : CloudOutcome<T>
        {
            internal Done(T value) => Value = value;

            public T Value { get; }
        }

        public sealed class Failed : CloudOutcome<T>
        {
            internal Failed(string reason) => Reason = reason;

            /// <summary>What went wrong, for the log.</summary>
            public string Reason { get; }
        }
    }
}
