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
    /// exception there, which Unity logs, even when its fail has gone, and so does a fail with no attempt to read.
    /// </summary>
    internal sealed class DevFailReader
    {
        private readonly Navigator _navigator;

        /// <summary>The attempt of a game session as it failed, for its reading; None when it has none.</summary>
        private readonly Func<GameSession, Option<FailedAttempt>> _failedOf;

        /// <summary>Starts the reading of a failed attempt on the worker.</summary>
        private readonly Func<FailedAttempt, Task<FailReading>> _start;

        /// <summary>Told when the reading that shows has changed, so the overlay is written again.</summary>
        private readonly Action _changed;

        private readonly List<Running> _running = new();

        /// <summary>The choices of the fail whose reading began last, each fail having choices of its own; None before the first.</summary>
        private Option<FailChoices> _begun = Option.None<FailChoices>();

        /// <summary>The reading of the fail begun last once it is done, with that fail's choices; None before the first.</summary>
        private Option<Running> _done = Option.None<Running>();

        /// <summary>The reading the overlay was last told of; None before the first, and once its fail had gone.</summary>
        private Option<FailReading> _told = Option.None<FailReading>();

        /// <summary>
        /// The game's reader: each fail's reading is the engine's (<see cref="FailedAttempt.Read"/>) of the attempt the fail
        /// analysis takes (<see cref="GameSession.FailToAnalyse"/>), on a worker thread.
        /// </summary>
        public DevFailReader(Navigator navigator, Action changed)
            : this(navigator, session => session.FailToAnalyse(), failed => Task.Run(() => failed.Read()), changed)
        {
        }

        /// <summary>
        /// A reader that takes each fail's attempt with <paramref name="failedOf"/> and starts its reading with
        /// <paramref name="start"/>: the tests' way to end the readings in an order of their own, to break one, and to have
        /// no attempt to read.
        /// </summary>
        public DevFailReader(
            Navigator navigator,
            Func<GameSession, Option<FailedAttempt>> failedOf,
            Func<FailedAttempt, Task<FailReading>> start,
            Action changed)
        {
            _navigator = navigator;
            _failedOf = failedOf;
            _start = start;
            _changed = changed;
        }

        /// <summary>The reading of the fail on screen once it is done; None while it runs, and while no fail shows its choices.</summary>
        public Option<FailReading> Reading =>
            _done.TryGet(out Running? done) && IsOnScreen(done.Fail) ? Option.Some(done.Work.Result) : Option.None<FailReading>();

        /// <summary>Whether a reading begun has not been taken in yet: it runs on the worker, or a later frame takes it in.</summary>
        public bool IsReading => _running.Count > 0;

        /// <summary>
        /// Begins the reading of a fail newly on screen, takes in the readings done, in the order they began, and tells when
        /// the reading that shows has changed. A broken reading rethrows its exception first, so the telling cannot lose
        /// it, and the readings after it and the telling wait for the next frame.
        /// </summary>
        public void EachFrame()
        {
            if (OnScreen.TryGet(out FailChoices? shown) && !IsBegun(shown))
            {
                _begun = Option.Some(shown);
                Begin(shown);
            }

            if (TakeInTheDone().TryGet(out Exception? broken))
            {
                ExceptionDispatchInfo.Capture(broken).Throw();
            }

            Option<FailReading> reading = Reading;
            if (!SameReading(reading, _told))
            {
                _told = reading;
                _changed();
            }
        }

        private static bool SameReading(Option<FailReading> one, Option<FailReading> other) =>
            one.TryGet(out FailReading? first) ? other.TryGet(out FailReading? second) && ReferenceEquals(first, second) : !other.HasValue;

        /// <summary>Whether the fail with these choices is the one whose reading began last.</summary>
        private bool IsBegun(FailChoices fail) => _begun.TryGet(out FailChoices? begun) && ReferenceEquals(begun, fail);

        /// <summary>Whether the fail with these choices is the one on screen.</summary>
        private bool IsOnScreen(FailChoices fail) => OnScreen.TryGet(out FailChoices? shown) && ReferenceEquals(shown, fail);

        /// <summary>The choices the fail on screen first had: a rewind an ad has brought is still the same fail's.</summary>
        private Option<FailChoices> OnScreen =>
            _navigator.FailShown.TryGet(out FailChoices? shown) && shown is FailChoices.EarnedRewind earned ? Option.Some<FailChoices>(earned.Offer) : _navigator.FailShown;

        /// <summary>
        /// Starts reading the fail with these choices, the attempt as it failed, on the worker. A fail shows its choices
        /// only in play, with its attempt kept for the fail analysis; one without an attempt is read as broken, so a frame
        /// tells why rather than show no reading in silence.
        /// </summary>
        private void Begin(FailChoices fail)
        {
            Option<FailedAttempt> failed = _navigator.Screen is AppScreen.Playing playing
                ? _failedOf(playing.Session)
                : Option.None<FailedAttempt>();
            Task<FailReading> work = failed.TryGet(out FailedAttempt? attempt)
                ? _start(attempt)
                : Task.FromException<FailReading>(new InvalidOperationException("The fail on screen has no failed attempt to read."));
            _running.Add(new Running(fail, work));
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
