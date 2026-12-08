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
    /// The debug overlay's reading of a fail (P12 item 10), which only development builds make: once the fail on screen
    /// has its choices (<see cref="Navigator.FailShown"/>), the engine's readings of it, the near miss, the rewind reach
    /// and the fail cause, each with the solves it ran and the nodes they visited (<see cref="FailedAttempt.Read"/>), run
    /// on a worker thread, as the fail analyst's solves do, and come back on the main thread on the first frame after they
    /// are done (<see cref="EachFrame"/>). The reading shows only while its fail does. A reading that throws rethrows its
    /// exception there, which Unity logs, even when its fail has gone.
    /// </summary>
    internal sealed class DevFailReader
    {
        private readonly Navigator _navigator;

        /// <summary>Works out the reading of a failed attempt.</summary>
        private readonly Func<FailedAttempt, FailReading> _read;

        /// <summary>Told when the reading that shows has changed, so the overlay is written again.</summary>
        private readonly Action _changed;

        private readonly List<Running> _running = new();

        /// <summary>The choices of the fail whose reading began last, each fail having choices of its own; None before the first.</summary>
        private Option<FailChoices> _begun = Option.None<FailChoices>();

        /// <summary>The reading of the fail begun last once it is done, with that fail's choices; None before the first.</summary>
        private Option<Running> _done = Option.None<Running>();

        /// <summary>The reading the overlay was last told of; None before the first, and once its fail had gone.</summary>
        private Option<FailReading> _told = Option.None<FailReading>();

        /// <summary>The game's reader: each fail's reading is the engine's (<see cref="FailedAttempt.Read"/>).</summary>
        public DevFailReader(Navigator navigator, Action changed)
            : this(navigator, failed => failed.Read(), changed)
        {
        }

        /// <summary>A reader whose fails' readings <paramref name="read"/> works out, on the worker: the tests' way to give a broken reading.</summary>
        public DevFailReader(Navigator navigator, Func<FailedAttempt, FailReading> read, Action changed)
        {
            _navigator = navigator;
            _read = read;
            _changed = changed;
        }

        /// <summary>The reading of the fail on screen once it is done; None while it runs, and while no fail shows its choices.</summary>
        public Option<FailReading> Reading =>
            _done.TryGet(out Running? done) && IsOnScreen(done.Fail) ? Option.Some(done.Work.Result) : Option.None<FailReading>();

        /// <summary>Whether a reading begun has not been taken in yet: it runs on the worker, or a later frame takes it in.</summary>
        public bool IsReading => _running.Count > 0;

        /// <summary>
        /// Begins the reading of a fail newly on screen, takes in the readings done, in the order they began, and tells when
        /// the reading that shows has changed; a broken reading rethrows its exception, the readings after it waiting for
        /// the next frame.
        /// </summary>
        public void EachFrame()
        {
            if (_navigator.FailShown.TryGet(out FailChoices? shown) && !IsBegun(shown))
            {
                _begun = Option.Some(shown);
                Begin(shown);
            }

            Option<Exception> broken = TakeInTheDone();
            Option<FailReading> reading = Reading;
            if (!SameReading(reading, _told))
            {
                _told = reading;
                _changed();
            }

            if (broken.TryGet(out Exception? exception))
            {
                ExceptionDispatchInfo.Capture(exception).Throw();
            }
        }

        private static bool SameReading(Option<FailReading> one, Option<FailReading> other) =>
            one.TryGet(out FailReading? first) ? other.TryGet(out FailReading? second) && ReferenceEquals(first, second) : !other.HasValue;

        /// <summary>Whether the fail with these choices is the one whose reading began last.</summary>
        private bool IsBegun(FailChoices fail) => _begun.TryGet(out FailChoices? begun) && ReferenceEquals(begun, fail);

        /// <summary>Whether the fail with these choices is the one on screen.</summary>
        private bool IsOnScreen(FailChoices fail) => _navigator.FailShown.TryGet(out FailChoices? shown) && ReferenceEquals(shown, fail);

        /// <summary>Starts reading the fail with these choices, the attempt as it failed, on the worker.</summary>
        private void Begin(FailChoices fail)
        {
            if (_navigator.Screen is AppScreen.Playing playing && playing.Session.FailToAnalyse().TryGet(out FailedAttempt? failed))
            {
                _running.Add(new Running(fail, Task.Run(() => _read(failed))));
            }
        }

        /// <summary>
        /// Keeps the reading of the fail begun last once it is done, and drops the done readings of fails gone; a broken one
        /// stops the taking in and is handed back.
        /// </summary>
        private Option<Exception> TakeInTheDone()
        {
            for (int index = 0; index < _running.Count;)
            {
                Running running = _running[index];
                if (!running.Work.IsCompleted)
                {
                    index++;
                    continue;
                }

                _running.RemoveAt(index);
                if (running.Work.Status != TaskStatus.RanToCompletion)
                {
                    return Option.Some(running.Work.Exception?.GetBaseException() ?? new TaskCanceledException(running.Work));
                }

                if (IsBegun(running.Fail))
                {
                    _done = Option.Some(running);
                }
            }

            return Option.None<Exception>();
        }

        /// <summary>A reading begun: the choices of its fail, and the work on the worker.</summary>
        private sealed class Running
        {
            public Running(FailChoices fail, Task<FailReading> work)
            {
                Fail = fail;
                Work = work;
            }

            public FailChoices Fail { get; }

            public Task<FailReading> Work { get; }
        }
    }
}
