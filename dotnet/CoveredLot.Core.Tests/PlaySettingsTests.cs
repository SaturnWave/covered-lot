using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Settings;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's settings (P12 item 11, U18): Drag or Tap, the motion speed and reduce motion, Drag, 100% and full motion
    /// by default. The motion speed is the design's slider, 25% to 150% in steps of 5%, and stops at either end.
    /// </summary>
    public sealed class PlaySettingsTests
    {
        [Fact]
        public void The_default_settings_are_Drag_the_design_s_speed_and_full_motion()
        {
            Assert.Equal(SlideBy.Drag, PlaySettings.Default.SlideBy);
            Assert.Equal(100, PlaySettings.Default.Speed.Percent);
            Assert.Equal(Motion.Full, PlaySettings.Default.Motion);
            Assert.Equal(MotionSpeed.Normal, default(MotionSpeed));
        }

        [Fact]
        public void The_motion_speed_is_every_multiple_of_5_from_25_to_150_percent_and_nothing_else()
        {
            List<int> speeds = Enumerable.Range(-10, 200).Where(percent => MotionSpeed.FromPercent(percent).HasValue).ToList();

            Assert.Equal(Enumerable.Range(5, 26).Select(step => step * 5).ToList(), speeds);
            Assert.All(speeds, percent => Assert.Equal(percent, Speed(percent).Percent));
        }

        [Fact]
        public void Faster_and_Slower_step_by_5_percent_and_stop_at_either_end()
        {
            var up = new List<int>();
            MotionSpeed speed = Speed(25);
            while (!speed.IsFastest)
            {
                speed = speed.Faster();
                up.Add(speed.Percent);
            }

            Assert.Equal(Enumerable.Range(6, 25).Select(step => step * 5).ToList(), up);
            Assert.Equal(Speed(150), Speed(150).Faster());
            Assert.Equal(Speed(25), Speed(25).Slower());
            Assert.Equal(Speed(95), MotionSpeed.Normal.Slower());
            Assert.True(Speed(25).IsSlowest);
            Assert.False(Speed(30).IsSlowest);
            Assert.False(Speed(145).IsFastest);
        }

        [Fact]
        public void Settings_change_one_thing_at_a_time_and_are_equal_by_what_they_hold()
        {
            PlaySettings tap = PlaySettings.Default.WithSlideBy(SlideBy.Tap);
            PlaySettings slow = PlaySettings.Default.WithSpeed(Speed(50));
            PlaySettings reduced = PlaySettings.Default.WithMotion(Motion.Reduced);

            Assert.Equal(new PlaySettings(SlideBy.Tap, MotionSpeed.Normal, Motion.Full), tap);
            Assert.Equal(new PlaySettings(SlideBy.Drag, Speed(50), Motion.Full), slow);
            Assert.Equal(new PlaySettings(SlideBy.Drag, MotionSpeed.Normal, Motion.Reduced), reduced);
            Assert.Equal(PlaySettings.Default, new PlaySettings(SlideBy.Drag, MotionSpeed.Normal, Motion.Full));
            Assert.Equal(PlaySettings.Default.GetHashCode(), new PlaySettings(SlideBy.Drag, MotionSpeed.Normal, Motion.Full).GetHashCode());
            Assert.NotEqual(PlaySettings.Default, tap);
            Assert.NotEqual(PlaySettings.Default, slow);
            Assert.NotEqual(PlaySettings.Default, reduced);
            Assert.NotEqual(slow, slow.WithSpeed(Speed(55)));
        }

        private static MotionSpeed Speed(int percent) =>
            MotionSpeed.FromPercent(percent).TryGet(out MotionSpeed speed) ? speed : throw new Xunit.Sdk.XunitException(percent + "% is no motion speed.");
    }
}
