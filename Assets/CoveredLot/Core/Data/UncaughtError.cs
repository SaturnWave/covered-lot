using System;
using System.Linq;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// An exception of the game's that nothing caught, as the play data tells of it (Q113): its type, and where it came from,
    /// of which only a hash goes into the log. What the exception says is left out, as that may hold anything.
    /// </summary>
    public sealed class UncaughtError
    {
        /// <summary>How a trace begins the line that tells of an exception this one was the cause of, with the type and the words of that.</summary>
        private const string Rethrown = "Rethrow as ";

        /// <summary>The type of one whose line in the log begins with no name.</summary>
        private static readonly ErrorType Unnamed =
            ErrorType.Parse("Unknown").TryGet(out ErrorType unknown) ? unknown : throw new InvalidOperationException("The word is no name.");

        private UncaughtError(ErrorType type, string stackTrace)
        {
            Type = type;
            StackTrace = stackTrace;
        }

        public ErrorType Type { get; }

        /// <summary>Where it came from, a line for each call, without any line that has an exception's words.</summary>
        public string StackTrace { get; }

        /// <summary>The exception as Unity's log tells of it.</summary>
        /// <param name="logged">Its line in the log: "NullReferenceException: Object reference not set to an instance of an object".</param>
        /// <param name="stackTrace">The stack trace that the log has with it.</param>
        public static UncaughtError Of(string logged, string stackTrace)
        {
            string name = logged.Split(':')[0];
            string[] calls = stackTrace.Split('\n').Where(line => !line.StartsWith(Rethrown, StringComparison.Ordinal)).ToArray();
            return new UncaughtError(ErrorType.Parse(name).Or(Unnamed), string.Join("\n", calls));
        }
    }
}
