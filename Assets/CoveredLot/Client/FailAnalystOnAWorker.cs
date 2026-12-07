using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;

namespace CoveredLot.Client
{
    /// <summary>
    /// The game's fail analyst (P12 item 5): the engine's two solves of a fail run on a worker thread while the fail's motion
    /// plays (up to a hundred milliseconds on a slow phone when they run out of their budgets), and their facts go back to
    /// the navigator on the main thread, on the first frame after they are done (<see cref="EachFrame"/>). An analysis that
    /// throws rethrows its own exception there, its fail left without choices.
    /// </summary>
    public sealed class FailAnalystOnAWorker : IFailAnalyst
    {
        private readonly List<Running> _running = new();

        public void Analyse(FailedAttempt failed, Action<OfferFacts> done) => _running.Add(new Running(Task.Run(failed.Offer), done));

        /// <summary>Hands back the facts of each analysis done, in the order the analyses began, on the main thread; a broken one rethrows here.</summary>
        public void EachFrame()
        {
            for (int index = 0; index < _running.Count;)
            {
                Running running = _running[index];
                if (!running.Analysis.IsCompleted)
                {
                    index++;
                    continue;
                }

                _running.RemoveAt(index);
                running.Done(running.Analysis.GetAwaiter().GetResult());
            }
        }

        private sealed class Running
        {
            public Running(Task<OfferFacts> analysis, Action<OfferFacts> done)
            {
                Analysis = analysis;
                Done = done;
            }

            public Task<OfferFacts> Analysis { get; }

            public Action<OfferFacts> Done { get; }
        }
    }
}
