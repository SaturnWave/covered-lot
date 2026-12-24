using System;
using System.Collections.Generic;
using CoveredLot.Core.Settings;
using UnityEngine;
using Motion = CoveredLot.Core.Settings.Motion;

namespace CoveredLot.Client.Drawing
{
    /// <summary>Something the motion clock runs that a routine can wait for: a tween, a routine, or a set of them.</summary>
    public abstract class Cue
    {
        public abstract bool IsDone { get; }
    }

    /// <summary>
    /// One tween (the prototype's Stage.tween): a step called each frame with the eased and the raw share of its time, 0 to
    /// 1, the last call at exactly 1.
    /// </summary>
    public sealed class Tween : Cue
    {
        private readonly Action<float, float>? _step;
        private readonly Curve _curve;
        private readonly float _milliseconds;
        private float _elapsed;
        private bool _done;

        internal Tween(float milliseconds, Action<float, float>? step, Curve curve)
        {
            _milliseconds = milliseconds;
            _step = step;
            _curve = curve;
        }

        public override bool IsDone => _done;

        /// <summary>Steps the tween on by this many milliseconds; says whether it ended.</summary>
        internal bool Advance(float milliseconds)
        {
            _elapsed += milliseconds;
            float raw = Mathf.Clamp01(_elapsed / _milliseconds);
            _step?.Invoke(_curve.At(raw), raw);
            _done = raw >= 1f;
            return _done;
        }
    }

    /// <summary>A routine the clock steps: it runs until it yields something to wait for, and goes on once that is done.</summary>
    public sealed class Routine : Cue
    {
        private readonly IEnumerator<Cue> _body;
        private Cue? _waitingFor;
        private bool _done;

        internal Routine(IEnumerator<Cue> body) => _body = body;

        public override bool IsDone => _done;

        /// <summary>Runs the routine while what it waits for is done; says whether it moved.</summary>
        internal bool Resume()
        {
            bool moved = false;
            while (!_done && (_waitingFor is null || _waitingFor.IsDone))
            {
                moved = true;
                if (_body.MoveNext())
                {
                    _waitingFor = _body.Current;
                }
                else
                {
                    _done = true;
                }
            }

            return moved;
        }
    }

    /// <summary>
    /// A motion that plays over and over until it is stopped (<see cref="MotionClock.Repeat"/>): a step called each frame
    /// with the raw share of its time, 0 to 1. It ends as it begins, so that it shows no seam.
    /// </summary>
    public sealed class RepeatedMotion
    {
        private readonly float _milliseconds;
        private readonly Action<float> _step;
        private float _elapsed;

        internal RepeatedMotion(float milliseconds, Action<float> step)
        {
            _milliseconds = milliseconds;
            _step = step;
        }

        /// <summary>Whether it was stopped: its clock then lets go of it.</summary>
        internal bool IsStopped { get; private set; }

        /// <summary>Stops it where it is.</summary>
        public void Stop() => IsStopped = true;

        /// <summary>Steps it on by this many milliseconds of its time.</summary>
        internal void Advance(float milliseconds)
        {
            _elapsed = Mathf.Repeat(_elapsed + milliseconds, _milliseconds);
            _step(_elapsed / _milliseconds);
        }

        /// <summary>Puts it back to its start, where it goes on from.</summary>
        internal void Rest()
        {
            _elapsed = 0f;
            _step(0f);
        }
    }

    /// <summary>Done when every one of its motions is done (the prototype's Promise.all).</summary>
    public sealed class AllCues : Cue
    {
        private readonly IReadOnlyList<Cue> _cues;

        internal AllCues(IReadOnlyList<Cue> cues) => _cues = cues;

        public override bool IsDone
        {
            get
            {
                foreach (Cue cue in _cues)
                {
                    if (!cue.IsDone)
                    {
                        return false;
                    }
                }

                return true;
            }
        }
    }

    /// <summary>
    /// The clock that runs every tween and routine of a screen (design-v2 Unity plan, section 4), stepped each frame by the
    /// panel's scheduler, so the game runs it on the device's frames and the tests on the test panel's simulated time. It
    /// keeps the prototype's timing rules: a tween lasts its time over the motion speed, at least a millisecond, and no
    /// more than 120 ms when motion is reduced; within a frame every tween steps first, then every routine whose wait is
    /// over goes on, as the prototype's promises resolve after its frame. A routine started inside another runs at once to
    /// its first wait, as an async function does. A motion that repeats goes on beside them until it is stopped, and nothing
    /// waits for it. Stopping drops everything the clock runs, as the prototype's stopAll does once its generation check has
    /// stopped every chain.
    /// </summary>
    public sealed class MotionClock
    {
        private const float ReducedLongest = 120f;

        private readonly List<Tween> _tweens = new();
        private readonly List<Routine> _routines = new();
        private readonly List<RepeatedMotion> _repeated = new();
        private readonly List<Tween> _tweenStep = new();
        private readonly List<Routine> _routineStep = new();

        /// <summary>How many times everything was stopped: a step that stops everything ends the frame's stepping.</summary>
        private int _generation;

        /// <summary>The motion speed (U18's setting): 1 as designed, 0.25 to 1.5.</summary>
        public float Speed { get; set; } = 1f;

        /// <summary>Reduce motion (U18's setting): tweens last at most 120 ms, and what travels, grows or shakes otherwise fades or stands still.</summary>
        public bool Reduced { get; set; }

        /// <summary>Whether all it runs stands still where it is: until it may go on, stepping the clock changes nothing.</summary>
        public bool StandsStill { get; set; }

        /// <summary>The milliseconds of device time the clock has been stepped by, at its speed of 1.</summary>
        public float Now { get; private set; }

        /// <summary>Whether nothing plays out: no tween and no routine. A motion that repeats has no end to wait for, so it does not count.</summary>
        public bool IsIdle => _tweens.Count == 0 && _routines.Count == 0;

        /// <summary>Takes the speed and the motion of the player's settings.</summary>
        public void Follow(PlaySettings settings)
        {
            Speed = settings.Speed.Percent / 100f;
            FollowTheMotion(settings);
        }

        /// <summary>Takes the motion of the player's settings, and keeps its own speed.</summary>
        public void FollowTheMotion(PlaySettings settings) => Reduced = settings.Motion == Motion.Reduced;

        /// <summary>Starts a tween of this many milliseconds (as designed, before the speed), stepped from the next frame.</summary>
        public Tween Run(float milliseconds, Action<float, float>? step, Curve curve)
        {
            float length = Reduced ? Mathf.Min(milliseconds, ReducedLongest) : milliseconds;
            return RunFor(Mathf.Max(1f, length / Speed), step, curve);
        }

        /// <summary>A wait of this many milliseconds that belongs to a motion: a tween that steps nothing, and as short as one with reduced motion.</summary>
        public Tween Wait(float milliseconds) => Run(milliseconds, null, Curve.Linear);

        /// <summary>
        /// A pause of this many milliseconds (as designed, before the speed) in which the player looks at what stands still. It
        /// is no motion, so reduced motion does not cut it short.
        /// </summary>
        public Tween Pause(float milliseconds) => RunFor(Mathf.Max(1f, milliseconds / Speed), null, Curve.Linear);

        /// <summary>A wait of this many milliseconds of the device's time, at any motion speed and with reduced motion too.</summary>
        public Tween WaitOnTheDevice(float milliseconds) => RunFor(milliseconds, null, Curve.Linear);

        /// <summary>
        /// Starts a motion that repeats until it is stopped, each time over this many milliseconds (as designed, before the
        /// speed), stepped from the next frame, as an outline pulses for as long as the game waits for the player's pick. Its
        /// step only draws. With reduced motion it rests at its start: cut to 120 ms, as a tween is, it would flicker.
        /// </summary>
        public RepeatedMotion Repeat(float milliseconds, Action<float> step)
        {
            var motion = new RepeatedMotion(milliseconds, step);
            _repeated.Add(motion);

            return motion;
        }

        /// <summary>Starts a routine and runs it at once to its first wait.</summary>
        public Routine Start(IEnumerator<Cue> body)
        {
            var routine = new Routine(body);
            int generation = _generation;
            routine.Resume();
            if (!routine.IsDone && generation == _generation)
            {
                _routines.Add(routine);
            }

            return routine;
        }

        /// <summary>A motion done once all of these are.</summary>
        public static Cue All(IReadOnlyList<Cue> cues) => new AllCues(cues);

        /// <summary>Steps every tween on by this many milliseconds of the device's time, then goes on with every routine whose wait is over.</summary>
        public void Advance(float milliseconds)
        {
            if (StandsStill)
            {
                return;
            }

            Now += milliseconds;
            StepTheRepeated(milliseconds);
            int generation = _generation;
            _tweenStep.Clear();
            _tweenStep.AddRange(_tweens);
            foreach (Tween tween in _tweenStep)
            {
                if (tween.Advance(milliseconds))
                {
                    _tweens.Remove(tween);
                }

                if (generation != _generation)
                {
                    return;
                }
            }

            bool moved = true;
            while (moved)
            {
                moved = false;
                _routineStep.Clear();
                _routineStep.AddRange(_routines);
                foreach (Routine routine in _routineStep)
                {
                    moved |= routine.Resume();
                    if (generation != _generation)
                    {
                        return;
                    }

                    if (routine.IsDone)
                    {
                        _routines.Remove(routine);
                    }
                }
            }
        }

        /// <summary>Drops every tween, every routine and every motion that repeats.</summary>
        public void StopAll()
        {
            _generation++;
            _tweens.Clear();
            _routines.Clear();
            _repeated.Clear();
        }

        private void StepTheRepeated(float milliseconds)
        {
            _repeated.RemoveAll(motion => motion.IsStopped);
            foreach (RepeatedMotion motion in _repeated)
            {
                if (Reduced)
                {
                    motion.Rest();
                }
                else
                {
                    motion.Advance(milliseconds * Speed);
                }
            }
        }

        /// <summary>Starts a tween that lasts this many milliseconds of the device's time.</summary>
        private Tween RunFor(float milliseconds, Action<float, float>? step, Curve curve)
        {
            var tween = new Tween(milliseconds, step, curve);
            _tweens.Add(tween);
            return tween;
        }
    }
}
