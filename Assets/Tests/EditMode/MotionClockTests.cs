using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Tests.Support;
using NUnit.Framework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The clock's motions that repeat (<see cref="MotionClock.Repeat"/>), as the outline round the covers that Insight can
    /// lift: each plays over and over, at the clock's speed, until it is stopped, and the clock counts as idle all the while,
    /// as such a motion has no end to wait for. With reduced motion it rests at its start, where a tween would be cut to 120
    /// ms, and goes on from there once motion is full again. And its pauses (<see cref="MotionClock.Pause"/>), which reduced
    /// motion leaves as long as they are.
    /// </summary>
    [HostileCulture]
    public sealed class MotionClockTests
    {
        private const float Period = 900f;

        [Test]
        public void A_motion_that_repeats_plays_over_and_over_while_the_clock_counts_as_idle()
        {
            var clock = new MotionClock();
            var shares = new List<float>();
            clock.Repeat(Period, shares.Add);

            Step(clock, Period / 4f, times: 6);

            Assert.That(shares, Is.EqualTo(new[] { 0.25f, 0.5f, 0.75f, 0f, 0.25f, 0.5f }).Within(0.001f), "the shares of its time, frame by frame");
            Assert.That(clock.IsIdle, Is.True, "whether the clock counts as idle");
        }

        [Test]
        public void The_clock_is_idle_beside_a_motion_that_repeats_only_once_its_tween_has_ended()
        {
            var clock = new MotionClock();
            clock.Repeat(Period, _ => { });
            clock.Wait(100f);

            Step(clock, 60f, times: 1);
            bool isIdleInTheTween = clock.IsIdle;
            Step(clock, 60f, times: 1);

            Assert.That(isIdleInTheTween, Is.False, "whether the clock is idle 60 ms into a tween of 100");
            Assert.That(clock.IsIdle, Is.True, "whether it is after 120 ms");
        }

        [Test]
        public void A_motion_that_repeats_goes_at_the_clock_s_speed()
        {
            var clock = new MotionClock { Speed = 0.5f };
            var shares = new List<float>();
            clock.Repeat(Period, shares.Add);

            Step(clock, Period / 4f, times: 3);

            Assert.That(shares, Is.EqualTo(new[] { 0.125f, 0.25f, 0.375f }).Within(0.001f), "the shares of its time at half the speed");
        }

        [TestCase(1f, 640f)]
        [TestCase(0.5f, 1280f)]
        public void A_pause_goes_by_the_speed_and_reduced_motion_does_not_cut_it_short(float speed, float lasts)
        {
            var clock = new MotionClock { Speed = speed, Reduced = true };
            clock.Pause(640f);

            Step(clock, lasts - 10f, times: 1);
            bool isOverBefore = clock.IsIdle;
            Step(clock, 10f, times: 1);

            Assert.That(isOverBefore, Is.False, "whether it is over 10 ms before its time");
            Assert.That(clock.IsIdle, Is.True, "whether it is over at its time");
        }

        [Test]
        public void With_reduced_motion_it_rests_at_its_start_and_goes_on_from_there_once_motion_is_full()
        {
            var clock = new MotionClock();
            var shares = new List<float>();
            clock.Repeat(Period, shares.Add);

            Step(clock, Period / 4f, times: 1);
            clock.Reduced = true;
            Step(clock, Period / 4f, times: 3);
            clock.Reduced = false;
            Step(clock, Period / 4f, times: 2);

            Assert.That(shares, Is.EqualTo(new[] { 0.25f, 0f, 0f, 0f, 0.25f, 0.5f }).Within(0.001f), "the shares of its time, reduced from the second frame to the fourth");
        }

        [Test]
        public void It_moves_no_more_once_it_or_the_whole_clock_is_stopped()
        {
            var clock = new MotionClock();
            var stopped = new List<float>();
            var dropped = new List<float>();
            RepeatedMotion motion = clock.Repeat(Period, stopped.Add);
            clock.Repeat(Period, dropped.Add);

            Step(clock, Period / 4f, times: 1);
            motion.Stop();
            Step(clock, Period / 4f, times: 1);
            clock.StopAll();
            Step(clock, Period / 4f, times: 1);

            Assert.That(stopped, Is.EqualTo(new[] { 0.25f }).Within(0.001f), "the steps of the motion that was stopped after the first frame");
            Assert.That(dropped, Is.EqualTo(new[] { 0.25f, 0.5f }).Within(0.001f), "the steps of the one the clock dropped after the second");
        }

        private static void Step(MotionClock clock, float milliseconds, int times)
        {
            for (int step = 0; step < times; step++)
            {
                clock.Advance(milliseconds);
            }
        }
    }
}
