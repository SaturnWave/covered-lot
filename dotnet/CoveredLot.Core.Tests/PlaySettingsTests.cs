using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Settings;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's settings: Drag or Tap, the motion speed and reduce motion (P12 item 11, U18), and the sounds and the music,
    /// each on or off (P15 item 3); Drag, 100%, no choice of motion and both on by default. The motion speed is the design's
    /// slider, 25% to 150% in steps of 5%, and stops at either end. Motion is as the phone is set until the player chooses.
    /// </summary>
    public sealed class PlaySettingsTests
    {
        [Fact]
        public void The_default_settings_are_Drag_the_design_s_speed_no_choice_of_motion_and_both_the_sounds_and_the_music_on()
        {
            Assert.Equal(SlideBy.Drag, PlaySettings.Default.SlideBy);
            Assert.Equal(100, PlaySettings.Default.Speed.Percent);
            Assert.Equal(Option.None<Motion>(), PlaySettings.Default.ChosenMotion);
            Assert.Equal(Motion.Full, PlaySettings.Default.Motion);
            Assert.Equal(SoundSwitch.On, PlaySettings.Default.Sound);
            Assert.Equal(MusicSwitch.On, PlaySettings.Default.Music);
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
        public void Motion_is_as_the_phone_is_set_until_the_player_chooses()
        {
            PlaySettings still = PlaySettings.Default.OnAPhoneSetTo(Motion.Reduced);

            Assert.Equal(Motion.Reduced, still.Motion);
            Assert.Equal(Option.None<Motion>(), still.ChosenMotion);
            Assert.Equal(Motion.Full, still.OnAPhoneSetTo(Motion.Full).Motion);
            Assert.Equal(Motion.Full, still.WithMotion(Motion.Full).Motion);
            Assert.Equal(Motion.Reduced, PlaySettings.Default.WithMotion(Motion.Reduced).OnAPhoneSetTo(Motion.Full).Motion);
        }

        [Fact]
        public void The_other_settings_leave_the_phone_s_motion_as_it_is()
        {
            PlaySettings still = PlaySettings.Default.OnAPhoneSetTo(Motion.Reduced);

            PlaySettings changed = still.WithSlideBy(SlideBy.Tap).WithSpeed(Speed(50)).WithSound(SoundSwitch.Off).WithMusic(MusicSwitch.Off);

            Assert.Equal(Motion.Reduced, changed.Motion);
            Assert.Equal(Motion.Reduced, changed.WithMotion(Motion.Full).PhoneMotion);
            Assert.Equal(changed, changed.WithoutThePhone().OnAPhoneSetTo(Motion.Reduced));
        }

        [Fact]
        public void Settings_without_the_phone_hold_the_player_s_choices_alone()
        {
            Assert.Equal(PlaySettings.Default, PlaySettings.Default.OnAPhoneSetTo(Motion.Reduced).WithoutThePhone());
            Assert.NotEqual(PlaySettings.Default, PlaySettings.Default.OnAPhoneSetTo(Motion.Reduced));
            Assert.NotEqual(PlaySettings.Default, PlaySettings.Default.WithMotion(Motion.Full));
        }

        [Fact]
        public void Settings_change_one_thing_at_a_time_and_are_equal_by_what_they_hold()
        {
            PlaySettings full = PlaySettings.Default.WithMotion(Motion.Full);
            PlaySettings tap = full.WithSlideBy(SlideBy.Tap);
            PlaySettings slow = full.WithSpeed(Speed(50));
            PlaySettings reduced = full.WithMotion(Motion.Reduced);
            PlaySettings mute = full.WithSound(SoundSwitch.Off);
            PlaySettings withoutMusic = full.WithMusic(MusicSwitch.Off);
            var same = new PlaySettings(SlideBy.Drag, MotionSpeed.Normal, Motion.Full, SoundSwitch.On, MusicSwitch.On);

            Assert.Equal(new PlaySettings(SlideBy.Tap, MotionSpeed.Normal, Motion.Full, SoundSwitch.On, MusicSwitch.On), tap);
            Assert.Equal(new PlaySettings(SlideBy.Drag, Speed(50), Motion.Full, SoundSwitch.On, MusicSwitch.On), slow);
            Assert.Equal(new PlaySettings(SlideBy.Drag, MotionSpeed.Normal, Motion.Reduced, SoundSwitch.On, MusicSwitch.On), reduced);
            Assert.Equal(new PlaySettings(SlideBy.Drag, MotionSpeed.Normal, Motion.Full, SoundSwitch.Off, MusicSwitch.On), mute);
            Assert.Equal(new PlaySettings(SlideBy.Drag, MotionSpeed.Normal, Motion.Full, SoundSwitch.On, MusicSwitch.Off), withoutMusic);
            Assert.Equal(full, same);
            Assert.Equal(full.GetHashCode(), same.GetHashCode());
            Assert.All(new[] { tap, slow, reduced, mute, withoutMusic }, changed => Assert.NotEqual(full, changed));
            Assert.Equal(
                new PlaySettings(SlideBy.Tap, Speed(50), Motion.Reduced, SoundSwitch.Off, MusicSwitch.Off),
                withoutMusic.WithSound(SoundSwitch.Off).WithMotion(Motion.Reduced).WithSpeed(Speed(50)).WithSlideBy(SlideBy.Tap));
            Assert.Equal(
                new PlaySettings(SlideBy.Tap, Speed(50), Motion.Reduced, SoundSwitch.Off, MusicSwitch.Off),
                tap.WithSpeed(Speed(50)).WithMotion(Motion.Reduced).WithSound(SoundSwitch.Off).WithMusic(MusicSwitch.Off));
            Assert.NotEqual(slow, slow.WithSpeed(Speed(55)));
        }

        private static MotionSpeed Speed(int percent) =>
            MotionSpeed.FromPercent(percent).TryGet(out MotionSpeed speed) ? speed : throw new Xunit.Sdk.XunitException(percent + "% is no motion speed.");
    }
}
