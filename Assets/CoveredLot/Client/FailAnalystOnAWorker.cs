using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// The game's fail analyst (P12 item 5): the engine's two solves of a fail run on a worker thread while the fail's motion
    /// plays (up to a hundred milliseconds on a slow phone when they run out of their budgets), and their facts go back to
    /// the navigator on the main thread, on the first frame after they are done (<see cref="EachFrame"/>). An analysis that
    /// throws hands back None, so the fail still shows its card with the free retry, and then rethrows its own exception
    /// there, which Unity logs.
    /// </summary>
    public sealed class FailAnalystOnAWorker : IFailAnalyst
    {
        private readonly List<Running> _running = new();

        /// <summary>Works out the fail screen's facts of a failed attempt: the engine's two solves.</summary>
        private readonly Func<FailedAttempt, OfferFacts> _offer;

        /// <summary>The game's analyst: each fail's facts are the engine's two solves (<see cref="FailedAttempt.Offer"/>).</summary>
        public FailAnalystOnAWorker()
            : this(failed => failed.Offer())
        {
        }

        /// <summary>An analyst whose fails' facts <paramref name="offer"/> works out, on the worker: the tests' way to give facts or a broken analysis.</summary>
        public FailAnalystOnAWorker(Func<FailedAttempt, OfferFacts> offer) => _offer = offer;

        public void Analyse(FailedAttempt failed, Action<Option<OfferFacts>> done) => _running.Add(new Running(Task.Run(() => _offer(failed)), done));

        /// <summary>
        /// Hands back the facts of each analysis done, in the order the analyses began, on the main thread; a broken one
        /// hands back None and then rethrows its exception here, the analyses after it waiting for the next frame.
        /// </summary>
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
                if (running.Analysis.Status == TaskStatus.RanToCompletion)
                {
                    running.Done(Option.Some(running.Analysis.Result));
                    continue;
                }

                running.Done(Option.None<OfferFacts>());
                Exception broken = running.Analysis.Exception?.GetBaseException() ?? new TaskCanceledException(running.Analysis);
                ExceptionDispatchInfo.Capture(broken).Throw();
            }
        }

        private sealed class Running
        {
            public Running(Task<OfferFacts> analysis, Action<Option<OfferFacts>> done)
            {
                Analysis = analysis;
                Done = done;
            }

            public Task<OfferFacts> Analysis { get; }

            public Action<Option<OfferFacts>> Done { get; }
        }
    }
}
