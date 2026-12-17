using System;
using System.Collections.Generic;
using System.Threading;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// A run's report: a line on the console for each expectation, "ok: " or "FAILED: " and what was expected, and each
    /// failed expectation kept with what was seen, every test player's id cut short. Steps that run at once may share one.
    /// </summary>
    public sealed class CheckReport
    {
        private readonly TestPlayers _players;
        private readonly List<string> _failures = new();
        private readonly Lock _gate = new();

        public CheckReport(TestPlayers players) => _players = players;

        /// <summary>Each failed expectation with what was seen, in the order they failed.</summary>
        public IReadOnlyList<string> Failures
        {
            get
            {
                lock (_gate)
                {
                    return _failures.ToArray();
                }
            }
        }

        /// <summary>Notes the expectation; <paramref name="seen"/> describes what the run saw, kept only when it failed.</summary>
        public void Expect(bool held, string expectation, string seen)
        {
            Console.WriteLine((held ? "ok: " : "FAILED: ") + expectation);
            if (!held)
            {
                lock (_gate)
                {
                    _failures.Add(expectation + " (seen: " + _players.Mask(seen) + ")");
                }
            }
        }

        /// <summary>Notes the expectation about an answer, which <see cref="Reply.Describe"/> shows when it failed.</summary>
        public void Expect(bool held, string expectation, Reply answer) => Expect(held, expectation, answer.Describe());
    }
}
